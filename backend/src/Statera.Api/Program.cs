
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Statera.Api.Authorization;
using Statera.Api.Endpoints;
using Statera.Api.Integrations;
using Statera.Application;
using Statera.Application.Services;
using Statera.Endpoints;
using Statera.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// JSON (DateOnly/TimeOnly are supported on .NET 8; no custom converters needed)
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var conn = builder.Configuration.GetConnectionString("DefaultConnection")
           ?? builder.Configuration.GetConnectionString("Default");

// Optional safety check with a friendly message
if (string.IsNullOrWhiteSpace(conn))
{
    throw new InvalidOperationException(
        "Missing SQL connection string. Add 'ConnectionStrings:DefaultConnection' (or 'Default') to appsettings.* or env vars.");
}

builder.Services.AddDbContext<AppDbContext>(opts => opts.UseSqlServer(conn));

// ASP.NET Identity (EF-backed)
builder.Services
    .AddIdentityCore<AppUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<AppRole>()
    .AddSignInManager()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

// JWT configuration
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.Configure<IntegrationOptions>(builder.Configuration.GetSection("Integrations"));
builder.Services.Configure<StripeOptions>(builder.Configuration.GetSection("Stripe"));
builder.Services.Configure<AnthropicSettings>(builder.Configuration.GetSection("Anthropic"));
builder.Services.AddHttpClient("anthropic", c =>
{
    c.BaseAddress = new Uri("https://api.anthropic.com");
    c.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
});

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) && builder.Environment.IsDevelopment())
{
    jwtKey = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));
    builder.Configuration["Jwt:Key"] = jwtKey;
}
if (string.IsNullOrWhiteSpace(jwtKey)) throw new InvalidOperationException("Configure Jwt__Key.");
if (Encoding.UTF8.GetByteCount(jwtKey) < 32 || (!builder.Environment.IsDevelopment() && jwtKey.StartsWith("dev-", StringComparison.OrdinalIgnoreCase)))
    throw new InvalidOperationException("A dedicated JWT signing key of at least 32 bytes is required.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Keep JWT claim names as-is ("sub", "email", etc.) — prevents mapping to ClaimTypes URIs
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "statera",
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "statera-web",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

// Authorization policies
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, FacilityAccessHandler>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Authenticated", policy => policy.RequireAuthenticatedUser());
    options.AddPolicy("OwnerOnly", policy =>
        policy.RequireAuthenticatedUser().RequireClaim("system_role", "Owner"));
    options.AddPolicy("FacilityAccess", policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new FacilityAccessRequirement()));
});

builder.Services.AddScoped<IRepository, EfRepository>();
builder.Services.AddScoped<LicensePolicyService>();
builder.Services.AddScoped<SchedulerSuggestionService>();
builder.Services.AddHttpClient();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "Statera AI API", Version = "v1" });
    o.CustomSchemaIds(t => t.FullName);
    // Enable Bearer token auth in Swagger UI
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token (without 'Bearer ' prefix)"
    });
    o.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("public-form", ctx =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            (ctx.Connection.RemoteIpAddress?.ToString(), ctx.Request.Path.StartsWithSegments("/api/v1/auth")),
            _ => new() { PermitLimit = 12, Window = TimeSpan.FromMinutes(1) }));
});
builder.Services.AddProblemDetails();
var app = builder.Build();

if (!app.Environment.IsDevelopment()) app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Statera AI API v1"));

    app.MapGet("/", () => Results.Redirect("/swagger"));
}

app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["Referrer-Policy"] = "strict-origin";
    ctx.Response.Headers["Content-Security-Policy"] = "frame-ancestors 'none'; base-uri 'self'; object-src 'none'";
    if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.Headers.CacheControl = "no-store";
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Versioned API group
var v1 = app.MapGroup("/api/v1");

// Map endpoint modules
v1.MapPingEndpoints();
v1.MapHealthEndpoints();

v1.MapLeads();
var marketing = app.Configuration.GetValue("Launch:MarketingOnly", !app.Environment.IsDevelopment());
v1.MapAuthEndpoints(marketing);
if (!marketing)
{
v1.MapGroup("").RequireAuthorization("OwnerOnly").MapUsersEndpoints();
var secured = v1.MapGroup("").RequireAuthorization().AddEndpointFilter<Statera.Api.Authorization.FacilityScopeFilter>();
secured.MapFacilitiesEndpoints();
secured.MapUnitsEndpoints();
secured.MapStaffEndpoints();
secured.MapAssignmentsEndpoints();
secured.MapSchedulesEndpoints();
secured.MapSchedulerEndpoints();
secured.MapTemplatesEndpoints();
v1.MapGroup("").RequireAuthorization("OwnerOnly").MapRequestsEndpoints();
secured.MapConstraintsEndpoints();
secured.MapForecastEndpoints();
secured.MapRolesEndpoints();
secured.MapTimeOffEndpoints();
secured.MapDemandTemplatesEndpoints();
secured.MapTimeClockEndpoints();
secured.MapChatEndpoints();
secured.MapHelpEndpoints();
secured.MapOpenShiftEndpoints();
secured.MapIntegrationsEndpoints();
    if (app.Configuration.GetValue<bool>("Launch:SandboxBilling")) v1.MapBillingEndpoints();
}
app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

// Deployment applies reviewed migrations separately from web startup.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    await DevDataSeeder.ResetAndSeedAsync(
        scope.ServiceProvider,
        scope.ServiceProvider.GetRequiredService<ILogger<Program>>(),
        true,
        resetDatabase: app.Configuration.GetValue<bool>("Development:ResetDatabase")
    );
}

app.Run();

public partial class Program { }
