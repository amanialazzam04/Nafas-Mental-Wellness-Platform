using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;
using Nafas.Models;
using Nafas.Services.AiDevelopment;
using Nafas.Services.LocalAi;

namespace Nafas.Controllers;

[Authorize(Roles = "Family Member")]
public partial class FamilyController : Controller
{
    private static readonly HashSet<string> SupportingRoles = new(StringComparer.Ordinal)
    {
        "A family member", "A friend", "A partner", "Someone else", "I am here to learn"
    };
    private static readonly HashSet<string> GoalOptions = new(StringComparer.Ordinal)
    {
        "Understanding depression", "Understanding anxiety", "Improving communication",
        "Providing emotional support", "Understanding crisis situations",
        "Taking care of myself while supporting others"
    };

    private readonly NafasDbContext _db;

    public FamilyController(NafasDbContext db)
    {
        _db = db;
    }

    public IActionResult Index() => RedirectToAction(nameof(Dashboard));

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Dashboard()
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        var user = await FindCurrentFamilyUserAsync(userId);
        if (user is null) return Forbid();
        Response.Headers.CacheControl = "private, no-store, no-cache, max-age=0";
        var model = await FamilyDashboardOperations.BuildAsync(_db, userId);
        return model is null ? Forbid() : View(model);
    }

    public IActionResult Academy() => View();

    [HttpGet]
    public IActionResult Learning() => View();

    [HttpGet]
    public IActionResult CaregiverWellbeing() => View();

    [HttpGet]
    public IActionResult HelpSupport() => View();

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Consultations()
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (await FindCurrentFamilyUserAsync(userId) is null) return Forbid();
        Response.Headers.CacheControl = "private, no-store, no-cache, max-age=0";
        var model=await ConsultationOperations.UserPageAsync(_db, userId, "Family Member", TempData["ConsultationFeedback"] as string);
        await HttpContext.RequestServices.GetRequiredService<MediaRoomOperations>().MarkAvailable(userId,model.Sessions);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestConsultation(ConsultationInput input)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (await FindCurrentFamilyUserAsync(userId) is null) return Forbid();

        TempData["ConsultationFeedback"] = ModelState.IsValid
            ? await ConsultationOperations.SubmitAsync(_db, userId, "Family Member", input) ?? "Consultation request submitted."
            : "Review the consultation details.";
        return RedirectToAction(nameof(Consultations));
    }

    [HttpGet, ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> SubscriptionData()
    {
        if(!TryGetAuthenticatedUserId(out var id) || await FindCurrentFamilyUserAsync(id) is null) return Forbid();
        return Json(await SubscriptionDisplayOperations.ReadAsync(_db,id,"Family"));
    }
    [HttpGet, ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> ProfileSettings()
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        var user = await FindCurrentFamilyUserAsync(userId);
        if (user?.UserProfile is null) return NotFound();

        var model = new FamilyProfileViewModel
        {
            DisplayName = user.DisplayName,
            Email = user.Email,
            PreferredLanguage = user.UserProfile.PreferredLanguage.Trim(),
            ReceiveEducationalTips = await NotificationOperations.IsEducationalTipsEnabledAsync(_db, userId)
        };
        Response.Headers.CacheControl = "private, no-store, no-cache, max-age=0";
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(FamilyProfileViewModel model)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        var user = await FindCurrentFamilyUserAsync(userId);
        if (user?.UserProfile is null) return NotFound();

        model.Email = user.Email;
        model.PreferredLanguage = user.UserProfile.PreferredLanguage.Trim();
        model.ReceiveEducationalTips = await NotificationOperations.IsEducationalTipsEnabledAsync(_db, userId);
        var displayName = model.DisplayName?.Trim() ?? string.Empty;
        if (displayName.Length is < 2 or > 80)
            ModelState.AddModelError(nameof(model.DisplayName), "Display name must be between 2 and 80 characters.");
        if (!ModelState.IsValid) return View(nameof(ProfileSettings), model);

        user.DisplayName = displayName;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await RefreshDisplayNameClaimAsync(user.DisplayName);
        TempData["FamilyProfileFeedback"] = "Profile updated successfully.";
        return RedirectToAction(nameof(ProfileSettings));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePreferredLanguage(string preferredLanguage)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (preferredLanguage is not ("ar" or "en")) return BadRequest();

        var user = await FindCurrentFamilyUserAsync(userId);
        if (user?.UserProfile is null) return NotFound();

        if (string.Equals(user.UserProfile.PreferredLanguage.Trim(), preferredLanguage, StringComparison.Ordinal))
            return NoContent();

        user.UserProfile.PreferredLanguage = preferredLanguage;
        user.UserProfile.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    public IActionResult HelpSafety() => View();

    [HttpGet]
    public async Task<IActionResult> MyLovedOnes()
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        var user = await FindCurrentFamilyUserAsync(userId);
        if (user is null) return Forbid();
        var model = await FamilyConnectionOperations.BuildViewModelAsync(
            _db, userId, TempData["ConnectionFeedback"] as string);
        await FamilyPermissionOperations.AttachFamilyPermissionVisibilityAsync(_db, userId, model);
        await FamilySupportMessageOperations.AttachFamilyUsageAsync(_db, userId, model);
        ViewBag.SupportFeedback = TempData["SupportMessageFeedback"] as string;
        Response.Headers.CacheControl = "private, no-store, no-cache, max-age=0";
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendSupportMessage(FamilySupportMessageSendInputModel model)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        var result = ModelState.IsValid
            ? await FamilySupportMessageOperations.SendAsync(_db, userId, model.ConnectionId, model.MessageCode)
            : FamilySupportMessageSendResult.InvalidMessage;
        TempData["SupportMessageFeedback"] = result switch
        {
            FamilySupportMessageSendResult.Sent => "Your supportive message was sent.",
            FamilySupportMessageSendResult.DailyLimitReached => "You have reached the daily limit of three support messages for this connection.",
            FamilySupportMessageSendResult.InvalidMessage => "Choose one of the approved support messages.",
            FamilySupportMessageSendResult.TemporarilyUnavailable => "The message could not be sent right now. Please try again.",
            _ => "This connection is not currently allowed to receive support messages."
        };
        return RedirectToAction(nameof(MyLovedOnes));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkNotificationRead(long notificationId)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (await FindCurrentFamilyUserAsync(userId) is null) return Forbid();
        await NotificationOperations.MarkReadAsync(_db, userId, notificationId);
        return RedirectToAction(nameof(Dashboard));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllNotificationsRead()
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (await FindCurrentFamilyUserAsync(userId) is null) return Forbid();
        await NotificationOperations.MarkAllReadAsync(_db, userId);
        return RedirectToAction(nameof(Dashboard));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateNotificationPreferences(NotificationPreferenceInputModel model)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (!ModelState.IsValid || !await NotificationOperations.SetEducationalTipsAsync(
                _db, userId, "Family Member", model.EducationalTipsEnabled)) return Forbid();
        TempData["FamilyProfileFeedback"] = "Notification preferences updated.";
        return RedirectToAction(nameof(ProfileSettings));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestConnection(FamilyConnectionRequestInputModel model)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (ModelState.IsValid)
            await FamilyConnectionOperations.CreateRequestAsync(_db, userId, model.Email);

        // This response is deliberately identical whether the address is unknown, ineligible, or throttled.
        TempData["ConnectionFeedback"] = "Request processed. If the email belongs to an eligible account, it will appear in your requests.";
        return RedirectToAction(nameof(MyLovedOnes));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateConnection(FamilyConnectionTransitionInputModel model)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        var updated = ModelState.IsValid && await FamilyConnectionOperations.TransitionAsync(
            _db, userId, model.ConnectionId, model.Action);
        if (updated) await HttpContext.RequestServices.GetRequiredService<MediaRoomOperations>().Recover(false);
        TempData["ConnectionFeedback"] = updated
            ? "Connection request updated."
            : "The connection request could not be updated. Refresh and try again.";
        return RedirectToAction(nameof(MyLovedOnes));
    }

    [HttpGet]
    public async Task<IActionResult> Onboarding()
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (await IsOnboardingCompleteAsync(userId)) return RedirectToAction(nameof(Dashboard));

        var preference = await _db.FamilyOnboardingPreferences.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == userId);
        var goals = await _db.FamilyOnboardingGoals.AsNoTracking()
            .Where(item => item.UserId == userId)
            .Select(item => item.GoalCode)
            .ToListAsync();
        ViewBag.PreferredLanguage = await _db.UserProfiles.AsNoTracking()
            .Where(profile => profile.UserId == userId)
            .Select(profile => profile.PreferredLanguage)
            .SingleOrDefaultAsync() ?? "ar";
        ViewBag.AccountEmail = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        ViewBag.AccountName = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
        return View(new FamilyOnboardingViewModel
        {
            SupportingRole = preference?.SupportingRole,
            Goals = goals
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveOnboardingProgress(FamilyOnboardingViewModel model)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (await IsOnboardingCompleteAsync(userId)) return Conflict();

        var user = await FindCurrentFamilyUserAsync(userId);
        if (user?.UserProfile is null) return NotFound();

        var supportingRole = model.SupportingRole?.Trim();
        if (!string.IsNullOrEmpty(supportingRole) && !SupportingRoles.Contains(supportingRole))
            return BadRequest();

        var selectedGoals = model.Goals ?? [];
        if (!ContainsOnly(selectedGoals, GoalOptions)) return BadRequest();

        await SaveOnboardingSelectionsAsync(userId, supportingRole, selectedGoals, DateTime.UtcNow);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteOnboarding(FamilyOnboardingViewModel model)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (await IsOnboardingCompleteAsync(userId)) return RedirectToAction(nameof(Dashboard));

        var supportingRole = model.SupportingRole?.Trim();
        if ((!model.Skipped && !SupportingRoles.Contains(supportingRole ?? string.Empty)) ||
            (!string.IsNullOrEmpty(supportingRole) && !SupportingRoles.Contains(supportingRole)))
        {
            ModelState.AddModelError(string.Empty,
                "Choose who brings you here, or use Skip to continue. / اختر ما يصف سبب وجودك هنا، أو اضغط تخطي للمتابعة.");
            return await OnboardingViewAsync(model, userId);
        }

        var selectedGoals = model.Goals ?? [];
        if (!ContainsOnly(selectedGoals, GoalOptions))
        {
            ModelState.AddModelError(string.Empty,
                "Some selected topics are invalid. Please review your choices. / بعض المواضيع المختارة غير صالحة. راجع اختياراتك.");
            return await OnboardingViewAsync(model, userId);
        }

        var profile = await _db.UserProfiles.SingleOrDefaultAsync(item => item.UserId == userId);
        if (profile is null)
        {
            ModelState.AddModelError(string.Empty,
                "Your profile could not be loaded. Please contact support. / تعذر تحميل ملفك الشخصي. يرجى التواصل مع الدعم.");
            return await OnboardingViewAsync(model, userId);
        }

        var now = DateTime.UtcNow;
        await SaveOnboardingSelectionsAsync(userId, supportingRole, selectedGoals, now);
        profile.OnboardingCompletedAt ??= now;
        profile.UpdatedAt = now;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Dashboard));
    }

    public IActionResult PracticeConversations() => View();

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> SharedWellness(int? connectionId)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        var familyUser = await _db.Users.AsNoTracking().Include(user => user.Role)
            .SingleOrDefaultAsync(user => user.UserId == userId && user.AccountStatus == "Active");
        if (familyUser?.Role.RoleName != "Family Member") return Forbid();

        var model = await FamilyWellnessOperations.BuildAsync(_db, userId, connectionId);
        if (model is null) return NotFound();
        Response.Headers.CacheControl = "private, no-store, no-cache, max-age=0";
        Response.Headers.Pragma = "no-cache";
        return View(model);
    }

    public IActionResult SupportGuidance() => View();

    private async Task<bool> VerifyFamilyAiAsync(CancellationToken ct)
    {
        var gate = HttpContext.RequestServices.GetRequiredService<DemoAiDevelopmentGate>();
        if (!gate.Enabled || !TryGetAuthenticatedUserId(out var id) ||
            await FindCurrentFamilyUserAsync(id) is null) return false;
        await gate.Guard!.EnsureAsync(_db, ct);
        return true;
    }

    private AiDevelopmentCoordinator FamilyCoordinator =>
        HttpContext.RequestServices.GetRequiredService<AiDevelopmentCoordinator>();

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> FamilyAiConsentStatus(CancellationToken ct)
    {
        if (!await VerifyFamilyAiAsync(ct) || !TryGetAuthenticatedUserId(out var id)) return NotFound();
        var latest = await _db.AiProcessingConsentEvents.AsNoTracking()
            .Where(x => x.UserId == id && x.FeatureCode == "FamilyGuidance")
            .OrderByDescending(x => x.EventId).Select(x => new { x.Decision, x.ScopeVersion }).FirstOrDefaultAsync(ct);
        return Json(new { granted = latest?.Decision == 1 && latest.ScopeVersion == AiConsentDrafts.FamilyVersion,
            version = AiConsentDrafts.FamilyVersion, userId = id,
            textAr = AiConsentDrafts.Text(AiFeature.FamilyGuidance, "ar"),
            textEn = AiConsentDrafts.Text(AiFeature.FamilyGuidance, "en") });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> FamilyAiConsent(bool agree, string? version, CancellationToken ct)
    {
        if (!await VerifyFamilyAiAsync(ct)) return NotFound();
        if (!agree || version != AiConsentDrafts.FamilyVersion) return BadRequest();
        return await FamilyCoordinator.GrantAsync(User, AiFeature.FamilyGuidance, true, ct) ? Ok() : Forbid();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> WithdrawFamilyAiConsent(CancellationToken ct)
    {
        if (!await VerifyFamilyAiAsync(ct)) return NotFound();
        return await FamilyCoordinator.WithdrawAsync(User, AiFeature.FamilyGuidance, ct) ? Ok() : Forbid();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateFamilyAi(Guid clientRequestId, string? message, string? language, CancellationToken ct)
    {
        if (!await VerifyFamilyAiAsync(ct)) return NotFound();
        if (language is not ("ar" or "en")) return BadRequest();
        var client = HttpContext.RequestServices.GetRequiredService<OllamaFoundationClient>();
        var result = await FamilyCoordinator.RunAsync(User,
            new(clientRequestId, AiFeature.FamilyGuidance, language, message), client.GenerateFamilyAsync, ct);
        return Json(new { code = result.Code, text = result.Code is "Complete" or "SafetyBlocked" ? result.Text : null });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelFamilyAi(Guid clientRequestId, CancellationToken ct)
    {
        if (!await VerifyFamilyAiAsync(ct)) return NotFound();
        return await FamilyCoordinator.CancelFamilyAsync(User, clientRequestId, ct) ? Ok() : Conflict();
    }

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var action = context.ActionDescriptor.RouteValues["action"];
        var isOnboardingAction = string.Equals(action, nameof(Onboarding), StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(action, nameof(CompleteOnboarding), StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(action, nameof(SaveOnboardingProgress), StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(action, nameof(UpdatePreferredLanguage), StringComparison.OrdinalIgnoreCase);
        var isSupportAction = string.Equals(action, nameof(HelpSafety), StringComparison.OrdinalIgnoreCase);
        if (!isOnboardingAction && !isSupportAction)
        {
            if (!TryGetAuthenticatedUserId(out var userId))
            {
                context.Result = Challenge();
                return;
            }

            if (!await IsOnboardingCompleteAsync(userId))
            {
                context.Result = new RedirectToActionResult(nameof(Onboarding), "Family", null);
                return;
            }
        }

        if (HttpMethods.IsGet(Request.Method) && !isOnboardingAction &&
            TryGetAuthenticatedUserId(out var headerUserId))
        {
            var notifications = await NotificationOperations.BuildListAsync(_db, headerUserId, "Family Member");
            ViewData["FamilyUnreadCount"] = notifications.UnreadCount;
        }

        await next();
    }

    private async Task<IActionResult> OnboardingViewAsync(FamilyOnboardingViewModel model, int userId)
    {
        ViewBag.AccountEmail = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        ViewBag.AccountName = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
        ViewBag.PreferredLanguage = await _db.UserProfiles.AsNoTracking()
            .Where(profile => profile.UserId == userId)
            .Select(profile => profile.PreferredLanguage)
            .SingleOrDefaultAsync() ?? "ar";
        ViewBag.OnboardingError = ModelState.Values.SelectMany(entry => entry.Errors)
            .Select(error => error.ErrorMessage).FirstOrDefault(message => !string.IsNullOrWhiteSpace(message));
        return View(nameof(Onboarding), model);
    }

    private async Task<bool> IsOnboardingCompleteAsync(int userId)
    {
        return await _db.UserProfiles.AsNoTracking()
            .AnyAsync(profile => profile.UserId == userId && profile.OnboardingCompletedAt != null);
    }

    private async Task SaveOnboardingSelectionsAsync(int userId, string? supportingRole,
        IEnumerable<string> selectedGoals, DateTime now)
    {
        var preference = await _db.FamilyOnboardingPreferences
            .SingleOrDefaultAsync(item => item.UserId == userId);
        if (preference is null)
        {
            preference = new FamilyOnboardingPreference { UserId = userId, CreatedAt = now };
            _db.FamilyOnboardingPreferences.Add(preference);
        }
        preference.SupportingRole = supportingRole;
        preference.UpdatedAt = now;

        var existingGoals = await _db.FamilyOnboardingGoals
            .Where(item => item.UserId == userId)
            .ToListAsync();
        _db.FamilyOnboardingGoals.RemoveRange(existingGoals);
        foreach (var goal in selectedGoals.Distinct(StringComparer.Ordinal))
        {
            _db.FamilyOnboardingGoals.Add(new FamilyOnboardingGoal
            {
                UserId = userId,
                GoalCode = goal,
                SelectedAt = now
            });
        }
    }

    private Task<User?> FindCurrentFamilyUserAsync(int userId)
    {
        return _db.Users
            .Include(user => user.UserProfile)
            .SingleOrDefaultAsync(user => user.UserId == userId &&
                                          user.AccountStatus == "Active" &&
                                          user.Role.RoleName == "Family Member");
    }

    private async Task RefreshDisplayNameClaimAsync(string displayName)
    {
        var ticket = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (ticket.Principal is null || ticket.Properties is null) return;

        var claims = ticket.Principal.Claims
            .Where(claim => claim.Type is not (ClaimTypes.Name or "DisplayName"))
            .Append(new Claim(ClaimTypes.Name, displayName))
            .Append(new Claim("DisplayName", displayName));
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme,
            ClaimTypes.Name, ClaimTypes.Role);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity), ticket.Properties);
    }

    private bool TryGetAuthenticatedUserId(out int userId)
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
    }

    private static bool ContainsOnly(IEnumerable<string>? values, HashSet<string> allowed)
    {
        var selected = values?.ToList() ?? [];
        return selected.Count <= allowed.Count && selected.Distinct(StringComparer.Ordinal).Count() == selected.Count &&
               selected.All(value => allowed.Contains(value));
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestSubscription(int planId)
    {
        if(!TryGetAuthenticatedUserId(out var id)) return Challenge();
        var payment = await PaymentPreparationOperations.PrepareAsync(_db,id,"Family",planId);
        return payment is null ? BadRequest() : RedirectToAction("Details","Payments",new { id=payment.PaymentId });
    }
}

