using System.Globalization;
using System.Security.Claims;

namespace DiveMarketplace.Controllers;

internal static class ClaimsPrincipalExtensions
{
    internal static int GetRequiredUserId(this ClaimsPrincipal principal) =>
        int.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The authenticated principal has no user identifier."),
            CultureInfo.InvariantCulture);
}
