using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;

namespace Nafas.Authentication;

public sealed class NafasCookieEvents : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var userIdText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdText, out var userId))
        {
            await RejectAsync(context);
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<NafasDbContext>();
        if (DemoDatabasePolicy.IsTherapistConnection(db.Database.GetDbConnection().ConnectionString))
        {
            var epoch = await TherapistDemoSessions.GetEpochAsync(db, context.HttpContext.RequestAborted);
            if (!TherapistDemoSessions.Matches(context.Principal?.FindFirstValue(TherapistDemoSessions.EpochClaim), epoch))
            {
                await RejectAsync(context);
                return;
            }
        }
        var currentUser = await db.Users.AsNoTracking()
            .Where(user => user.UserId == userId)
            .Select(user => new { user.AccountStatus, user.Role.RoleName })
            .SingleOrDefaultAsync(context.HttpContext.RequestAborted);

        var cookieRole = context.Principal?.FindFirstValue(ClaimTypes.Role);
        if (currentUser is null || !string.Equals(currentUser.AccountStatus, "Active", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(currentUser.RoleName, cookieRole, StringComparison.Ordinal))
        {
            await RejectAsync(context);
        }
    }

    private static async Task RejectAsync(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
