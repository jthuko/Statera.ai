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

    private WebApplicationFactory<Program> Host(string connection, bool marketing = false) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Production")
            .UseSetting("Launch:MarketingOnly", marketing.ToString())
            .UseSetting("Launch:SandboxBilling", "true")
            .UseSetting("ConnectionStrings:DefaultConnection", connection)
            .UseSetting("Stripe:WebhookSecret", webhookSecret)
            .UseSetting("Stripe:PriceId", "price_audit")
            .UseSetting("Stripe:SecretKey", Convert.ToHexString(RandomNumberGenerator.GetBytes(32)))
            .UseSetting("Jwt:Key", key)
            .UseSetting("Jwt:Issuer", "test")
            .UseSetting("Jwt:Audience", "client"));

    private void Authenticate(HttpClient client, Guid facility, bool expired = false, string role = "FacilityAdmin")
    {
        var token = new JwtSecurityToken("test", "client",
            [new Claim("system_role", role), new Claim("facility_id", facility.ToString())],
            expires: DateTime.UtcNow.AddMinutes(expired ? -5 : 5),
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
        Assert.Equal(8, db.Database.GetMigrations().Count());
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/timeoff")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/assignments")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/swagger/index.html")).StatusCode);
        var path = $"/api/v1/facilities/{Guid.NewGuid()}";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
        Authenticate(client, Guid.NewGuid(), expired: true);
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
            @"^\(localdb\)\\(MSSQLLocalDB|StateraAudit[0-9a-f]{10})$", System.Text.RegularExpressions.RegexOptions.IgnoreCase) &&
            !System.Text.RegularExpressions.Regex.IsMatch(connection.DataSource,
            @"^(tcp:)?(localhost|127\.0\.0\.1)(,[0-9]+)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
            || connection.AttachDBFilename.Length > 0 || connection.FailoverPartner.Length > 0)
            throw new InvalidOperationException("Expected disposable loopback SQL Server.");
        await using var host = Host(connection.ConnectionString);
        using var client = host.CreateClient();
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var target = new SqlConnectionStringBuilder(db.Database.GetDbConnection().ConnectionString);
        Assert.Equal(connection.DataSource, target.DataSource);
        Assert.Equal(connection.InitialCatalog, target.InitialCatalog);
        Assert.Empty(target.AttachDBFilename);
        Assert.Empty(target.FailoverPartner);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/api/v1/health/ready")).StatusCode);
        Assert.False(await db.Database.CanConnectAsync());
        await db.Database.MigrateAsync("20251118052931_InitialCreate");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/api/v1/health/ready")).StatusCode);
        Assert.Single(await db.Database.GetAppliedMigrationsAsync());
        await db.Database.MigrateAsync();
        Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync());

        static Facility Create(string name) => new()
        {
            Id = Guid.NewGuid(), PlanStatus = PlanStatus.Active, Name = name, Address = "1 Main", City = "Austin", State = "TX", Zip = "78701"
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
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path + other.Id + "/units")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync(
            $"/api/v1/billing/checkout-session?facilityId={other.Id}&plan=Growth", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync(
            $"/api/v1/billing/checkout-session?facilityId={own.Id}&plan=Unknown", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(path + own.Id + "/demand-templates")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/health/ready")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/users")).StatusCode);
        var billing = await db.Facilities.SingleAsync(f => f.Id == own.Id);
        billing.PlanTier = PlanTier.Starter;
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.PaymentRequired, (await client.GetAsync(path + own.Id + "/demand-templates")).StatusCode);
        billing.StripeCustomerId = "cus_audit";
        billing.PlanStatus = PlanStatus.Expired;
        await db.SaveChangesAsync();
        async Task Deliver(string eventId, string type, object payload, PlanStatus expected)
        {
            var body = System.Text.Json.JsonSerializer.Serialize(new
            {
                id = eventId, @object = "event", type, api_version = Stripe.StripeConfiguration.ApiVersion,
                request = new { id = "req_audit", idempotency_key = "synthetic" },
                created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(), livemode = false,
                pending_webhooks = 1, data = new { @object = payload }
            });
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(webhookSecret),
                Encoding.UTF8.GetBytes($"{timestamp}.{body}"));
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/billing/webhook");
            request.Headers.Add("Stripe-Signature", $"t={timestamp},v1={Convert.ToHexString(signature).ToLowerInvariant()}");
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
            using var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            await db.Entry(billing).ReloadAsync();
            Assert.Equal(expected, billing.PlanStatus);
        }

        var metadata = new { facility_id = own.Id.ToString(), price_id = "price_audit" };
        var checkout = new { id = "cs_audit", @object = "checkout.session", mode = "subscription",
            customer = "cus_audit", subscription = "sub_audit", payment_status = "unpaid", metadata };
        await Deliver("evt_unpaid", "checkout.session.completed", checkout, PlanStatus.Expired);
        var paid = checkout with { payment_status = "paid" };
        await Deliver("evt_paid", "checkout.session.completed", paid, PlanStatus.Active);
        Assert.Equal(PlanTier.Growth, billing.PlanTier);
        var invoice = new { id = "in_audit", @object = "invoice", customer = "cus_audit", subscription = "sub_audit", paid = false };
        await Deliver("evt_failed", "invoice.payment_failed", invoice, PlanStatus.Expired);
        await Deliver("evt_paid", "checkout.session.completed", paid, PlanStatus.Expired);
        await Deliver("evt_recovered", "invoice.paid", invoice with { paid = true }, PlanStatus.Active);
        var subscription = new { id = "sub_audit", @object = "subscription", customer = "cus_audit", status = "canceled", metadata };
        await Deliver("evt_cancel", "customer.subscription.deleted", subscription, PlanStatus.Cancelled);
        await Deliver("evt_paid", "checkout.session.completed", paid, PlanStatus.Cancelled);
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.PaymentRequired, (await client.GetAsync(path + own.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.PaymentRequired, (await client.GetAsync(path + own.Id + "/units")).StatusCode);
        billing.PlanStatus = PlanStatus.Trial;
        billing.TrialEndsUtc = DateTime.UtcNow.AddHours(-1);
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.PaymentRequired, (await client.GetAsync(path + own.Id)).StatusCode);
        await using var publicHost = Host(connection.ConnectionString, marketing: true);
        using var visitor = publicHost.CreateClient();
        foreach (var route in new[] { "billing/checkout-session", "auth/signup", "auth/register" })
            Assert.Equal(HttpStatusCode.NotFound, (await visitor.PostAsync("/api/v1/" + route, null)).StatusCode);
        const string leads = "/api/v1/leads";
        var submission = new { fullName = "Test Manager", email = "audit@example.org", phone = "3125550100",
            facility = "Example", facilityType = "Clinic", employees = 15, @ref = "MARKETER001", utmSource = "test" };
        Assert.Equal(HttpStatusCode.BadRequest, (await visitor.PostAsJsonAsync(leads, submission with { employees = -1 })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await visitor.PostAsJsonAsync(leads, submission)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(leads)).StatusCode);
        Authenticate(visitor, own.Id);
        Assert.Equal(HttpStatusCode.Forbidden, (await visitor.GetAsync(leads)).StatusCode);
        Authenticate(visitor, own.Id, role: "Owner");
        var lead = Assert.Single((await visitor.GetFromJsonAsync<DemoLead[]>(leads))!);
        Assert.Equal("MARKETER001", lead.Ref);
        Assert.Equal("test", lead.UtmSource);
        Assert.Equal(HttpStatusCode.NoContent, (await visitor.PatchAsJsonAsync($"{leads}/{lead.Id}", new { status = "Contacted" })).StatusCode);
        Assert.Equal("Contacted", (await db.DemoLeads.SingleAsync()).Status);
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
