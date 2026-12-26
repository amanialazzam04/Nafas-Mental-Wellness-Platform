using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;
using Nafas.Models;
using Nafas.Services.AiDevelopment;

namespace Nafas.Controllers;

[Authorize(Roles = "Personal User")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public partial class PersonalController : Controller
{
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CareAgreement(AgreementInput input)
    {
        if (!TryGetAuthenticatedUserId(out var id)) return Challenge();
        TempData["CareNotice"] = ModelState.IsValid && await TherapistCompletionOperations.AgreeAsync(_db, id, "Personal User", input)
            ? "Agreement recorded." : "Agreement unavailable.";
        return RedirectToAction(nameof(Session));
    }
    private static readonly HashSet<string> GoalOptions = new(StringComparer.Ordinal)
    {
        "emotional-wellbeing", "understand-feelings", "daily-habits", "manage-stress", "professional-support"
    };
    private static readonly HashSet<string> InterestOptions = new(StringComparer.Ordinal)
    {
        "mindfulness", "relationships", "sleep", "emotions"
    };
    private static readonly HashSet<string> ActivityOptions = new(StringComparer.Ordinal)
    {
        "breathing", "journaling", "movement"
    };
    private static readonly HashSet<string> SupportStyles = new(StringComparer.Ordinal)
    {
        "listen", "learn", "steps"
    };

    private readonly NafasDbContext _db;

    public PersonalController(NafasDbContext db)
    {
        _db = db;
    }

    public IActionResult Index() => RedirectToAction(nameof(Dashboard));

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Dashboard()
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        var user = await _db.Users.AsNoTracking().Include(item => item.Role)
            .SingleOrDefaultAsync(item => item.UserId == userId && item.AccountStatus == "Active" &&
                                          item.Role.RoleName == "Personal User");
        if (user is null) return Forbid();
        Response.Headers.CacheControl = "private, no-store, no-cache, max-age=0";

        ViewBag.ConfirmedSessions = await _db.TherapistSessions.AsNoTracking()
            .Where(s => s.ConsultationRequest.PersonalUserId == userId && s.SessionStatus == "Scheduled" && s.SessionStartAt > DateTimeOffset.UtcNow)
            .OrderBy(s => s.SessionStartAt).Select(s => new PersonalSessionSnapshot(s.ConsultationRequest.TherapistUser.DisplayName, s.SessionStartAt)).Take(5).ToListAsync();
        ViewBag.PendingRequests = await _db.ConsultationRequests.AsNoTracking()
            .CountAsync(r => r.PersonalUserId == userId && r.RequestStatus == "Pending");
        ViewBag.AssignedTherapist = await _db.TherapistAssignments.AsNoTracking()
            .Where(a => a.PersonalUserId == userId && a.Status == "Active")
            .Join(_db.Users, a => a.TherapistUserId, u => u.UserId, (a,u) => u.DisplayName).FirstOrDefaultAsync();
        ViewBag.Subscription = await _db.Subscriptions.AsNoTracking().Where(s => s.UserId == userId && s.SubscriptionType == "Personal")
            .OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.SubscriptionId).Select(s => s.SubscriptionStatus).FirstOrDefaultAsync();
        ViewBag.ConnectionCount = await _db.FamilyConnections.AsNoTracking()
            .CountAsync(c => c.PersonalUserId == userId && c.IsActive && c.ConnectionStatus == "Accepted");
        ViewBag.JournalCount = await _db.JournalEntries.AsNoTracking().CountAsync(e => e.UserId == userId);
        var messages = await FamilySupportMessageOperations.GetReceivedAsync(_db, userId);
        return View(new PersonalDashboardViewModel
        {
            Notifications = await NotificationOperations.BuildListAsync(_db, userId, "Personal User"),
            SupportMessages = messages.Where(item => !item.IsDismissed).ToList(),
            SupportMessageHistory = messages
        });
    }

    [HttpGet]
    public async Task<IActionResult> AISupport()
    {
        if (!TryGetAuthenticatedUserId(out var id) || !await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        await PersonalFinanceOperations.ExpireTrialAsync(_db,id);
        ViewData["AiEligible"] = await PersonalFinanceOperations.AiEligibleAsync(_db,id);
        ViewData["PersonalAiDevelopment"] = HttpContext.RequestServices
            .GetRequiredService<PersonalAiDevelopmentGate>().Enabled;
        return View();
    }

    public IActionResult Journal()
    {
        ViewData["JournalAiDevelopment"] = HttpContext.RequestServices.GetRequiredService<JournalAiDevelopmentGate>().Enabled;
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Onboarding()
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();

        if (await IsOnboardingCompleteAsync(userId)) return RedirectToAction(nameof(Dashboard));

        ViewBag.AccountEmail = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        return View(await PersonalFinanceOperations.ReadAsync(_db,userId));
    }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveOnboardingDraft(PersonalOnboardingViewModel model)
    {
        if (!TryGetAuthenticatedUserId(out var id) || await IsOnboardingCompleteAsync(id)) return Forbid();
        if (!ModelState.IsValid) return BadRequest();
        return await PersonalFinanceOperations.SaveAsync(_db,id,model,false) ? Ok() : BadRequest();
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteOnboarding(PersonalOnboardingViewModel model)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (await IsOnboardingCompleteAsync(userId)) return RedirectToAction(nameof(Dashboard));

        if (!ContainsOnly(model.Goals, GoalOptions) || !ContainsOnly(model.Interests, InterestOptions) ||
            !ContainsOnly(model.Activities, ActivityOptions) ||
            (!string.IsNullOrWhiteSpace(model.SupportStyle) && !SupportStyles.Contains(model.SupportStyle)) ||
            (!string.IsNullOrWhiteSpace(model.PreferredLanguage) && model.PreferredLanguage is not ("ar" or "en")))
        {
            ModelState.AddModelError(string.Empty,
                "Some onboarding selections are invalid. Please review your choices. / بعض خيارات الإعداد غير صالحة. راجع اختياراتك.");
            return OnboardingView(model);
        }

        if (!await PersonalFinanceOperations.SaveAsync(_db,userId,model,true)) return OnboardingView(model);
        return RedirectToAction(nameof(Dashboard));
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Profile()
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        var user = await _db.Users.AsNoTracking().Include(item => item.Role)
            .SingleOrDefaultAsync(item => item.UserId == userId && item.AccountStatus == "Active" &&
                                          item.Role.RoleName == "Personal User");
        if (user is null) return Forbid();
        var profile = await _db.UserProfiles.AsNoTracking().SingleOrDefaultAsync(p => p.UserId == userId);
        ViewBag.DisplayName = user.DisplayName;
        ViewBag.AccountEmail = user.Email;
        ViewBag.HasPhoto = !string.IsNullOrEmpty(profile?.ProfilePhotoFileReference);
        ViewBag.Phone = profile?.Phone;
        ViewBag.Pronouns = profile?.Pronouns;
        ViewBag.BirthDate = profile?.BirthDate?.ToString("yyyy-MM-dd");
        ViewBag.Language = profile?.PreferredLanguage;
        var model = await FamilyConnectionOperations.BuildViewModelAsync(
            _db, userId, TempData["ConnectionFeedback"] as string);
        await FamilyPermissionOperations.AttachPersonalPermissionsAsync(_db, userId, model);
        ViewBag.ReceiveEducationalTips = await NotificationOperations.IsEducationalTipsEnabledAsync(_db, userId);
        Response.Headers.CacheControl = "private, no-store, no-cache, max-age=0";
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSupportMessage(PersonalSupportMessageActionInputModel model)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        var result = ModelState.IsValid
            ? await FamilySupportMessageOperations.UpdateReceivedAsync(_db, userId, model.MessageId, model.Action)
            : PersonalSupportMessageActionResult.InvalidAction;
        TempData["SupportMessageFeedback"] = result switch
        {
            PersonalSupportMessageActionResult.Changed => "Your support message was updated.",
            PersonalSupportMessageActionResult.Unchanged => "That support message is already updated.",
            _ => "This support message could not be updated."
        };
        return RedirectToAction(nameof(Dashboard));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkNotificationRead(long notificationId)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (!await IsActivePersonalUserAsync(userId)) return Forbid();
        await NotificationOperations.MarkReadAsync(_db, userId, notificationId);
        return RedirectToAction(nameof(Dashboard));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllNotificationsRead()
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (!await IsActivePersonalUserAsync(userId)) return Forbid();
        await NotificationOperations.MarkAllReadAsync(_db, userId);
        return RedirectToAction(nameof(Dashboard));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateNotificationPreferences(NotificationPreferenceInputModel model)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (!ModelState.IsValid || !await NotificationOperations.SetEducationalTipsAsync(
                _db, userId, "Personal User", model.EducationalTipsEnabled)) return Forbid();
        TempData["ProfileFeedback"] = "Notification preferences updated.";
        return RedirectToAction(nameof(Profile));
    }

    private async Task<bool> IsActivePersonalUserAsync(int userId)
    {
        return await _db.Users.AsNoTracking().Include(item => item.Role)
            .AnyAsync(item => item.UserId == userId && item.AccountStatus == "Active" &&
                              item.Role.RoleName == "Personal User");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestConnection(FamilyConnectionRequestInputModel model)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (ModelState.IsValid)
            await FamilyConnectionOperations.CreateRequestAsync(_db, userId, model.Email);

        // Keep identical feedback for unknown, ineligible, duplicate, cooling-down, and rate-limited recipients.
        TempData["ConnectionFeedback"] = "Request processed. If the email belongs to an eligible account, it will appear in your requests.";
        return RedirectToAction(nameof(Profile));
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
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateFamilyPermission(FamilyPermissionUpdateInputModel model)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        var actor = await _db.Users.AsNoTracking().Include(item => item.Role)
            .SingleOrDefaultAsync(item => item.UserId == userId && item.AccountStatus == "Active" &&
                                          item.Role.RoleName == "Personal User");
        if (actor is null) return Forbid();

        var result = ModelState.IsValid
            ? await FamilyPermissionOperations.ChangePermissionAsync(
                _db, userId, model.ConnectionId, model.PermissionCode, model.Enable)
            : FamilyPermissionChangeResult.NotAllowed;
        if (result == FamilyPermissionChangeResult.Changed && !model.Enable)
            await HttpContext.RequestServices.GetRequiredService<MediaRoomOperations>().Recover(false);
        TempData["ConnectionFeedback"] = result switch
        {
            FamilyPermissionChangeResult.Changed => "Family permission updated.",
            FamilyPermissionChangeResult.Unchanged => "Family permission already has that setting.",
            _ => "The permission could not be updated. Refresh and try again."
        };
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Session()
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (!await IsActivePersonalUserAsync(userId)) return Forbid();
        Response.Headers.CacheControl = "private, no-store, no-cache, max-age=0";
        var model = await ConsultationOperations.UserPageAsync(_db, userId, "Personal User", TempData["ConsultationFeedback"] as string);
        await HttpContext.RequestServices.GetRequiredService<MediaRoomOperations>().MarkAvailable(userId,model.Sessions);
        ViewBag.MessageController="Personal";
        ViewBag.MessageAssignments=await _db.TherapistAssignments.AsNoTracking().Where(a=>a.PersonalUserId==userId).OrderByDescending(a=>a.AssignedAt).Select(a=>new MessagingAssignment(a.AssignmentId,a.Status)).ToListAsync();
        model.GroupDirectory = await ClinicalSafetyGroupOperations.DirectoryAsync(_db, userId);
        model.Agreements = await TherapistCompletionOperations.AgreementsAsync(_db, userId, "Personal User");
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestGroupSession(int groupId, string? nickname)
    {
        if (!TryGetAuthenticatedUserId(out var id)) return Challenge();
        TempData["GroupNotice"] = await ClinicalSafetyGroupOperations.RequestGroupAsync(_db, id, groupId, nickname)
            ? "Request submitted." : "Participation is unavailable until subscription eligibility is verified.";
        return RedirectToAction(nameof(Session));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelGroupSession(int groupId, int participationId, string? reason)
    {
        if (!TryGetAuthenticatedUserId(out var id)) return Challenge();
        TempData["GroupNotice"] = await ClosureOperations.CancelGroupParticipation(_db, id, groupId, participationId, reason ?? "")
            ? "Request cancelled." : "Cancellation unavailable.";
        return RedirectToAction(nameof(Session));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestConsultation(ConsultationInput input)
    {
        if (!TryGetAuthenticatedUserId(out var id)) return Challenge();
        TempData["ConsultationFeedback"] = ModelState.IsValid
            ? await ConsultationOperations.SubmitAsync(_db, id, "Personal User", input) ?? "Consultation request submitted."
            : "Review the consultation details.";
        return RedirectToAction(nameof(Session), new { tab = "sessions-tab" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RespondToConsultationConsent(ConsultationConsentInputModel input)
    {
        if (!TryGetAuthenticatedUserId(out var userId)) return Challenge();
        if (!await IsActivePersonalUserAsync(userId)) return Forbid();
        var changed = ModelState.IsValid && await ConsultationOperations.ConsentAsync(_db, userId, input.RequestId, input.Decision);
        if (changed && input.Decision == "Revoked")
            await HttpContext.RequestServices.GetRequiredService<MediaRoomOperations>().Recover(false);
        TempData["ConsultationFeedback"] = changed
            ? "Your consultation consent decision was recorded."
            : "This request is unavailable for consent or cannot progress until provider pricing is approved.";
        return RedirectToAction(nameof(Session), new { tab = "sessions-tab" });
    }

    public IActionResult Wellness() => View();

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var action = context.ActionDescriptor.RouteValues["action"];
        if (!string.Equals(action, nameof(Onboarding), StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(action, nameof(CompleteOnboarding), StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(action, nameof(SaveOnboardingDraft), StringComparison.OrdinalIgnoreCase))
        {
            if (!TryGetAuthenticatedUserId(out var userId))
            {
                context.Result = Challenge();
                return;
            }

            if (!await IsOnboardingCompleteAsync(userId))
            {
                context.Result = new RedirectToActionResult(nameof(Onboarding), "Personal", null);
                return;
            }
        }

        if (TryGetAuthenticatedUserId(out var currentId))
        {
            ViewData["PersonalLanguage"] = await _db.UserProfiles.AsNoTracking()
                .Where(p => p.UserId == currentId).Select(p => p.PreferredLanguage).SingleOrDefaultAsync();
        }
        await next();
    }

    private IActionResult OnboardingView(PersonalOnboardingViewModel model)
    {
        ViewBag.AccountEmail = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        ViewBag.OnboardingError = ModelState.Values.SelectMany(entry => entry.Errors)
            .Select(error => error.ErrorMessage).FirstOrDefault(message => !string.IsNullOrWhiteSpace(message));
        return View(nameof(Onboarding), model);
    }

    private async Task<bool> IsOnboardingCompleteAsync(int userId)
    {
        return await _db.UserProfiles.AsNoTracking()
            .AnyAsync(profile => profile.UserId == userId && profile.OnboardingCompletedAt != null);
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
}


