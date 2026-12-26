using System.Data;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;
using Nafas.Filters;
using Nafas.Models;

namespace Nafas.Controllers;

[Authorize(Roles = "Admin")]
[ServiceFilter(typeof(AdminPermissionFilter))]
public partial class AdminController : Controller
{
    private readonly NafasDbContext _db;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<AdminController> _logger;

    public AdminController(NafasDbContext db, IWebHostEnvironment environment, ILogger<AdminController> logger)
    {
        _db = db;
        _environment = environment;
        _logger = logger;
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> TherapistPricing()
    {
        if (!TryGetActorId(out var id)) return Challenge();
        if (!await TherapistPricingOperations.CanPriceAdminAsync(_db, id)) return Forbid();
        var groupIds = await _db.GroupSessions.AsNoTracking().Where(g => g.PublicationStatus == "Pending")
            .Select(g => g.GroupSessionId).ToListAsync();
        ViewBag.GroupPrices = await _db.GroupSessions.AsNoTracking().Where(g => groupIds.Contains(g.GroupSessionId))
            .OrderBy(g => g.StartsAt).ToListAsync();
        var ids = await _db.TherapistPriceProposals.AsNoTracking()
            .Where(p => p.ServiceType == "Individual" || p.ServiceType == "Family")
            .Select(p => p.TherapistUserId).Distinct().ToListAsync();
        List<AdminPriceItem> rows = [];
        foreach (var therapistId in ids)
        {
            var name = await _db.Users.AsNoTracking().Where(u => u.UserId == therapistId).Select(u => u.DisplayName).SingleAsync();
            var prices = await TherapistPricingOperations.PricesAsync(_db, therapistId);
            foreach (var price in prices.Where(p => p.ServiceType is "Individual" or "Family"))
                rows.Add(new AdminPriceItem { TherapistName = name, TherapistId = therapistId, Price = price,
                    Current = prices.FirstOrDefault(p => p.ServiceType == price.ServiceType && p.IsEffective) });
        }
        return View(rows);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewTherapistPrice(PriceReviewInput input)
    {
        if (!TryGetActorId(out var id)) return Challenge();
        if (!await TherapistPricingOperations.CanPriceAdminAsync(_db, id)) return Forbid();
        TempData["PriceNotice"] = !ModelState.IsValid ? "Invalid review." :
            await TherapistPricingOperations.ReviewAsync(_db, id, input) ?? "Price decision recorded.";
        return RedirectToAction(nameof(TherapistPricing));
    }

    public IActionResult Index() => RedirectToAction(nameof(Dashboard));
    public async Task<IActionResult> Dashboard()
    {
        if (!TryGetActorId(out var id)) return Challenge();
        ViewData["CanReviewPrices"] = await TherapistPricingOperations.CanPriceAdminAsync(_db, id);
        return View(await AdminOperations.MetricsAsync(_db, id, null, null));
    }


    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> FinanceRevenue(string? paymentStatus)
    {
        if (paymentStatus is not (null or "" or "Pending" or "Verified" or "Failed" or "Cancelled" or "Refunded")) return BadRequest();
        ViewBag.PaymentStatus = paymentStatus;
        ViewBag.DemoFinance = _environment.IsEnvironment("NafasDemo") &&
            HttpContext.RequestServices.GetRequiredService<IConfiguration>()["Payment:Mode"] == "Demo" &&
            DemoPaymentOperations.IsDemoDatabase(_db);
        ViewBag.CanPrice=await PersonalFinanceOperations.CanFinanceAsync(_db,CurrentFinanceAdmin(),"pricing.manage");
        ViewBag.CanFinance=await PersonalFinanceOperations.CanFinanceAsync(_db,CurrentFinanceAdmin(),"finance.manage");
        ViewBag.Plans=await _db.SubscriptionPlans.AsNoTracking().OrderByDescending(p=>p.CreatedAt).ToListAsync();
        ViewBag.Rates=Array.Empty<PlatformCommissionRate>(); ViewBag.Payments=Array.Empty<object>(); ViewBag.Refunds=Array.Empty<object>(); ViewBag.Settlements=Array.Empty<TherapistSettlement>();
        ViewBag.Subscriptions=Array.Empty<object>(); ViewBag.Earnings=Array.Empty<object>();
        ViewBag.Outstanding=new Dictionary<int,decimal>();
        ViewBag.LateCandidates=Array.Empty<object>();
          if ((bool)ViewBag.CanFinance) {
          ViewBag.Subscriptions=await _db.Subscriptions.AsNoTracking().OrderByDescending(s=>s.CreatedAt).Take(100)
              .Select(s=>new {s.SubscriptionId,s.UserId,s.SubscriptionType,s.SubscriptionStatus,s.ValidFrom,s.ValidTo,s.ActivationSource}).ToListAsync();
          ViewBag.Earnings=await _db.TherapistSettlements.AsNoTracking().GroupBy(s=>s.TherapistUserId)
              .Select(g=>new {TherapistUserId=g.Key, Gross=g.Sum(s=>s.GrossAmount), Refunds=g.Sum(s=>s.RefundAmount),
                  Commission=g.Sum(s=>s.CommissionAmount), Net=g.Sum(s=>s.NetAmount)}).ToListAsync();
          if ((bool)ViewBag.DemoFinance)
              ViewBag.DemoTherapists = await _db.Users.AsNoTracking().Where(u => u.AccountStatus == "Active" &&
                  u.Role.RoleName == "Therapist").Select(u => new { u.UserId, u.DisplayName }).ToListAsync();
          if ((bool)ViewBag.DemoFinance)
          {
              var balances=await (from a in _db.TherapistSettlementAdjustments
                  join i in _db.TherapistSettlementItems on a.OriginalSettlementItemId equals i.SettlementItemId
                  join s in _db.TherapistSettlements on i.SettlementId equals s.SettlementId
                  where a.SettlementId==null group a by s.TherapistUserId into g
                  select new {Id=g.Key, Amount=g.Sum(x=>x.NetAdjustment)}).ToListAsync();
              ViewBag.Outstanding=balances.ToDictionary(x=>x.Id,x=>x.Amount);
              var lateIndividualIds = DemoFinanceOperations.LateIndividualPaymentIds(_db, DateTimeOffset.UtcNow);
              ViewBag.LateCandidates=await _db.Payments.AsNoTracking().Where(p=>p.Status=="Verified" &&
                  p.ProviderReference!=null && p.ProviderReference.StartsWith("DEMO-") &&
                  !_db.Refunds.Any(r=>r.PaymentId==p.PaymentId && (r.Status=="Pending" || r.Status=="Approved")) &&
                  (lateIndividualIds.Contains(p.PaymentId) || _db.TherapistSettlementItems.Any(i=>i.PaymentId==p.PaymentId &&
                    _db.TherapistSettlements.Any(s=>s.SettlementId==i.SettlementId && s.Status=="Paid")) ||
                   _db.GroupSessionParticipations.Any(gp=>gp.ParticipationId==p.GroupParticipationId &&
                    _db.GroupSessionLifecycleHistories.Any(h=>h.GroupSessionId==gp.GroupSessionId && h.Decision=="Cancelled" &&
                      _db.GroupSessions.Any(g=>g.GroupSessionId==gp.GroupSessionId && h.ChangedAt>=g.StartsAt)))))
                  .Select(p=>new {p.PaymentId,p.Amount,p.Currency}).ToListAsync();
          }
          ViewBag.Rates=await _db.PlatformCommissionRates.AsNoTracking().OrderByDescending(p=>p.EffectiveFrom).ToListAsync();
        ViewBag.Payments=await _db.Payments.AsNoTracking().Where(p => paymentStatus == null || paymentStatus == "" || p.Status == paymentStatus)
            .OrderByDescending(p=>p.CreatedAt).Take(100).Select(p=>new {p.PaymentId,p.Amount,p.Currency,p.Status,p.ProviderReference,p.CreatedAt,p.VerifiedAt,Service=p.SubscriptionId!=null?"Subscription":p.ConsultationRequestId!=null?"Consultation":"Group"}).ToListAsync();
        ViewBag.Refunds=await _db.Refunds.AsNoTracking().OrderByDescending(p=>p.CreatedAt).Take(100).Select(p=>new {p.RefundId,p.Amount,p.Status}).ToListAsync();
        ViewBag.Settlements=await _db.TherapistSettlements.AsNoTracking().OrderByDescending(p=>p.PeriodStart).Take(100).ToListAsync();
        }
        return View();
    }
    private int CurrentFinanceAdmin() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:0;
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSubscriptionPlan(PlanInput m)
    {
        var ok=ModelState.IsValid && await PersonalFinanceOperations.SavePlanAsync(_db,CurrentFinanceAdmin(),m.Code,m.Type,m.Period,m.Price,DateTime.SpecifyKind(m.From,DateTimeKind.Utc),m.To.HasValue?DateTime.SpecifyKind(m.To.Value,DateTimeKind.Utc):null);
        TempData["FinanceNotice"]=ok?"Draft saved.":"Plan could not be saved.";return RedirectToAction(nameof(FinanceRevenue));
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewSubscriptionPlan(int planId,string decision)
    {
        var ok=await PersonalFinanceOperations.ReviewPlanAsync(_db,CurrentFinanceAdmin(),planId,decision);
        TempData["FinanceNotice"]=ok?"Plan updated.":"Plan update unavailable.";return RedirectToAction(nameof(FinanceRevenue));
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCommission(CommissionInput m)
    {
        var ok=ModelState.IsValid && await PersonalFinanceOperations.AddCommissionAsync(_db,CurrentFinanceAdmin(),m.Percentage,DateTime.SpecifyKind(m.From,DateTimeKind.Utc),m.To.HasValue?DateTime.SpecifyKind(m.To.Value,DateTimeKind.Utc):null,m.Reason);
        TempData["FinanceNotice"]=ok?"Commission saved.":"Commission could not be saved.";return RedirectToAction(nameof(FinanceRevenue));
    }
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> SafetyAlerts()
    {
        if (!TryGetActorId(out var id)) return Challenge();
        var page = await ClinicalSafetyGroupOperations.SafetyAsync(_db, id);
        if (page is null) return Forbid();
        var gate = HttpContext.RequestServices.GetRequiredService<Nafas.Services.SafetyWorkflow.SafetyWorkflowGate>();
        if (gate.Enabled && page.CanReview && await ClinicalSafetyGroupOperations.PermissionAsync(_db, id, "safety.family.escalate"))
        {
            var choices = new Dictionary<int, List<Nafas.Services.SafetyWorkflow.SafetyWorkflowOperations.FamilyCandidate>>();
            foreach (var alert in page.Alerts.Where(a => a.Status == "InReview"))
                choices[alert.SafetyAlertId] = await Nafas.Services.SafetyWorkflow.SafetyWorkflowOperations.EligibleFamilyRecipientsAsync(_db, alert.PersonalUserId, HttpContext.RequestAborted);
            ViewBag.SafetyFamilies = choices;

        }
        if (gate.Enabled && page.CanReview && page.CanAssign)
        {
            var careIds = new Dictionary<int,List<int>>();
            foreach (var alert in page.Alerts.Where(a => a.Status == "InReview"))
                careIds[alert.SafetyAlertId] = await _db.TherapistAssignments.AsNoTracking()
                    .Where(x => x.PersonalUserId == alert.PersonalUserId && x.Status == "Active" && x.EndedAt == null)
                    .Select(x => x.TherapistUserId).ToListAsync(HttpContext.RequestAborted);
            ViewBag.SafetyCareIds = careIds;
        }
        return View(page);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewSafetyAlert(int alertId, string decision, string? reason)
    {
        if (!TryGetActorId(out var id)) return Challenge();
        TempData["ClinicalNotice"] = await ClinicalSafetyGroupOperations.ReviewSafetyAsync(_db, id, alertId, decision, reason)
            ? "Review recorded." : "Review unavailable.";
        return RedirectToAction(nameof(SafetyAlerts));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignSafetyFollowUp(int alertId, int therapistId, DateTime dueAtUtc, string? reason)
    {
        if (!TryGetActorId(out var id)) return Challenge();
        var due = DateTime.SpecifyKind(dueAtUtc, DateTimeKind.Utc);
        TempData["ClinicalNotice"] = await ClinicalSafetyGroupOperations.AssignFollowUpAsync(_db, id, alertId, therapistId, due, reason)
            ? "Follow-up assigned." : "Assignment unavailable.";
        return RedirectToAction(nameof(SafetyAlerts));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewGroupSession(int groupId, string decision, string? reason)
    {
        if (!TryGetActorId(out var id)) return Challenge();
        if (decision == "PriceApproved") return Forbid();
        TempData["ClinicalNotice"] = await ClinicalSafetyGroupOperations.ReviewGroupAsync(_db, id, groupId, decision, reason)
            ? "Review recorded." : "Review unavailable.";
        return RedirectToAction(nameof(SessionsConsultations));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveGroupPrice(int groupId)
    {
        if (!TryGetActorId(out var id)) return Challenge();
        TempData["ClinicalNotice"] = await ClinicalSafetyGroupOperations.ReviewGroupAsync(_db, id, groupId, "PriceApproved", null)
            ? "Price approved." : "Price approval unavailable.";
        return RedirectToAction(nameof(TherapistPricing));
    }
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> SessionsConsultations()
    {
        if (!TryGetActorId(out var id)) return Challenge();
        var active = await _db.Users.AsNoTracking().AnyAsync(u => u.UserId == id && u.AccountStatus == "Active" &&
            u.Role.RoleName == "Admin" && u.AdminPermissionAssignmentAdminUsers.Any(p => p.RevokedAt == null &&
                p.Permission.PermissionCode == "sessions.consultations.manage"));
        if (!active) return Forbid();
        var page = await ConsultationOperations.CarePageAsync(_db, id, "Admin");
        if (await ClinicalSafetyGroupOperations.PermissionAsync(_db, id, "sessions.consultations.manage"))
        {
            var groups = await _db.GroupSessions.AsNoTracking().OrderByDescending(g => g.CreatedAt).ToListAsync();
            var ids = groups.Select(g => g.GroupSessionId).ToList();
            ViewBag.GroupReviews = new GroupPage { Sessions = groups,
                Reviews = await _db.GroupSessionReviews.AsNoTracking().Where(r => ids.Contains(r.GroupSessionId)).OrderBy(r => r.ReviewId).ToListAsync() };
        }
        else ViewBag.GroupReviews = new GroupPage();
        _db.AuditLogs.Add(new AuditLog { ActorUserId = id, ActionCode = "consultation.operations.viewed",
            EntityType = "ConsultationOperations", OccurredAt = DateTime.UtcNow });
        await _db.SaveChangesAsync();
        return View(page);
    }
    [HttpGet]
    public async Task<IActionResult> TherapistManagement(string? search, string? status)
    {
        search = search?.Trim();
        if (search?.Length > 100) search = search[..100];

        var allowedStatuses = new HashSet<string>(StringComparer.Ordinal)
        {
            "Pending", "Approved", "Rejected", "NeedsChanges", "Unknown"
        };
        status = string.IsNullOrWhiteSpace(status) ||
                 (!string.Equals(status, "All", StringComparison.Ordinal) && !allowedStatuses.Contains(status))
            ? "All"
            : status;

        var applications = _db.TherapistApplications.AsNoTracking()
            .Select(application => new TherapistApplicationListItemViewModel
            {
                ApplicationId = application.ApplicationId,
                TherapistName = application.TherapistUser.DisplayName,
                TherapistEmail = application.TherapistUser.Email,
                AccountStatus = application.TherapistUser.AccountStatus,
                ProfessionalTitle = application.ProfessionalTitle,
                Specialization = application.Specialization,
                YearsExperience = application.YearsExperience,
                ApplicationNumber = application.ApplicationNumber,
                SubmittedAt = application.SubmittedAt,
                CurrentStatus = application.TherapistApplicationStatusHistories
                    .OrderByDescending(history => history.ChangedAt)
                    .ThenByDescending(history => history.ApplicationStatusHistoryId)
                    .Select(history => history.ApplicationStatus)
                    .FirstOrDefault() ?? "Unknown",
                StatusChangedAt = application.TherapistApplicationStatusHistories
                    .OrderByDescending(history => history.ChangedAt)
                    .ThenByDescending(history => history.ApplicationStatusHistoryId)
                    .Select(history => (DateTime?)history.ChangedAt)
                    .FirstOrDefault(),
                IsLatestApplication = !_db.TherapistApplications.Any(other =>
                    other.TherapistUserId == application.TherapistUserId &&
                    other.ApplicationNumber > application.ApplicationNumber)
            });

        if (!string.IsNullOrWhiteSpace(search))
        {
            applications = applications.Where(application =>
                application.TherapistName.Contains(search) || application.TherapistEmail.Contains(search));
        }

        if (!string.Equals(status, "All", StringComparison.Ordinal))
        {
            applications = applications.Where(application => application.CurrentStatus == status);
        }

        var model = new TherapistManagementViewModel
        {
            SearchTerm = search ?? string.Empty,
            StatusFilter = status!,
            Applications = await applications
                .OrderByDescending(application => application.SubmittedAt)
                .ThenByDescending(application => application.ApplicationId)
                .ToListAsync()
        };
        if (TryGetActorId(out var actorId))
            ViewData["CanReviewPrices"] = await TherapistPricingOperations.CanPriceAdminAsync(_db, actorId);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> TherapistApplicationDetails(int applicationId)
    {
        if (!TryGetActorId(out var actorId)) return Challenge();
        if (!await IsActiveAdminAsync(actorId)) return Forbid();

        var application = await _db.TherapistApplications.AsNoTracking()
            .Include(item => item.TherapistUser)
            .ThenInclude(user => user.Role)
            .SingleOrDefaultAsync(item => item.ApplicationId == applicationId);
        if (application is null || application.TherapistUser.Role.RoleName != "Therapist") return NotFound();

        var latestApplicationId = await _db.TherapistApplications.AsNoTracking()
            .Where(item => item.TherapistUserId == application.TherapistUserId)
            .OrderByDescending(item => item.ApplicationNumber)
            .ThenByDescending(item => item.SubmittedAt)
            .ThenByDescending(item => item.ApplicationId)
            .Select(item => (int?)item.ApplicationId)
            .FirstOrDefaultAsync();

        var currentStatus = await _db.TherapistApplicationStatusHistories.AsNoTracking()
            .Where(item => item.ApplicationId == applicationId)
            .OrderByDescending(item => item.ChangedAt)
            .ThenByDescending(item => item.ApplicationStatusHistoryId)
            .Select(item => new { item.ApplicationStatus, item.ChangedAt })
            .FirstOrDefaultAsync();

        var canReviewDocuments = await HasAdminPermissionAsync(actorId, "therapist.documents.review");
        var documents = canReviewDocuments
            ? await _db.TherapistCredentials.AsNoTracking()
                .Where(item => item.ApplicationId == applicationId)
                .OrderBy(item => item.CredentialId)
                .Select(item => new TherapistCredentialReviewItemViewModel
                {
                    CredentialId = item.CredentialId,
                    CredentialType = item.CredentialType,
                    CredentialName = item.CredentialName,
                    IssuingOrganization = item.IssuingOrganization,
                    CredentialReference = item.CredentialReference,
                    FileName = item.FileName,
                    ContentType = item.ContentType,
                    FileSizeBytes = item.FileSizeBytes,
                    UploadedAt = item.UploadedAt
                }).ToListAsync()
            : [];

        var history = await _db.TherapistApplicationStatusHistories.AsNoTracking()
            .Where(item => item.Application.TherapistUserId == application.TherapistUserId)
            .OrderByDescending(item => item.ChangedAt)
            .ThenByDescending(item => item.ApplicationStatusHistoryId)
            .Select(item => new TherapistApplicationHistoryItemViewModel
            {
                ApplicationId = item.ApplicationId,
                ApplicationNumber = item.Application.ApplicationNumber,
                Status = item.ApplicationStatus,
                ChangedAt = item.ChangedAt,
                ReviewNotes = item.ReviewNotes,
                ReviewerName = item.ChangedByAdminUser == null ? "System" : item.ChangedByAdminUser.DisplayName
            }).ToListAsync();

        return View(new TherapistApplicationDetailsViewModel
        {
            ApplicationId = application.ApplicationId,
            TherapistUserId = application.TherapistUserId,
            TherapistName = application.TherapistUser.DisplayName,
            TherapistEmail = application.TherapistUser.Email,
            AccountStatus = application.TherapistUser.AccountStatus,
            ProfessionalTitle = application.ProfessionalTitle,
            Specialization = application.Specialization,
            ExperienceSummary = application.ExperienceSummary,
            YearsExperience = application.YearsExperience,
            Biography = application.Biography,
            Languages = application.Languages,
            ConsultationFormats = application.ConsultationFormats,
            ClinicLocation = application.ClinicLocation,
            ApplicationNumber = application.ApplicationNumber,
            SubmittedAt = application.SubmittedAt,
            CurrentStatus = currentStatus?.ApplicationStatus ?? "Unknown",
            StatusChangedAt = currentStatus?.ChangedAt,
            IsLatestApplication = latestApplicationId == applicationId,
            CanReviewDocuments = canReviewDocuments,
            Documents = documents,
            History = history
        });
    }

    [HttpGet]
    public async Task<IActionResult> TherapistApplicationDocument(int credentialId)
    {
        if (!TryGetActorId(out var actorId)) return Challenge();
        if (!await IsActiveAdminAsync(actorId) ||
            !await HasAdminPermissionAsync(actorId, "therapist.documents.review")) return Forbid();

        var credential = await _db.TherapistCredentials.AsNoTracking()
            .Include(item => item.Application)
            .ThenInclude(application => application.TherapistUser)
            .ThenInclude(user => user.Role)
            .SingleOrDefaultAsync(item => item.CredentialId == credentialId);
        if (credential?.FileReference is null || credential.Application.TherapistUser.Role.RoleName != "Therapist")
            return NotFound();

        var path = ResolvePrivateDocumentPath(credential.FileReference);
        if (path is null || !System.IO.File.Exists(path) ||
            credential.ContentType is not ("application/pdf" or "image/jpeg" or "image/png")) return NotFound();

        _db.AuditLogs.Add(NewAudit(actorId, "therapist.document.accessed", "TherapistCredential",
            credential.CredentialId.ToString(), null));
        await _db.SaveChangesAsync();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "no-store";
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        return File(stream, credential.ContentType, SafeDocumentDownloadName(credential.FileName), enableRangeProcessing: false);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewTherapistApplication(int applicationId, string? decision, string? reviewReason)
    {
        if (!TryGetActorId(out var actorId)) return Challenge();
        decision = decision?.Trim();
        reviewReason = string.IsNullOrWhiteSpace(reviewReason) ? null : reviewReason.Trim();

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            if (!await IsActiveAdminAsync(actorId) ||
                !await HasAdminPermissionAsync(actorId, "therapist.applications.review"))
            {
                await transaction.RollbackAsync();
                return Forbid();
            }

            if (decision == "Approved" && !await HasAdminPermissionAsync(actorId, "therapist.documents.review"))
            {
                await transaction.RollbackAsync();
                TempData["AdminError"] = "Document review permission is required before approving an application.";
                return RedirectToAction(nameof(TherapistApplicationDetails), new { applicationId });
            }

            var lockedApplicationId = await _db.Database.SqlQuery<int>(
                    $"SELECT ApplicationID AS Value FROM dbo.TherapistApplications WITH (UPDLOCK, HOLDLOCK) WHERE ApplicationID = {applicationId}")
                .FirstOrDefaultAsync();
            var application = lockedApplicationId == 0
                ? null
                : await _db.TherapistApplications
                    .Include(item => item.TherapistUser)
                    .ThenInclude(user => user.Role)
                    .SingleOrDefaultAsync(item => item.ApplicationId == lockedApplicationId);
            if (application is null || application.TherapistUser.Role.RoleName != "Therapist")
            {
                await transaction.RollbackAsync();
                return NotFound();
            }

            var latestApplicationId = await _db.TherapistApplications.AsNoTracking()
                .Where(item => item.TherapistUserId == application.TherapistUserId)
                .OrderByDescending(item => item.ApplicationNumber)
                .ThenByDescending(item => item.SubmittedAt)
                .ThenByDescending(item => item.ApplicationId)
                .Select(item => item.ApplicationId)
                .FirstAsync();
            var latestHistory = await _db.TherapistApplicationStatusHistories.AsNoTracking()
                .Where(item => item.ApplicationId == applicationId)
                .OrderByDescending(item => item.ChangedAt)
                .ThenByDescending(item => item.ApplicationStatusHistoryId)
                .Select(item => item.ApplicationStatus)
                .FirstOrDefaultAsync();

            if (!TherapistApplicationReviewRules.CanApplyDecision(
                    latestHistory, latestApplicationId == applicationId, decision, reviewReason))
            {
                await transaction.RollbackAsync();
                TempData["AdminError"] = !string.Equals(latestHistory, "Pending", StringComparison.Ordinal)
                    ? "Only the latest Pending application can receive a review decision."
                    : decision is "Rejected" or "NeedsChanges"
                        ? "Provide a review reason of no more than 1000 characters."
                        : "Choose a valid review decision and try again.";
                return RedirectToAction(nameof(TherapistApplicationDetails), new { applicationId });
            }

            var now = DateTime.UtcNow;
            _db.TherapistApplicationStatusHistories.Add(new TherapistApplicationStatusHistory
            {
                ApplicationId = applicationId,
                ApplicationStatus = decision!,
                ChangedAt = now,
                ChangedByAdminUserId = actorId,
                ReviewNotes = reviewReason
            });

            if (decision == "Approved" &&
                !await _db.TherapistProfiles.AnyAsync(profile => profile.TherapistUserId == application.TherapistUserId))
            {
                _db.TherapistProfiles.Add(new TherapistProfile
                {
                    TherapistUserId = application.TherapistUserId,
                    IsDirectoryListed = false,
                    AvailabilityStatus = "Unavailable",
                    CreatedAt = now
                });
            }

            var actionCode = decision switch
            {
                "Approved" => "therapist.application.approved",
                "Rejected" => "therapist.application.rejected",
                _ => "therapist.application.changes_requested"
            };
            _db.AuditLogs.Add(NewAudit(actorId, actionCode, "TherapistApplication", applicationId.ToString(), reviewReason));

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["AdminNotice"] = decision switch
            {
                "Approved" => "Therapist application approved.",
                "Rejected" => "Therapist application rejected.",
                _ => "Changes requested from the therapist."
            };
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync();
            _logger.LogError(exception, "Therapist application review persistence failed for ApplicationID {ApplicationId}.", applicationId);
            TempData["AdminError"] = "The review could not be saved. No decision was committed.";
        }

        return RedirectToAction(nameof(TherapistApplicationDetails), new { applicationId });
    }

    [HttpGet]
    public async Task<IActionResult> RolesPermissions()
    {
        var model = new AdminPermissionManagementViewModel
        {
            Admins = await _db.Users.AsNoTracking()
                .Where(user => user.Role.RoleName == "Admin")
                .OrderBy(user => user.DisplayName)
                .Select(user => new AdminAccountRow
                {
                    UserId = user.UserId,
                    DisplayName = user.DisplayName,
                    Email = user.Email,
                    AccountStatus = user.AccountStatus
                }).ToListAsync(),
            Permissions = await _db.AdminPermissions.AsNoTracking()
                .OrderBy(permission => permission.PermissionCode).ToListAsync(),
            Assignments = await _db.AdminPermissionAssignments.AsNoTracking()
                .OrderByDescending(assignment => assignment.GrantedAt)
                .Select(assignment => new AdminPermissionAssignmentRow
                {
                    PermissionAssignmentId = assignment.PermissionAssignmentId,
                    AdminName = assignment.AdminUser.DisplayName,
                    PermissionCode = assignment.Permission.PermissionCode,
                    GrantedByName = assignment.GrantedByAdminUser.DisplayName,
                    GrantedAt = assignment.GrantedAt,
                    RevokedByName = assignment.RevokedByAdminUser == null ? null : assignment.RevokedByAdminUser.DisplayName,
                    RevokedAt = assignment.RevokedAt,
                    Reason = assignment.Reason
                }).ToListAsync()
        };

return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GrantPermission(int adminUserId, int permissionId, string? reason)
    {
        if (!TryGetActorId(out var actorId)) return Challenge();
        reason = reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
            return PermissionResult("A reason of 1 to 500 characters is required.");

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var target = await _db.Users.Include(user => user.Role)
            .SingleOrDefaultAsync(user => user.UserId == adminUserId);
        var permission = await _db.AdminPermissions.SingleOrDefaultAsync(item => item.PermissionId == permissionId);
        if (target is null || target.Role.RoleName != "Admin" || target.AccountStatus != "Active" || permission is null)
            return await RollbackAndRedirect(transaction, "Choose an active Admin account and a valid permission.");
        if (permission.PermissionCode.StartsWith("safety.", StringComparison.Ordinal))
            return await RollbackAndRedirect(transaction, "Safety permissions require explicit local Admin provisioning.");
        if (adminUserId == actorId)
            return await RollbackAndRedirect(transaction, "You cannot grant permissions to your own account.");
        if (await _db.AdminPermissionAssignments.AnyAsync(item => item.AdminUserId == adminUserId &&
                item.PermissionId == permissionId && item.RevokedAt == null))
            return await RollbackAndRedirect(transaction, "This account already has that active permission.");

        var assignment = new AdminPermissionAssignment
        {
            AdminUserId = adminUserId,
            PermissionId = permissionId,
            GrantedByAdminUserId = actorId,
            GrantedAt = DateTime.UtcNow,
            Reason = reason
        };
        _db.AdminPermissionAssignments.Add(assignment);
        _db.AuditLogs.Add(NewAudit(actorId, "admin.permission.granted", "AdminPermissionAssignment",
            $"AdminUserID={adminUserId};PermissionID={permissionId}", reason));
        try
        {
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["AdminNotice"] = "Permission granted and recorded.";
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            TempData["AdminError"] = "The database rejected this permission change. No change was committed.";
        }

        return RedirectToAction(nameof(RolesPermissions));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RevokePermission(long permissionAssignmentId, string? reason)
    {
        if (!TryGetActorId(out var actorId)) return Challenge();
        reason = reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 1000)
            return PermissionResult("A reason of 1 to 1000 characters is required.");

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var assignment = await _db.AdminPermissionAssignments.Include(item => item.Permission)
            .Include(item => item.AdminUser).ThenInclude(user => user.Role)
            .SingleOrDefaultAsync(item => item.PermissionAssignmentId == permissionAssignmentId && item.RevokedAt == null);
        if (assignment is null)
            return await RollbackAndRedirect(transaction, "The active permission assignment was not found.");
        if (assignment.AdminUserId == actorId)
            return await RollbackAndRedirect(transaction, "You cannot revoke permissions from your own account.");

        if (assignment.Permission.PermissionCode == "admin.permissions.manage" &&
            !await HasAdminRolePermissionAsync("admin.permissions.manage") &&
            !await _db.AdminPermissionAssignments.AnyAsync(item => item.AdminUserId == assignment.AdminUserId &&
                item.Permission.PermissionCode == "admin.permissions.manage" && item.RevokedAt == null &&
                item.PermissionAssignmentId != assignment.PermissionAssignmentId))
        {
            var otherManagers = await CountActivePermissionManagersAsync(assignment.AdminUserId);
            if (otherManagers == 0)
                return await RollbackAndRedirect(transaction, "This would remove the last active permission administrator.");
        }

        assignment.RevokedAt = DateTime.UtcNow;
        assignment.RevokedByAdminUserId = actorId;
        _db.AuditLogs.Add(NewAudit(actorId, "admin.permission.revoked", "AdminPermissionAssignment",
            assignment.PermissionAssignmentId.ToString(), reason));
        try
        {
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["AdminNotice"] = "Permission revoked. It will be denied on the next protected request.";
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            TempData["AdminError"] = "The database rejected this permission change. No change was committed.";
        }

        return RedirectToAction(nameof(RolesPermissions));
    }

    [HttpGet]
    public async Task<IActionResult> UserManagement(string? search, string? role, string? status)
    {
        search = search?.Trim();
        if (search?.Length > 100 || (role != null && role is not ("" or "Personal User" or "Family Member" or "Therapist" or "Admin")) ||
            (status != null && status is not ("" or "Active" or "Suspended" or "Closed"))) return BadRequest();
        var query = _db.Users.AsNoTracking();
        if (!string.IsNullOrEmpty(search)) query = query.Where(u => u.DisplayName.Contains(search) || u.Email.Contains(search));
        if (!string.IsNullOrEmpty(role)) query = query.Where(u => u.Role.RoleName == role);
        if (!string.IsNullOrEmpty(status)) query = query.Where(u => u.AccountStatus == status);
        ViewBag.Search = search; ViewBag.Role = role; ViewBag.Status = status;
        var model = new AdminUserManagementViewModel
        {
            Users = await query.OrderBy(user => user.CreatedAt).ThenBy(user => user.UserId).Take(500)
                .Select(user => new AdminUserRow
                {
                    UserId = user.UserId,
                    DisplayName = user.DisplayName,
                    Email = user.Email,
                    RoleName = user.Role.RoleName,
                    AccountStatus = user.AccountStatus,
                    CreatedAt = user.CreatedAt
                }).ToListAsync()
        };
return View(model);
    }

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> AccountHistory(int userId)
    {
        if (userId <= 0) return BadRequest();
        var rows = await _db.AccountStatusHistories.AsNoTracking().Where(h => h.UserId == userId)
            .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.AccountStatusHistoryId)
            .Select(h => new { h.OldStatus, h.NewStatus, h.Reason, h.ChangedAt }).ToListAsync();
        return Json(rows);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeAccountStatus(int userId, string? newStatus, string? reason)
    {
        if (!TryGetActorId(out var actorId)) return Challenge();
        reason = reason?.Trim();
        newStatus = newStatus?.Trim();
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 1000 || newStatus is not ("Active" or "Suspended"))
            return StatusResult("Choose Active or Suspended and provide a reason of 1 to 1000 characters.");

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var target = await _db.Users.Include(user => user.Role).SingleOrDefaultAsync(user => user.UserId == userId);
        if (target is null || target.AccountStatus == "Closed" ||
            !((target.AccountStatus == "Active" && newStatus == "Suspended") ||
              (target.AccountStatus == "Suspended" && newStatus == "Active")))
            return await RollbackAndRedirect(transaction, "Only Active ↔ Suspended account transitions are allowed.", nameof(UserManagement));
        if (userId == actorId)
            return await RollbackAndRedirect(transaction, "You cannot change your own account status.", nameof(UserManagement));

        if (target.Role.RoleName == "Admin" && target.AccountStatus == "Active" && newStatus == "Suspended" &&
            await IsEffectivePermissionManagerAsync(userId) && await CountActivePermissionManagersAsync(userId) == 0)
            return await RollbackAndRedirect(transaction, "This would suspend the last active permission administrator.", nameof(UserManagement));

        _db.AccountStatusHistories.Add(new AccountStatusHistory
        {
            UserId = userId,
            OldStatus = target.AccountStatus,
            NewStatus = newStatus,
            Reason = reason,
            ChangedByAdminUserId = actorId,
            ChangedAt = DateTime.UtcNow
        });
        _db.AuditLogs.Add(NewAudit(actorId,
            newStatus == "Suspended" ? "account.suspended" : "account.restored",
            "User", userId.ToString(), reason));
        try
        {
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            await transaction.DisposeAsync();
            if (newStatus == "Suspended")
                await HttpContext.RequestServices.GetRequiredService<MediaRoomOperations>().Recover(false);
            TempData["AdminNotice"] = $"Account status changed to {newStatus}.";
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            TempData["AdminError"] = "The database rejected this account status change. No change was committed.";
        }

        return RedirectToAction(nameof(UserManagement));
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> SecurityAuditLogs(string? search, string? actionCode, DateOnly? from, DateOnly? to, int page = 1)
    {
        search = search?.Trim(); actionCode = actionCode?.Trim();
        if (search?.Length > 100 || actionCode?.Length > 100 || page < 1 || page > 10000 ||
            from.HasValue != to.HasValue || (from.HasValue && (to < from || to == DateOnly.MaxValue))) return BadRequest();
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");
        DateTime? start = from.HasValue ? TimeZoneInfo.ConvertTimeToUtc(from.Value.ToDateTime(TimeOnly.MinValue), zone) : null;
        DateTime? end = to.HasValue ? TimeZoneInfo.ConvertTimeToUtc(to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue), zone) : null;
        var query = _db.AuditLogs.AsNoTracking().Where(e => (!start.HasValue || e.OccurredAt >= start) &&
            (!end.HasValue || e.OccurredAt < end));
        if (!string.IsNullOrEmpty(actionCode)) query = query.Where(e => e.ActionCode == actionCode);
          if (!string.IsNullOrEmpty(search)) query = query.Where(e => e.ActionCode.Contains(search) ||
              e.EntityType.Contains(search) || (e.EntityId != null && e.EntityId.Contains(search)) ||
              (e.ActorUser != null && e.ActorUser.DisplayName.Contains(search)));
        var rows = await query.OrderByDescending(entry => entry.OccurredAt).ThenByDescending(e => e.AuditLogId)
            .Skip((page - 1) * 50).Take(51).Select(entry => new AdminAuditLogRow
            {
                OccurredAt = entry.OccurredAt,
                ActorName = entry.ActorUser == null ? "System" : entry.ActorUser.DisplayName,
                ActionCode = entry.ActionCode,
                EntityType = entry.EntityType,
                EntityId = entry.EntityId,
                  Reason = entry.EntityType == "User" || entry.EntityType == "AdminPermissionAssignment" ||
                      entry.EntityType == "PlatformCommissionRates" ? entry.Reason : null
            }).ToListAsync();
        return View(new AdminAuditPage { Rows = rows.Take(50).ToList(), HasNext = rows.Count > 50,
            Page = page, Search = search, Action = actionCode, From = from, To = to });
    }

    private async Task<bool> IsActiveAdminAsync(int userId) =>
        await _db.Users.AsNoTracking().AnyAsync(user =>
            user.UserId == userId && user.AccountStatus == "Active" && user.Role.RoleName == "Admin");

    private async Task<bool> HasAdminPermissionAsync(int userId, string permissionCode) =>
        await AdminOperations.CanAsync(_db, userId, permissionCode);

    private string? ResolvePrivateDocumentPath(string fileReference)
    {
        if (!Regex.IsMatch(fileReference, @"\A[a-f0-9]{32}\.(?:pdf|jpg|png)\z", RegexOptions.CultureInvariant))
            return null;

        var root = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "App_Data", "private-uploads"));
        var webRoot = Path.GetFullPath(_environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot"));
        var webRootPrefix = webRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (root.StartsWith(webRootPrefix, StringComparison.OrdinalIgnoreCase)) return null;

        var path = Path.GetFullPath(Path.Combine(root, fileReference));
        var rootPrefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return path.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase) ? path : null;
    }

    private static string SafeDocumentDownloadName(string? fileName)
    {
        var leaf = (fileName ?? string.Empty).Replace('\\', '/').Split('/').LastOrDefault() ?? string.Empty;
        var safe = new string(leaf.Where(character => !char.IsControl(character)).Take(255).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(safe) ? "Professional document" : safe;
    }

    private IActionResult PermissionResult(string message)
    {
        TempData["AdminError"] = message;
        return RedirectToAction(nameof(RolesPermissions));
    }

    private IActionResult StatusResult(string message)
    {
        TempData["AdminError"] = message;
        return RedirectToAction(nameof(UserManagement));
    }

    private async Task<IActionResult> RollbackAndRedirect(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction,
        string message, string action = nameof(RolesPermissions))
    {
        await transaction.RollbackAsync();
        TempData["AdminError"] = message;
        return RedirectToAction(action);
    }

    // Individual assignments are the only source of administrative permissions.
    private Task<bool> HasAdminRolePermissionAsync(string code) => Task.FromResult(false);

    private async Task<bool> IsEffectivePermissionManagerAsync(int userId) =>
        await _db.AdminPermissionAssignments.AsNoTracking().AnyAsync(item => item.AdminUserId == userId &&
            item.Permission.PermissionCode == "admin.permissions.manage" && item.RevokedAt == null);

    private async Task<int> CountActivePermissionManagersAsync(int? exceptUserId = null) =>
        await _db.Users.AsNoTracking().Where(user => user.AccountStatus == "Active" &&
                user.Role.RoleName == "Admin" && (exceptUserId == null || user.UserId != exceptUserId.Value))
            .CountAsync(user => user.AdminPermissionAssignmentAdminUsers.Any(assignment => assignment.RevokedAt == null &&
                    assignment.Permission.PermissionCode == "admin.permissions.manage"));

    private bool TryGetActorId(out int actorId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out actorId);

    private static AuditLog NewAudit(int actorId, string action, string entityType, string? entityId, string? reason) => new()
    {
        ActorUserId = actorId,
        ActionCode = action,
        EntityType = entityType,
        EntityId = entityId,
        Reason = reason,
        OccurredAt = DateTime.UtcNow
    };
}

