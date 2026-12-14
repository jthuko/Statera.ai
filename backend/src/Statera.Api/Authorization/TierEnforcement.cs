using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Statera.Api.Authorization;

/// <summary>
/// Helpers for enforcing plan tier requirements on API endpoints.
/// Trial users always pass (they have full Growth-equivalent access).
/// Starter users are blocked from Growth+ features.
/// </summary>
public static class TierEnforcement
{
    public static bool CanAccessGrowthFeature(HttpContext ctx) =>
        ctx.Items[typeof(TierEnforcement)] is true;

    /// <summary>Returns a 402 Payment Required response with upgrade details.</summary>
    public static IResult UpgradeRequired() =>
        Results.Json(
            new { error = "upgrade_required", requiredTier = "Growth",
                  message = "This feature requires the Growth plan or higher." },
            statusCode: 402);
}
