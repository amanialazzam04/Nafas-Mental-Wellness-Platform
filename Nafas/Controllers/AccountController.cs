using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;
using Nafas.Models;

namespace Nafas.Controllers;

public class AccountController : Controller
{
    private const string InvalidCredentialsMessage = "The email or password is incorrect, or the account is unavailable. / البريد الإلكتروني أو كلمة المرور غير صحيحة أو أن الحساب غير متاح.";
    private static readonly PasswordHasher<User> PasswordHasher = new();
    private static readonly string DummyPasswordHash = PasswordHasher.HashPassword(new User(), "Nafas-Dummy-Password-Only-For-Timing-Checks-123!");
    private readonly NafasDbContext _db;
    private readonly ILogger<AccountController> _logger;

    public AccountController(NafasDbContext db, ILogger<AccountController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login()
    {
        // An explicit sign-in request always displays the form. Existing sessions
        // continue through the authorized account action or a successful login.
        return View(new AccountLoginViewModel());
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Continue()
    {
        var role = User.FindFirstValue(ClaimTypes.Role);
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
            role is not ("Personal User" or "Family Member" or "Therapist" or "Admin"))
            return Forbid();

        return await RedirectToRoleLandingAsync(userId, role);
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(AccountLoginViewModel model)
    {
        model.Email = NormalizeEmail(model.Email);
        RevalidateProperty(model, nameof(model.Email), model.Email, ModelState);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var normalizedEmail = model.Email;
        // Read before password verification so a concurrent recovery cannot issue a new-epoch
        // session based on the old password.
        long? demoEpoch = DemoDatabasePolicy.IsTherapistConnection(_db.Database.GetDbConnection().ConnectionString)
            ? await TherapistDemoSessions.GetEpochAsync(_db, HttpContext.RequestAborted)
            : null;
        var user = await _db.Users.AsNoTracking()
            .Include(account => account.Role)
            .SingleOrDefaultAsync(account => account.Email == normalizedEmail);

        var passwordUser = user ?? new User();
        var passwordHash = user?.PasswordHash ?? DummyPasswordHash;
        var passwordResult = PasswordHasher.VerifyHashedPassword(passwordUser, passwordHash, model.Password);

        if (user is null || passwordResult == PasswordVerificationResult.Failed ||
            !string.Equals(user.AccountStatus, "Active", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(string.Empty, InvalidCredentialsMessage);
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.DisplayName),
            new(ClaimTypes.Role, user.Role.RoleName),
            new(ClaimTypes.Email, user.Email),
            new("DisplayName", user.DisplayName)
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        if (demoEpoch is long epoch)
            ((ClaimsIdentity)principal.Identity!).AddClaim(new Claim(TherapistDemoSessions.EpochClaim, TherapistDemoSessions.Format(epoch)));
        var properties = new AuthenticationProperties
        {
            IsPersistent = false,
            AllowRefresh = true,
            IssuedUtc = DateTimeOffset.UtcNow,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
        };

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
        return await RedirectToRoleLandingAsync(user.UserId, user.Role.RoleName);
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register()
    {
        return View(new AccountRegisterViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("register")]
    public async Task<IActionResult> Register(AccountRegisterViewModel model)
    {
        model.FullName = (model.FullName ?? string.Empty).Trim();
        RevalidateProperty(model, nameof(model.FullName), model.FullName, ModelState);
        model.Email = NormalizeEmail(model.Email);
        RevalidateProperty(model, nameof(model.Email), model.Email, ModelState);

        if (!model.TermsAccepted)
        {
            ModelState.AddModelError(nameof(model.TermsAccepted), "Accept the terms and privacy guidelines to continue. / وافق على الشروط وإرشادات الخصوصية للمتابعة.");
        }

        var roleName = PublicRoleName(model.AccountType);
        if (roleName is null)
        {
            ModelState.AddModelError(nameof(model.AccountType), "This account type is not available for public registration. / نوع الحساب هذا غير متاح للتسجيل العام.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var normalizedEmail = model.Email;
        if (await _db.Users.AnyAsync(user => user.Email == normalizedEmail))
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists. / يوجد حساب مسجل بهذا البريد الإلكتروني.");
            return View(model);
        }

        var role = await _db.Roles.SingleOrDefaultAsync(item => item.RoleName == roleName);
        if (role is null)
        {
            _logger.LogError("A required public registration role is missing from NafasDB.");
            ModelState.AddModelError(string.Empty, "Registration is temporarily unavailable. Please try again later. / التسجيل غير متاح مؤقتًا. حاول مرة أخرى لاحقًا.");
            return View(model);
        }

        var user = new User
        {
            RoleId = role.RoleId,
            Email = normalizedEmail,
            DisplayName = model.FullName.Trim(),
            PasswordHash = string.Empty,
            UserProfile = new UserProfile
            {
                PreferredLanguage = "ar"
            }
        };
        user.PasswordHash = PasswordHasher.HashPassword(user, model.Password);

        _db.Users.Add(user);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists. / يوجد حساب مسجل بهذا البريد الإلكتروني.");
            return View(model);
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Database rejected a new Nafas account registration.");
            ModelState.AddModelError(string.Empty, "Registration is temporarily unavailable. Please try again later. / التسجيل غير متاح مؤقتًا. حاول مرة أخرى لاحقًا.");
            return View(model);
        }

        TempData["AccountNotice"] = "Your Nafas account was created successfully. Please sign in to continue. / تم إنشاء حسابك في نَفَس بنجاح. سجّل الدخول للمتابعة.";
        return RedirectToAction(nameof(Login));
    }

    [Authorize]
    [HttpGet]
    public IActionResult Logout()
    {
        return View();
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LogoutConfirmed()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private async Task<IActionResult> RedirectToRoleLandingAsync(int userId, string roleName)
    {
        if (roleName == "Personal User")
        {
            return await RedirectToOnboardingOrDashboardAsync(userId, "Personal");
        }

        if (roleName == "Family Member")
        {
            return await RedirectToOnboardingOrDashboardAsync(userId, "Family");
        }

        if (roleName == "Therapist")
        {
            var latestApplicationId = await _db.TherapistApplications.AsNoTracking()
                .Where(application => application.TherapistUserId == userId)
                .OrderByDescending(application => application.ApplicationNumber)
                .ThenByDescending(application => application.SubmittedAt)
                .ThenByDescending(application => application.ApplicationId)
                .Select(application => (int?)application.ApplicationId)
                .FirstOrDefaultAsync();

            if (latestApplicationId is null)
            {
                return RedirectToAction("Application", "Therapist");
            }

            var latestStatus = await _db.TherapistApplicationStatusHistories.AsNoTracking()
                .Where(history => history.ApplicationId == latestApplicationId.Value)
                .OrderByDescending(history => history.ChangedAt)
                .ThenByDescending(history => history.ApplicationStatusHistoryId)
                .Select(history => history.ApplicationStatus)
                .FirstOrDefaultAsync();

            return string.Equals(latestStatus, "Approved", StringComparison.OrdinalIgnoreCase)
                ? RedirectToAction("Dashboard", "Therapist")
                : RedirectToAction("Application", "Therapist");
        }

        return roleName switch
        {
            "Admin" => RedirectToAction("Dashboard", "Admin"),
            _ => RedirectToAction("Index", "Home")
        };
    }

    private async Task<IActionResult> RedirectToOnboardingOrDashboardAsync(int userId, string controller)
    {
        var completedAt = await _db.UserProfiles.AsNoTracking()
            .Where(profile => profile.UserId == userId)
            .Select(profile => profile.OnboardingCompletedAt)
            .SingleOrDefaultAsync();

        return completedAt is null
            ? RedirectToAction("Onboarding", controller)
            : RedirectToAction("Dashboard", controller);
    }

    private static string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    private static void RevalidateProperty<TModel, TValue>(TModel model, string propertyName, TValue value, ModelStateDictionary modelState)
    {
        modelState.Remove(propertyName);
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model!) { MemberName = propertyName };
        Validator.TryValidateProperty(value, validationContext, validationResults);
        foreach (var result in validationResults)
        {
            modelState.AddModelError(propertyName, result.ErrorMessage ?? "The value is invalid.");
        }
    }

    private static string? PublicRoleName(string? accountType) => accountType?.Trim().ToLowerInvariant() switch
    {
        "user" => "Personal User",
        "family" => "Family Member",
        "therapist" => "Therapist",
        _ => null
    };

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.GetBaseException() is SqlException { Number: 2601 or 2627 };
    }
}
