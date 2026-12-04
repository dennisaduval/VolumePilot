using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VolumePilot.HQ.Api.Persistence;
using VolumePilot.HQ.Api.Platform;
using Xunit;

namespace VolumePilot.HQ.Api.Tests;

public sealed class PlatformAuthorizationTests
{
    [Fact]
    public async Task AnonymousCannotReadPlatformSessionOrDiagnostics()
    {
        using var factory = new HqApiFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/platform/session", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/diagnostics/build", Ct)).StatusCode);
    }

    [Theory]
    [InlineData("Owner")]
    [InlineData("Admin")]
    [InlineData("Employee")]
    [InlineData("Contractor")]
    [InlineData("Client")]
    [InlineData("Customer")]
    [InlineData("PlatformOwner")]
    public async Task StudioRolesNeverGrantPlatformAccess(string role)
    {
        using var factory = new HqApiFactory();
        using var client = factory.CreateClient();
        var bootstrap = await PostAsync(client, "/api/dev/bootstrap", new
        {
            companyName = "Isolated Studio", email = "studio@example.test", password = "VolumePilot!123",
        });
        Assert.Equal(HttpStatusCode.Created, bootstrap.StatusCode);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HqDbContext>();
            await db.CompanyMemberships.IgnoreQueryFilters()
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Role, role), Ct);
        }
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/platform/session?role=PlatformOwner");
        request.Headers.Add("X-Platform-Role", "PlatformOwner");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(request, Ct)).StatusCode);
    }

    [Theory]
    [InlineData(PlatformAccess.Owner)]
    [InlineData(PlatformAccess.Administrator)]
    public async Task PlatformOnlyAccountCannotSelectOrReadStudioAndRevocationIsImmediate(string role)
    {
        using var factory = new HqApiFactory();
        using var studioClient = factory.CreateClient();
        var bootstrap = await PostAsync(studioClient, "/api/dev/bootstrap", new
        {
            companyName = "Private Studio", email = "studio@example.test", password = "VolumePilot!123",
        });
        bootstrap.EnsureSuccessStatusCode();
        var studio = await bootstrap.Content.ReadFromJsonAsync<JsonElement>(Ct);
        var companyId = studio.GetProperty("activeCompanyId").GetString();
        var organization = await PostAsync(studioClient, "/api/organizations", new { name = "Private School" });
        Assert.Equal(HttpStatusCode.Created, organization.StatusCode);

        using var client = factory.CreateClient();
        var userId = await CreatePlatformUserAsync(factory, role);
        var login = await PostAsync(client, "/api/auth/login", new
        {
            email = "platform@example.test", password = "VolumePilot!123",
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var loginSession = await login.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal(JsonValueKind.Null, loginSession.GetProperty("activeCompanyId").ValueKind);
        Assert.Empty(loginSession.GetProperty("companies").EnumerateArray());

        var response = await client.GetAsync("/api/platform/session", Ct);
        response.EnsureSuccessStatusCode();
        Assert.True(response.Headers.CacheControl?.NoStore);
        var session = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal(role, session.GetProperty("role").GetString());
        Assert.Equal("0.2.0", session.GetProperty("api").GetProperty("version").GetString());

        var selection = await PostAsync(client, "/api/auth/active-company", new { companyId });
        Assert.Equal(HttpStatusCode.Forbidden, selection.StatusCode);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/organizations?tenantId={companyId}");
        request.Headers.Add("X-Tenant-Id", companyId);
        Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(request, Ct)).StatusCode);
        // The explicit owner session still sees its own organization.
        var organizations = await studioClient.GetFromJsonAsync<JsonElement>("/api/organizations", Ct);
        Assert.Single(organizations.EnumerateArray());

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HqDbContext>();
            await db.UserClaims.Where(x => x.UserId == userId).ExecuteDeleteAsync(Ct);
        }
        // The cookie still contains the old Identity claim. The persisted grant must win.
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/platform/session", Ct)).StatusCode);
    }

    [Fact]
    public async Task UnrecognizedPlatformGrantCannotSignInWithoutMembership()
    {
        using var factory = new HqApiFactory();
        using var client = factory.CreateClient();
        await CreatePlatformUserAsync(factory, "Owner");
        var response = await PostAsync(client, "/api/auth/login", new
        {
            email = "platform@example.test", password = "VolumePilot!123",
        });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LockingPlatformAccountRevokesExistingSessionAccess()
    {
        using var factory = new HqApiFactory();
        using var client = factory.CreateClient();
        var userId = await CreatePlatformUserAsync(factory, PlatformAccess.Owner);
        (await PostAsync(client, "/api/auth/login", new
        {
            email = "platform@example.test", password = "VolumePilot!123",
        })).EnsureSuccessStatusCode();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<HqUser>>();
            var user = await users.FindByIdAsync(userId);
            Assert.True((await users.SetLockoutEndDateAsync(user!, DateTimeOffset.UtcNow.AddHours(1))).Succeeded);
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/platform/session", Ct)).StatusCode);
    }

    private static async Task<string> CreatePlatformUserAsync(HqApiFactory factory, string role)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<HqUser>>();
        var user = new HqUser { UserName = "platform@example.test", Email = "platform@example.test", EmailConfirmed = true };
        Assert.True((await users.CreateAsync(user, "VolumePilot!123")).Succeeded);
        Assert.True((await users.AddClaimAsync(user, new Claim(PlatformAccess.RoleClaim, role))).Succeeded);
        return user.Id;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body)
    {
        var csrf = await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf", Ct);
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", csrf.GetProperty("requestToken").GetString());
        return await client.SendAsync(request, Ct);
    }
}
