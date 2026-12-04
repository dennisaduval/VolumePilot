using System.Security.Claims;
using VolumePilot.HQ.Api.Diagnostics;

namespace VolumePilot.HQ.Api.Platform;

public static class PlatformEndpoints
{
    public static IEndpointRouteBuilder MapPlatformEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var platform = endpoints.MapGroup("/api/platform")
            .RequireAuthorization(PlatformAccess.Policy);

        platform.MapGet("/session", async (
            HttpContext context, PlatformAccess access, CancellationToken ct) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var role = await access.GetRoleAsync(
                context.User.FindFirstValue(ClaimTypes.NameIdentifier), ct);
            if (role is null) return Results.Forbid();
            return Results.Ok(new
            {
                application = "Volume HQ",
                role,
                api = ApplicationBuild.Current,
            });
        });

        return endpoints;
    }
}
