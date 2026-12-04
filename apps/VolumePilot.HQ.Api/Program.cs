using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using VolumePilot.HQ.Api.Authentication;
using VolumePilot.HQ.Api.Persistence;
using VolumePilot.HQ.Api.Work;
using VolumePilot.HQ.Api.Platform;
using VolumePilot.HQ.Api.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddSimpleConsole(options => options.IncludeScopes = true);

builder.Services.AddProblemDetails();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<TenantContext>();
builder.Services.AddScoped<ITenantContext>(services => services.GetRequiredService<TenantContext>());
if (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddSingleton<DevelopmentInvitationDelivery>();
    builder.Services.AddSingleton<IInvitationDelivery>(services => services.GetRequiredService<DevelopmentInvitationDelivery>());
}
else
{
    builder.Services.AddSingleton<IInvitationDelivery, UnavailableInvitationDelivery>();
}

var connectionString = builder.Configuration.GetConnectionString("HqDatabase");
if (builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(connectionString))
{
    connectionString = $"Data Source={Path.Combine(builder.Environment.ContentRootPath, "volumepilot-hq.dev.db")}";
}

if (builder.Environment.IsEnvironment("Testing") && string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Testing requires an isolated HqDatabase connection string.");
}

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Configure the HqDatabase connection string before starting HQ outside Development.");
}

builder.Services.AddDbContext<HqDbContext>(options =>
{
    if (connectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlite(connectionString);
    }
    else
    {
        options.UseNpgsql(connectionString);
    }
});

builder.Services.AddIdentityCore<HqUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedEmail = true;
        options.Password.RequiredLength = 12;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<HqDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddIdentityCookies();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = ".VolumePilot.HQ.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing")
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromHours(12);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
builder.Services.AddScoped<PlatformAccess>();
builder.Services.AddScoped<IAuthorizationHandler, PlatformAuthorizationHandler>();
builder.Services.AddAuthorization(options => options.AddPolicy(PlatformAccess.Policy, policy =>
    policy.RequireAuthenticatedUser().AddRequirements(new PlatformAdministratorRequirement())));
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = ".VolumePilot.HQ.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing")
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("authentication", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 8,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true,
        }));
});

var app = builder.Build();
app.Logger.LogInformation("Starting HQ API {ApplicationVersion} build {BuildId}",
    ApplicationBuild.Current.Version, ApplicationBuild.Current.BuildId);

app.UseExceptionHandler();
app.Use(async (context, next) =>
{
    using var logScope = app.Logger.BeginScope("ApplicationVersion={ApplicationVersion} BuildId={BuildId}",
        ApplicationBuild.Current.Version, ApplicationBuild.Current.BuildId);
    await next(context);
});
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<HqDbContext>();
    await db.Database.EnsureCreatedAsync();
}

app.MapGet("/health/live", () => TypedResults.Ok(new { status = "ok" }))
    .WithName("HealthLive");

app.MapGet("/api/health", () => TypedResults.Ok(new
{
    service = "VolumePilot HQ API",
    status = "ok",
}))
    .WithName("GetApiHealth");

app.MapHqAuthEndpoints();
app.MapGet("/api/diagnostics/build", (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(ApplicationBuild.Current);
}).RequireAuthorization();
app.MapPlatformEndpoints();
app.MapInvitationEndpoints();
app.MapOperationalEndpoints();
app.MapCorrectionEndpoints();
if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
{
    app.MapDevelopmentBootstrapEndpoints();
    app.MapDevelopmentInvitationEndpoints();
}

app.Run();

public partial class Program
{
}
