using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Nafas.Controllers;

public partial class SharedController : Controller
{
    public IActionResult AccountStatus()
    {
        return View();
    }

    public async Task<IActionResult> HelpSupport()
    {
        if (User.IsInRole("Personal User") &&
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            ViewData["PersonalLanguage"] = await _db.UserProfiles.AsNoTracking()
                .Where(profile => profile.UserId == userId)
                .Select(profile => profile.PreferredLanguage).SingleOrDefaultAsync();
            return View("PersonalHelpSupport");
        }
        return View();
    }

    public IActionResult UrgentSupport()
    {
        return View();
    }
}
