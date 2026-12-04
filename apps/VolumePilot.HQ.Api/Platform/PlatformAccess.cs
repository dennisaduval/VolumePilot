using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using VolumePilot.HQ.Api.Persistence;

namespace VolumePilot.HQ.Api.Platform;

/// <summary>Platform grants are persisted Identity claims, never company membership roles.</summary>
public sealed class PlatformAccess(HqDbContext db)
{
    public const string Policy = "PlatformAdministration";
    public const string RoleClaim = "vp:platform_role";
    public const string Owner = "PlatformOwner";
    public const string Administrator = "PlatformAdministrator";

    public async Task<string?> GetRoleAsync(string? userId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userId)) return null;
        var now = DateTimeOffset.UtcNow;
        var roles = await (from claim in db.UserClaims.AsNoTracking()
                           join user in db.Users.AsNoTracking() on claim.UserId equals user.Id
                           where user.Id == userId && user.EmailConfirmed &&
                               (user.LockoutEnd == null || user.LockoutEnd <= now) &&
                               claim.ClaimType == RoleClaim &&
                               (claim.ClaimValue == Owner || claim.ClaimValue == Administrator)
                           select claim.ClaimValue).ToListAsync(ct);
        return roles.Contains(Owner) ? Owner : roles.Contains(Administrator) ? Administrator : null;
    }
}

public sealed class PlatformAdministratorRequirement : IAuthorizationRequirement;

public sealed class PlatformAuthorizationHandler(
    PlatformAccess access,
    IHttpContextAccessor httpContextAccessor) : AuthorizationHandler<PlatformAdministratorRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context, PlatformAdministratorRequirement requirement)
    {
        // Re-read grants on every request so revocation does not wait for cookie expiry.
        if (context.User.Identity?.IsAuthenticated == true &&
            await access.GetRoleAsync(context.User.FindFirstValue(ClaimTypes.NameIdentifier),
                httpContextAccessor.HttpContext?.RequestAborted ?? CancellationToken.None) is not null)
        {
            context.Succeed(requirement);
        }
    }
}
