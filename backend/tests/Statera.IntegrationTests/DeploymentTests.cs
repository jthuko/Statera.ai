using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Statera.Domain;
using Statera.Infrastructure;
using Testcontainers.MsSql;
using Xunit;

public sealed class DeploymentTests
{
    private readonly string key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    private readonly string webhookSecret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    private WebApplicationFactory<Program> Host(string connection) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Production")
            .UseSetting("ConnectionStrings:DefaultConnection", connection)
            .UseSetting("Stripe:WebhookSecret", webhookSecret)
            .UseSetting("Stripe:SecretKey", Convert.ToHexString(RandomNumberGenerator.GetBytes(32)))
            .UseSetting("Jwt:Key", key)
            .UseSetting("Jwt:Issuer", "test")
            .UseSetting("Jwt:Audience", "client"));

    private void Authenticate(HttpClient client, Guid facility)
    {
        var token = new JwtSecurityToken("test", "client",
            [new Claim("system_role", "FacilityAdmin"), new Claim("facility_id", facility.ToString())],
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", new JwtSecurityTokenHandler().WriteToken(token));
    }

    [Fact]
    public async Task ProductionStartsWithoutSqlAndRejectsForeignFacilityBeforeQuerying()
    {
        await using var host = Host("Server=127.0.0.1,1;Database=Offline;Connect Timeout=1;Integrated Security=true");
        using var client = host.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/ping")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/health/live")).StatusCode);
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal("Offline", db.Database.GetDbConnection().Database);
        Assert.Equal(7, db.Database.GetMigrations().Count());
        Assert.False(db.Database.HasPendingModelChanges());
        var path = $"/api/v1/facilities/{Guid.NewGuid()}";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
        Authenticate(client, Guid.NewGuid());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync(path, new { name = "Other" })).StatusCode);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.OK)]
    [InlineData(true, HttpStatusCode.BadRequest)]
    public async Task StripeSignatureBindsRawPayload(bool tamper, HttpStatusCode expected)
    {
        await using var host = Host("Server=127.0.0.1,1;Database=Offline;Connect Timeout=1;Integrated Security=true");
        using var client = host.CreateClient();
        var body = System.Text.Json.JsonSerializer.Serialize(new
        {
            id = "evt_synthetic", @object = "event", type = "customer.created",
            request = new { id = "req_synthetic", idempotency_key = "synthetic" },
            created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(), livemode = false, pending_webhooks = 1,
            api_version = Stripe.StripeConfiguration.ApiVersion,
            data = new { @object = new { id = "cus_synthetic", @object = "customer" } }
        });
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(webhookSecret),
            Encoding.UTF8.GetBytes($"{timestamp}.{body}"));
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/billing/webhook");
        request.Headers.Add("Stripe-Signature", $"t={timestamp},v1={Convert.ToHexString(signature).ToLowerInvariant()}");
        request.Content = new StringContent(tamper ? body + " " : body, Encoding.UTF8, "application/json");
        using var response = await client.SendAsync(request);
        Assert.Equal(expected, response.StatusCode);
    }

    [SqlFact]
    public async Task ProductionLeavesSchemaEmptyUntilExplicitMigrationAndScopesFacilityReads()
    {
        var supplied = Environment.GetEnvironmentVariable("STATERA_DISPOSABLE_SQL_SERVER");
        await using var sql = string.IsNullOrWhiteSpace(supplied)
            ? new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build() : null;
        if (sql != null) await sql.StartAsync();
        var connection = new SqlConnectionStringBuilder(sql?.GetConnectionString() ?? supplied!)
        {
            InitialCatalog = "Statera_" + Guid.NewGuid().ToString("N")
        };
        if (!System.Text.RegularExpressions.Regex.IsMatch(connection.DataSource,
            @"^(tcp:)?(localhost|127\.0\.0\.1)(,[0-9]+)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
            || connection.AttachDBFilename.Length > 0 || connection.FailoverPartner.Length > 0)
            throw new InvalidOperationException("Expected disposable loopback SQL Server.");
        await using var host = Host(connection.ConnectionString);
        using var client = host.CreateClient();
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(connection.ConnectionString == db.Database.GetConnectionString(), "Unexpected database configuration");
        Assert.False(await db.Database.CanConnectAsync());
        await db.Database.MigrateAsync();
        Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync());

        static Facility Create(string name) => new()
        {
            Id = Guid.NewGuid(), Name = name, Address = "1 Main", City = "Austin", State = "TX", Zip = "78701"
        };
        var own = Create("Own");
        var other = Create("Other");
        db.Facilities.AddRange(own, other);
        await db.SaveChangesAsync();
        Authenticate(client, own.Id);
        const string path = "/api/v1/facilities/";
        var result = await client.GetFromJsonAsync<Facility>(path + own.Id);
        Assert.Equal(own.Id, result!.Id);
        var list = await client.GetFromJsonAsync<Facility[]>(path);
        Assert.Equal(own.Id, Assert.Single(list!).Id);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path + other.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync(path + other.Id, new { name = "Denied" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync(path + own.Id, new { name = "Updated" })).StatusCode);
        db.ChangeTracker.Clear();
        Assert.Equal("Updated", (await db.Facilities.SingleAsync(f => f.Id == own.Id)).Name);
        Assert.Equal("Other", (await db.Facilities.SingleAsync(f => f.Id == other.Id)).Name);
        await db.Database.EnsureDeletedAsync();
    }

    public sealed class SqlFactAttribute : FactAttribute
    {
        public SqlFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("STATERA_TEST_SQL") != "1" &&
                string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("STATERA_DISPOSABLE_SQL_SERVER")))
                Skip = "Set STATERA_TEST_SQL=1 with a disposable local Docker engine.";
        }
    }
}
