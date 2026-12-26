using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Nafas.Models;
using Nafas.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace Nafas.Controllers;

public class HomeController : Controller
{
    private readonly NafasDbContext _db;

    public HomeController(NafasDbContext db) => _db = db;

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        List<HomeTherapist> profiles = [];
        try
        {
            var candidates = await _db.TherapistProfiles.AsNoTracking()
                .Where(p => p.IsDirectoryListed && p.TherapistUser.AccountStatus == "Active" &&
                    p.TherapistUser.Role.RoleName == "Therapist")
                .OrderBy(p => p.TherapistUser.DisplayName)
                .Select(p => new { p.TherapistUserId, p.TherapistUser.DisplayName })
                .ToListAsync(cancellationToken);
            foreach (var candidate in candidates)
            {
                var application = await TherapistPricingOperations.ApprovedApplicationAsync(_db, candidate.TherapistUserId);
                if (application is null) continue;
                profiles.Add(new(candidate.TherapistUserId, candidate.DisplayName, application.ProfessionalTitle,
                    application.Specialization, application.Languages));
                if (profiles.Count == 8) break;
            }
        }
        catch (SqlException)
        {
            // The public homepage remains available when the directory cannot be read.
            profiles.Clear();
        }
        return View(profiles);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

public sealed record HomeTherapist(int Id, string Name, string Title, string Specialization, string? Languages);
