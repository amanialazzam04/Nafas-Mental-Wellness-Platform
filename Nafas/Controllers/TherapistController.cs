using System.Data;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;
using Nafas.Models;

namespace Nafas.Controllers;

[Authorize(Roles = "Therapist")]
public class TherapistController : Controller
{
    private const long MaximumPhotoBytes = 5 * 1024 * 1024;
    private const long MaximumDocumentBytes = 10 * 1024 * 1024;
    private const long MaximumRequestBytes = 64 * 1024 * 1024;
    private const int MaximumOptionalFilesPerCategory = 5;
    private static readonly HashSet<string> ConsultationFormats = new(StringComparer.Ordinal)
    {
        "Online",
        "In person",
        "Online and in person"
    };

    private readonly NafasDbContext _db;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<TherapistController> _logger;

    public TherapistController(NafasDbContext db, IWebHostEnvironment environment, ILogger<TherapistController> logger)
    {
        _db = db;
        _environment = environment;
        _logger = logger;
    }

    public IActionResult Index() => RedirectToAction(nameof(Dashboard));
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> HelpSupport()
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        if (await TherapistPricingOperations.ApprovedApplicationAsync(_db, id) is null) return Forbid();
        return View();
    }
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Dashboard()
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        var workspace = await TherapistCompletionOperations.WorkspaceAsync(_db, id);
        if (workspace is null) return Forbid();
        workspace.MediaSessions=(await ConsultationOperations.CarePageAsync(_db,id,"Therapist")).Sessions;
        await HttpContext.RequestServices.GetRequiredService<MediaRoomOperations>().MarkAvailable(id,workspace.MediaSessions);
        ViewBag.Notifications = await NotificationOperations.BuildListAsync(_db, id, "Therapist");
        return View(workspace);
    }
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> AlertsFollowUp()
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        var items = await ClinicalSafetyGroupOperations.FollowUpsAsync(_db, id);
        return items is null ? Forbid() : View(items);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteFollowUp(int followUpId, string? notes, int? returnClientId = null)
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        TempData["ClinicalNotice"] = await ClinicalSafetyGroupOperations.CompleteFollowUpAsync(_db, id, followUpId, notes)
            ? "Follow-up completed." : "The follow-up could not be updated.";
        return returnClientId is int clientId
            ? RedirectToAction(nameof(ClientDetails), new { id = clientId })
            : RedirectToAction(nameof(AlertsFollowUp));
    }
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ClientDetails(int? id)
    {
        if (!TryGetCurrentUserId(out var actor)) return Challenge();
        if (await TherapistPricingOperations.ApprovedApplicationAsync(_db, actor) is null) return Forbid();
        if (id is null) return View(new CareClient());
        var client = await _db.Users.AsNoTracking().Where(u => u.UserId == id && u.AccountStatus == "Active" &&
            u.Role.RoleName == "Personal User" && _db.TherapistAssignments.Any(a => a.PersonalUserId == u.UserId &&
                a.TherapistUserId == actor && a.Status == "Active" && a.EndedAt == null))
            .Select(u => new CareClient { Id = u.UserId, Name = u.DisplayName }).SingleOrDefaultAsync();
        if (client is null) return NotFound();
        var clinical = await ClinicalSafetyGroupOperations.ClinicalAsync(_db, actor);
        if (clinical is not null)
        {
            clinical.Clients = clinical.Clients.Where(c => c.Id == id).ToList();
            clinical.Notes = clinical.Notes.Where(n => n.PersonalUserId == id).ToList();
            var noteIds = clinical.Notes.Select(n => n.ClinicalNoteId).ToHashSet();
            clinical.Revisions = clinical.Revisions.Where(r => noteIds.Contains(r.ClinicalNoteId)).ToList();
            ViewBag.ClientClinical = clinical;
        }
        var care = await ConsultationOperations.CarePageAsync(_db, actor, "Therapist");
        var requestIds = await _db.ConsultationRequests.AsNoTracking()
            .Where(r => r.TherapistUserId == actor && r.PersonalUserId == id)
            .Select(r => r.ConsultationRequestId).ToListAsync();
        ViewBag.ClientSessions = care.Sessions.Where(s => requestIds.Contains(s.RequestId)).ToList();
        var followUpIds = await (from f in _db.TherapistFollowUps.AsNoTracking()
            join a in _db.SafetyAlerts.AsNoTracking() on f.SafetyAlertId equals a.SafetyAlertId
            where f.TherapistUserId == actor && a.PersonalUserId == id
            select f.TherapistFollowUpId).ToListAsync();
        var followUps = await ClinicalSafetyGroupOperations.FollowUpsAsync(_db, actor);
        ViewBag.ClientFollowUps = followUps?.Where(f => followUpIds.Contains(f.FollowUp.TherapistFollowUpId)).ToList()
            ?? new List<FollowUpItem>();
        return View(client);
    }
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ClinicalNotes()
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        var page = await ClinicalSafetyGroupOperations.ClinicalAsync(_db, id);
        return page is null ? Forbid() : View(page);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveClinicalNote(ClinicalNoteInput input, int? returnClientId = null)
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        TempData["ClinicalNotice"] = ModelState.IsValid && await ClinicalSafetyGroupOperations.SaveNoteAsync(_db, id, input)
            ? "Note saved." : "The note could not be saved. Check the client, session and note state.";
        return returnClientId == input.PersonalUserId
            ? RedirectToAction(nameof(ClientDetails), new { id = returnClientId })
            : RedirectToAction(nameof(ClinicalNotes));
    }
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ConsultationsRequests()
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        if (await TherapistPricingOperations.ApprovedApplicationAsync(_db, id) is null) return Forbid();
        var page = await ConsultationOperations.CarePageAsync(_db, id, "Therapist");
        await HttpContext.RequestServices.GetRequiredService<MediaRoomOperations>().MarkAvailable(id,page.Sessions);
        return View(new CareRecordsPage { Requests = page.Requests, Sessions = page.Sessions,
            Feedback = TempData["ReviewFeedback"] as string });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewConsultation(int requestId, string decision)
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        TempData["ReviewFeedback"] = await ConsultationOperations.ReviewAsync(_db, id, requestId, decision)
            ? "Consultation decision recorded." : "This request cannot be reviewed.";
        return RedirectToAction(nameof(ConsultationsRequests));
    }
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GroupSessions(int? revise)
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        if (await TherapistPricingOperations.ApprovedApplicationAsync(_db, id) is null) return Forbid();
        var groups = await _db.GroupSessions.AsNoTracking().Where(g => g.TherapistUserId == id).ToListAsync();
        var ids = groups.Select(g => g.GroupSessionId).ToList();
        return View(new GroupPage { Sessions = groups,
            Revision = revise is null ? null : groups.FirstOrDefault(g => g.GroupSessionId == revise &&
                (g.PublicationStatus == "Draft" || g.PublicationStatus == "Rejected" || g.PublicationStatus == "NeedsChanges")),
            Reviews = await _db.GroupSessionReviews.AsNoTracking().Where(r => ids.Contains(r.GroupSessionId)).OrderBy(r => r.ReviewId).ToListAsync(),
            Participants = await _db.GroupSessionParticipations.AsNoTracking().Where(p => ids.Contains(p.GroupSessionId)).ToListAsync() });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitGroupSession(GroupSessionInput input)
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        TempData["ClinicalNotice"] = ModelState.IsValid && await ClinicalSafetyGroupOperations.SubmitGroupAsync(_db, id, input)
            ? (input.SaveDraft ? "Draft saved." : "Session submitted for review.") : "Invalid session or therapist not eligible.";
        return RedirectToAction(nameof(GroupSessions));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewGroupParticipation(int groupId, int participationId, string decision)
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        TempData["ClinicalNotice"] = await ClinicalSafetyGroupOperations.ReviewParticipationAsync(_db, id, groupId, participationId, decision)
            ? "Participation reviewed." : "Participation is unavailable or eligibility is not verified.";
        return RedirectToAction(nameof(GroupSessions));
    }
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> MyClients()
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        if (await TherapistPricingOperations.ApprovedApplicationAsync(_db, id) is null) return Forbid();
        return View(await ConsultationOperations.CarePageAsync(_db, id, "Therapist"));
    }
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ReportsProgress(DateTime? from, DateTime? to)
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        if (!ModelState.IsValid || (from.HasValue && to.HasValue && from.Value.Date > to.Value.Date) ||
            (to.HasValue && to.Value.Date == DateTime.MaxValue.Date)) return BadRequest();
        var workspace = await TherapistCompletionOperations.WorkspaceAsync(_db, id, from?.Date, to?.Date.AddDays(1));
        return workspace is null ? Forbid() : View(workspace);
    }
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Sessions()
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        if (await TherapistPricingOperations.ApprovedApplicationAsync(_db, id) is null) return Forbid();
        var model=await ConsultationOperations.CarePageAsync(_db,id,"Therapist");
        await HttpContext.RequestServices.GetRequiredService<MediaRoomOperations>().MarkAvailable(id,model.Sessions);
        return View(model);
    }
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> TherapistChat()
    {
        if (!TryGetCurrentUserId(out var id) || await TherapistPricingOperations.ApprovedApplicationAsync(_db,id) is null) return Forbid();
        ViewBag.MessageController="Therapist";
        ViewBag.MessageAssignments=await _db.TherapistAssignments.AsNoTracking().Where(a=>a.TherapistUserId==id).OrderByDescending(a=>a.AssignedAt).Select(a=>new MessagingAssignment(a.AssignmentId,a.Status)).ToListAsync();
        return View();
    }
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> PrivateMessages(int assignmentId)
    {
        if (!TryGetCurrentUserId(out var id) || await PrivateMessagingOperations.AccessAsync(_db,assignmentId,id,false) is null) return Forbid();
        return Json(await _db.TherapistMessages.AsNoTracking().Where(m=>_db.TherapistConversations.Any(c=>c.ConversationId==m.ConversationId && c.AssignmentId==assignmentId)).OrderBy(m=>m.SentAt).ThenBy(m=>m.MessageId).Select(m=>new {m.MessageId,m.SenderUserId,m.MessageText,m.SentAt}).ToListAsync());
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> SendPrivateMessage(int assignmentId,string? message)
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        return await PrivateMessagingOperations.SendAsync(_db,assignmentId,id,message) ? Ok() : Forbid();
    }
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> Earnings()
    {
        if (!TryGetCurrentUserId(out var id) || await TherapistPricingOperations.ApprovedApplicationAsync(_db,id) is null) return Forbid();
        ViewBag.Revenue=await PersonalFinanceOperations.TherapistRevenueAsync(_db,id);
        ViewBag.DemoFinance = DemoPaymentOperations.IsDemoDatabase(_db);
        ViewBag.Settlements=await _db.TherapistSettlements.AsNoTracking().Where(s=>s.TherapistUserId==id).OrderByDescending(s=>s.PeriodStart).ToListAsync();
        ViewBag.Outstanding=await DemoFinanceOperations.OutstandingAsync(_db,id);
        ViewBag.Outstanding=await DemoFinanceOperations.OutstandingAsync(_db,id);
        return View();
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CareAgreement(AgreementInput input)
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        TempData["ClinicalNotice"] = ModelState.IsValid && await TherapistCompletionOperations.AgreeAsync(_db, id, "Therapist", input)
            ? "Agreement recorded." : "Agreement unavailable.";
        return RedirectToAction(nameof(Dashboard));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AmendClinicalNote(AmendmentInput input, int? returnClientId = null)
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        TempData["ClinicalNotice"] = ModelState.IsValid && await TherapistCompletionOperations.AmendAsync(_db, id, input)
            ? "Revision saved." : "Revision unavailable.";
        return returnClientId is int clientId
            ? RedirectToAction(nameof(ClientDetails), new { id = clientId })
            : RedirectToAction(nameof(ClinicalNotes));
    }
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ProfileSettings()
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        var app = await TherapistPricingOperations.ApprovedApplicationAsync(_db, id);
        var profile = await _db.TherapistProfiles.AsNoTracking().SingleOrDefaultAsync(p => p.TherapistUserId == id);
        var account = await GetActiveTherapistAsync(id);
        if (app is null || profile is null || account is null) return Forbid();
        return View(new TherapistSettingsModel { DisplayName = account.DisplayName, Email = account.Email,
            Title = app.ProfessionalTitle, Specialization = app.Specialization, Experience = app.ExperienceSummary,
            YearsExperience = app.YearsExperience, Biography = app.Biography, Formats = app.ConsultationFormats,
            Languages = app.Languages, Listed = profile.IsDirectoryListed, Availability = profile.AvailabilityStatus,
            Prices = await TherapistPricingOperations.PricesAsync(_db, id) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProfileSettings(bool listed, string? availability)
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        if (availability is not ("Available" or "Unavailable")) return BadRequest();
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await _db.Database.SqlQuery<int>($"SELECT UserID AS Value FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE UserID = {id}").FirstOrDefaultAsync();
        if (await TherapistPricingOperations.ApprovedApplicationAsync(_db, id) is null) return Forbid();
        var profile = await _db.TherapistProfiles.SingleOrDefaultAsync(p => p.TherapistUserId == id);
        if (profile is null) return Forbid();
        profile.IsDirectoryListed = listed;
        profile.AvailabilityStatus = availability;
        profile.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["PriceNotice"] = "Profile settings saved.";
        return RedirectToAction(nameof(ProfileSettings));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProposePrice(PriceProposalInput input)
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        if (!ModelState.IsValid) TempData["PriceNotice"] = "Invalid price proposal.";
        else TempData["PriceNotice"] = await TherapistPricingOperations.SubmitAsync(_db, id, input) ?? "Price proposal submitted.";
        return RedirectToAction(nameof(ProfileSettings));
    }

    [HttpGet]
    public async Task<IActionResult> Application()
    {
        if (!TryGetCurrentUserId(out var userId)) return Challenge();

        var account = await GetActiveTherapistAsync(userId);
        if (account is null) return Forbid();

        var model = await BuildApplicationPageAsync(account);
        model.PageNotice = TempData["TherapistApplicationNotice"] as string;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaximumRequestBytes)]
    public async Task<IActionResult> Application(TherapistApplicationViewModel model, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId)) return Challenge();

        var account = await GetActiveTherapistAsync(userId);
        if (account is null) return Forbid();

        var latest = await GetLatestApplicationAsync(userId);
        SetPageAccountAndStatus(model, account, latest);

        if (!CanSubmit(latest))
        {
            model.PageNotice = SubmissionStateMessage(latest);
            await PopulateDocumentsAsync(model, latest?.ApplicationId);
            return View(model);
        }

        TrimApplicationFields(model);
        ValidateApplicationRules(model);
        if (!ModelState.IsValid)
        {
            await PopulateDocumentsAsync(model, latest?.ApplicationId);
            return View(model);
        }

        var stagedUploads = new List<StagedUpload>();
        var movedFiles = new List<string>();
        var committed = false;
        try
        {
            var storageRoot = GetPrivateStorageRoot();
            var stagingRoot = Path.Combine(storageRoot, ".staging");
            Directory.CreateDirectory(stagingRoot);

            var photo = await StageUploadAsync(model.ProfilePhoto, nameof(model.ProfilePhoto), "ProfilePhoto", "Profile photo", null, null, true, stagingRoot, stagedUploads, cancellationToken);
            var qualification = await StageUploadAsync(model.QualificationFile, nameof(model.QualificationFile), "Qualification", model.QualificationName, model.QualificationInstitution, null, false, stagingRoot, stagedUploads, cancellationToken);
            var license = await StageUploadAsync(model.LicenseFile, nameof(model.LicenseFile), "ProfessionalLicense", "Professional license", model.LicenseIssuingOrganization, model.LicenseReference, false, stagingRoot, stagedUploads, cancellationToken);
            var cv = await StageUploadAsync(model.CvFile, nameof(model.CvFile), "CV", "Curriculum vitae", null, null, false, stagingRoot, stagedUploads, cancellationToken);

            var optionalIndex = 1;
            foreach (var file in model.SpecializationCertificates)
            {
                await StageUploadAsync(file, nameof(model.SpecializationCertificates), "Certificate", $"Specialization certificate {optionalIndex++}", null, null, false, stagingRoot, stagedUploads, cancellationToken);
            }

            optionalIndex = 1;
            foreach (var file in model.ExperienceCertificates)
            {
                await StageUploadAsync(file, nameof(model.ExperienceCertificates), "Certificate", $"Experience certificate {optionalIndex++}", null, null, false, stagingRoot, stagedUploads, cancellationToken);
            }

            optionalIndex = 1;
            foreach (var file in model.SupportingDocuments)
            {
                await StageUploadAsync(file, nameof(model.SupportingDocuments), "SupportingDocument", $"Supporting document {optionalIndex++}", null, null, false, stagingRoot, stagedUploads, cancellationToken);
            }

            if (!ModelState.IsValid || photo is null || qualification is null || license is null || cv is null)
            {
                await PopulateDocumentsAsync(model, latest?.ApplicationId);
                return View(model);
            }

            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            try
            {
                var accountIsStillActive = await _db.Users.AsNoTracking()
                    .AnyAsync(user => user.UserId == userId && user.AccountStatus == "Active" && user.Role.RoleName == "Therapist", cancellationToken);
                if (!accountIsStillActive)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return Forbid();
                }

                latest = await GetLatestApplicationAsync(userId, cancellationToken);
                if (!CanSubmit(latest))
                {
                    await transaction.RollbackAsync(cancellationToken);
                    SetPageAccountAndStatus(model, account, latest);
                    model.PageNotice = SubmissionStateMessage(latest);
                    await PopulateDocumentsAsync(model, latest?.ApplicationId);
                    return View(model);
                }

                var now = DateTime.UtcNow;
                var application = new TherapistApplication
                {
                    TherapistUserId = userId,
                    ApplicationNumber = (latest?.ApplicationNumber ?? 0) + 1,
                    ProfessionalTitle = model.ProfessionalTitle,
                    Specialization = model.Specialization,
                    ExperienceSummary = model.ExperienceSummary,
                    Biography = model.Biography,
                    Languages = model.Languages,
                    ConsultationFormats = model.ConsultationFormats,
                    ClinicLocation = model.ClinicLocation,
                    YearsExperience = (short)(model.YearsExperience ?? 0),
                    SubmittedAt = now
                };
                _db.TherapistApplications.Add(application);
                await _db.SaveChangesAsync(cancellationToken);

                var allUploads = new[] { photo, qualification, license, cv }
                    .Concat(stagedUploads.Where(upload => upload != photo && upload != qualification && upload != license && upload != cv));
                foreach (var upload in allUploads)
                {
                    _db.TherapistCredentials.Add(new TherapistCredential
                    {
                        ApplicationId = application.ApplicationId,
                        CredentialType = upload.CredentialType,
                        CredentialName = upload.CredentialName,
                        IssuingOrganization = upload.IssuingOrganization,
                        CredentialReference = upload.CredentialReference,
                        FileReference = upload.StoredFileName,
                        FileName = upload.OriginalFileName,
                        ContentType = upload.ContentType,
                        FileSizeBytes = upload.FileSizeBytes,
                        UploadedAt = now
                    });
                }

                var profile = account.UserProfile;
                if (profile is null)
                {
                    profile = new UserProfile
                    {
                        UserId = userId,
                        PreferredLanguage = "ar",
                        CreatedAt = now
                    };
                    _db.UserProfiles.Add(profile);
                    account.UserProfile = profile;
                }
                profile.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone;
                profile.ProfilePhotoFileReference = photo.StoredFileName;
                profile.UpdatedAt = now;

                await _db.SaveChangesAsync(cancellationToken);

                foreach (var upload in stagedUploads)
                {
                    var finalPath = Path.Combine(storageRoot, upload.StoredFileName);
                    System.IO.File.Move(upload.StagingPath, finalPath);
                    movedFiles.Add(finalPath);
                }

                await transaction.CommitAsync(cancellationToken);
                committed = true;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }

            TempData["TherapistApplicationNotice"] = "Your application was submitted for Admin review. The database saved it as Pending.";
            return RedirectToAction(nameof(Application));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Therapist application submission failed for UserID {UserId}.", userId);
            ModelState.AddModelError(string.Empty, "The application could not be saved. Your uploaded files were removed; please try again.");
            var latestAfterFailure = await GetLatestApplicationAsync(userId, cancellationToken);
            SetPageAccountAndStatus(model, account, latestAfterFailure);
            await PopulateDocumentsAsync(model, latestAfterFailure?.ApplicationId);
            return View(model);
        }
        finally
        {
            foreach (var upload in stagedUploads)
            {
                TryDeleteFile(upload.StagingPath);
            }

            if (!committed)
            {
                foreach (var path in movedFiles) TryDeleteFile(path);
            }
        }
    }

    [HttpGet]
    public async Task<IActionResult> ApplicationDocument(int id)
    {
        if (!TryGetCurrentUserId(out var userId)) return Challenge();

        var credential = await _db.TherapistCredentials.AsNoTracking()
            .Include(item => item.Application)
            .SingleOrDefaultAsync(item => item.CredentialId == id && item.Application.TherapistUserId == userId);
        if (credential?.FileReference is null) return NotFound();

        var path = ResolvePrivateFilePath(credential.FileReference);
        if (path is null || !System.IO.File.Exists(path) ||
            credential.ContentType is not ("application/pdf" or "image/jpeg" or "image/png"))
        {
            return NotFound();
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "no-store";
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return File(stream, credential.ContentType, SafeDownloadName(credential.FileName), enableRangeProcessing: false);
    }

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var action = context.ActionDescriptor.RouteValues["action"];
        if (!string.Equals(action, nameof(Application), StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(action, nameof(ApplicationDocument), StringComparison.OrdinalIgnoreCase))
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                context.Result = Challenge();
                return;
            }

            if (await GetActiveTherapistAsync(userId) is null)
            {
                context.Result = Forbid();
                return;
            }

            var latest = await GetLatestApplicationAsync(userId);
            if (!string.Equals(latest?.Status, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                context.Result = new RedirectToActionResult(nameof(Application), "Therapist", null);
                return;
            }
        }

        await next();
    }

    private async Task<User?> GetActiveTherapistAsync(int userId)
    {
        var account = await _db.Users.Include(user => user.Role)
            .Include(user => user.UserProfile)
            .SingleOrDefaultAsync(user => user.UserId == userId);
        return account is { AccountStatus: "Active" } && account.Role.RoleName == "Therapist" ? account : null;
    }

    private async Task<TherapistApplicationSnapshot?> GetLatestApplicationAsync(int userId, CancellationToken cancellationToken = default)
    {
        var latest = await _db.TherapistApplications.AsNoTracking()
            .Where(application => application.TherapistUserId == userId)
            .OrderByDescending(application => application.ApplicationNumber)
            .ThenByDescending(application => application.SubmittedAt)
            .ThenByDescending(application => application.ApplicationId)
            .Select(application => new
            {
                application.ApplicationId,
                application.ApplicationNumber,
                Status = application.TherapistApplicationStatusHistories
                    .OrderByDescending(history => history.ChangedAt)
                    .ThenByDescending(history => history.ApplicationStatusHistoryId)
                    .Select(history => history.ApplicationStatus)
                    .FirstOrDefault(),
                ReviewNotes = application.TherapistApplicationStatusHistories
                    .OrderByDescending(history => history.ChangedAt)
                    .ThenByDescending(history => history.ApplicationStatusHistoryId)
                    .Select(history => history.ReviewNotes)
                    .FirstOrDefault(),
                StatusChangedAt = application.TherapistApplicationStatusHistories
                    .OrderByDescending(history => history.ChangedAt)
                    .ThenByDescending(history => history.ApplicationStatusHistoryId)
                    .Select(history => (DateTime?)history.ChangedAt)
                    .FirstOrDefault(),
                application.ProfessionalTitle,
                application.Specialization,
                application.ExperienceSummary,
                application.Biography,
                application.Languages,
                application.ConsultationFormats,
                application.ClinicLocation,
                application.YearsExperience,
                QualificationName = application.TherapistCredentials
                    .Where(credential => credential.CredentialType == "Qualification")
                    .OrderBy(credential => credential.CredentialId)
                    .Select(credential => credential.CredentialName)
                    .FirstOrDefault(),
                QualificationInstitution = application.TherapistCredentials
                    .Where(credential => credential.CredentialType == "Qualification")
                    .OrderBy(credential => credential.CredentialId)
                    .Select(credential => credential.IssuingOrganization)
                    .FirstOrDefault(),
                LicenseIssuingOrganization = application.TherapistCredentials
                    .Where(credential => credential.CredentialType == "ProfessionalLicense")
                    .OrderBy(credential => credential.CredentialId)
                    .Select(credential => credential.IssuingOrganization)
                    .FirstOrDefault(),
                LicenseReference = application.TherapistCredentials
                    .Where(credential => credential.CredentialType == "ProfessionalLicense")
                    .OrderBy(credential => credential.CredentialId)
                    .Select(credential => credential.CredentialReference)
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return latest is null
            ? null
            : new TherapistApplicationSnapshot(
                latest.ApplicationId,
                latest.ApplicationNumber,
                latest.Status,
                latest.ReviewNotes,
                latest.StatusChangedAt,
                latest.ProfessionalTitle,
                latest.Specialization,
                latest.ExperienceSummary,
                latest.Biography,
                latest.Languages,
                latest.ConsultationFormats,
                latest.ClinicLocation,
                latest.YearsExperience,
                latest.QualificationName,
                latest.QualificationInstitution,
                latest.LicenseIssuingOrganization,
                latest.LicenseReference);
    }

    private async Task<TherapistApplicationViewModel> BuildApplicationPageAsync(User account)
    {
        var model = new TherapistApplicationViewModel();
        var latest = await GetLatestApplicationAsync(account.UserId);
        SetPageAccountAndStatus(model, account, latest);
        await PopulateDocumentsAsync(model, latest?.ApplicationId);

        model.ApplicationHistory = await _db.TherapistApplicationStatusHistories.AsNoTracking()
            .Where(history => history.Application.TherapistUserId == account.UserId)
            .OrderByDescending(history => history.ChangedAt)
            .ThenByDescending(history => history.ApplicationStatusHistoryId)
            .Select(history => new TherapistApplicationStatusHistoryViewModel(
                history.Application.ApplicationNumber,
                history.ApplicationStatus,
                history.ChangedAt,
                history.ReviewNotes))
            .ToListAsync();

        if (latest is { Status: "Rejected" or "NeedsChanges" })
        {
            model.ProfessionalTitle = latest.ProfessionalTitle;
            model.Specialization = latest.Specialization;
            model.ExperienceSummary = latest.ExperienceSummary ?? string.Empty;
            model.Biography = latest.Biography ?? string.Empty;
            model.Languages = latest.Languages ?? string.Empty;
            model.ConsultationFormats = latest.ConsultationFormats ?? string.Empty;
            model.ClinicLocation = latest.ClinicLocation;
            model.YearsExperience = latest.YearsExperience;
            model.Phone = account.UserProfile?.Phone;
            model.QualificationName = latest.QualificationName ?? string.Empty;
            model.QualificationInstitution = latest.QualificationInstitution ?? string.Empty;
            model.LicenseIssuingOrganization = latest.LicenseIssuingOrganization ?? string.Empty;
            model.LicenseReference = latest.LicenseReference ?? string.Empty;
        }

        return model;
    }

    private void SetPageAccountAndStatus(TherapistApplicationViewModel model, User account, TherapistApplicationSnapshot? latest)
    {
        model.AccountName = account.DisplayName;
        model.AccountEmail = account.Email;
        model.CurrentStatus = DisplayStatus(latest?.Status);
        model.ReviewNotes = latest?.ReviewNotes;
        model.ReviewDate = latest?.Status is "Approved" or "Rejected" or "NeedsChanges"
            ? latest.StatusChangedAt
            : null;
        model.CanSubmit = CanSubmit(latest);
        model.PageNotice ??= SubmissionStateMessage(latest);
    }

    private async Task PopulateDocumentsAsync(TherapistApplicationViewModel model, int? applicationId)
    {
        if (applicationId is null)
        {
            model.Documents = [];
            return;
        }

        model.Documents = await _db.TherapistCredentials.AsNoTracking()
            .Where(credential => credential.ApplicationId == applicationId.Value && credential.FileReference != null)
            .OrderBy(credential => credential.CredentialId)
            .Select(credential => new TherapistApplicationDocumentViewModel(
                credential.CredentialId,
                credential.CredentialName,
                credential.FileName ?? "Uploaded document"))
            .ToListAsync();
    }

    private static bool CanSubmit(TherapistApplicationSnapshot? latest) => latest is null ||
        string.Equals(latest.Status, "Rejected", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(latest.Status, "NeedsChanges", StringComparison.OrdinalIgnoreCase);

    private static string DisplayStatus(string? status) => status switch
    {
        "Pending" => "Pending",
        "Approved" => "Approved",
        "Rejected" => "Rejected",
        "NeedsChanges" => "Needs Changes",
        _ => "Not submitted"
    };

    private static string SubmissionStateMessage(TherapistApplicationSnapshot? latest) => latest?.Status switch
    {
        "Pending" => "Your application is awaiting Admin review. A second pending application cannot be submitted.",
        "Approved" => "Your application is approved. Therapist Portal access is available.",
        "Rejected" or "NeedsChanges" => "You may submit a new application. Previous applications and review notes remain in the history.",
        null => "Complete the form and required documents, then submit your application for Admin review.",
        _ => "The latest application status must be reviewed before another submission."
    };

    private void TrimApplicationFields(TherapistApplicationViewModel model)
    {
        model.ProfessionalTitle = model.ProfessionalTitle.Trim();
        model.Specialization = model.Specialization.Trim();
        model.ExperienceSummary = model.ExperienceSummary.Trim();
        model.Biography = model.Biography.Trim();
        model.Languages = model.Languages.Trim();
        model.ConsultationFormats = model.ConsultationFormats.Trim();
        model.ClinicLocation = string.IsNullOrWhiteSpace(model.ClinicLocation) ? null : model.ClinicLocation.Trim();
        model.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
        model.QualificationName = model.QualificationName.Trim();
        model.QualificationInstitution = model.QualificationInstitution.Trim();
        model.LicenseIssuingOrganization = model.LicenseIssuingOrganization.Trim();
        model.LicenseReference = model.LicenseReference.Trim();
    }

    private void ValidateApplicationRules(TherapistApplicationViewModel model)
    {
        if (!ConsultationFormats.Contains(model.ConsultationFormats))
        {
            ModelState.AddModelError(nameof(model.ConsultationFormats), "Choose one of the available consultation formats.");
        }

        if (model.ConsultationFormats is "In person" or "Online and in person" && string.IsNullOrWhiteSpace(model.ClinicLocation))
        {
            ModelState.AddModelError(nameof(model.ClinicLocation), "Enter a clinic location when offering in-person consultations.");
        }

        if (model.SpecializationCertificates.Count > MaximumOptionalFilesPerCategory)
        {
            ModelState.AddModelError(nameof(model.SpecializationCertificates), "You can upload up to five specialization certificates.");
        }

        if (model.ExperienceCertificates.Count > MaximumOptionalFilesPerCategory)
        {
            ModelState.AddModelError(nameof(model.ExperienceCertificates), "You can upload up to five experience certificates.");
        }

        if (model.SupportingDocuments.Count > MaximumOptionalFilesPerCategory)
        {
            ModelState.AddModelError(nameof(model.SupportingDocuments), "You can upload up to five supporting documents.");
        }

        var totalBytes = new[] { model.ProfilePhoto, model.QualificationFile, model.LicenseFile, model.CvFile }
            .Where(file => file is not null)
            .Sum(file => file!.Length) + model.SpecializationCertificates.Sum(file => file.Length) +
            model.ExperienceCertificates.Sum(file => file.Length) + model.SupportingDocuments.Sum(file => file.Length);
        if (totalBytes > MaximumRequestBytes - 1024 * 1024)
        {
            ModelState.AddModelError(string.Empty, "The total upload is too large. Reduce the combined file size and try again.");
        }
    }

    private async Task<StagedUpload?> StageUploadAsync(
        IFormFile? file,
        string fieldName,
        string credentialType,
        string credentialName,
        string? issuingOrganization,
        string? credentialReference,
        bool isProfilePhoto,
        string stagingRoot,
        List<StagedUpload> stagedUploads,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            ModelState.AddModelError(fieldName, isProfilePhoto ? "Upload a profile photo." : "Choose a non-empty document file.");
            return null;
        }

        var maximumBytes = isProfilePhoto ? MaximumPhotoBytes : MaximumDocumentBytes;
        if (file.Length > maximumBytes)
        {
            ModelState.AddModelError(fieldName, isProfilePhoto ? "The profile photo must be 5 MB or smaller." : "Each document must be 10 MB or smaller.");
            return null;
        }

        var stagingName = $"{Guid.NewGuid():N}.upload";
        var stagingPath = Path.Combine(stagingRoot, stagingName);
        try
        {
            await using (var output = new FileStream(stagingPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                await file.CopyToAsync(output, cancellationToken);
            }

            if (new FileInfo(stagingPath).Length != file.Length)
            {
                TryDeleteFile(stagingPath);
                ModelState.AddModelError(fieldName, "The uploaded file could not be read completely.");
                return null;
            }

            var detectedContentType = await DetectContentTypeAsync(stagingPath, cancellationToken);
            if (detectedContentType is null || (isProfilePhoto && detectedContentType == "application/pdf"))
            {
                TryDeleteFile(stagingPath);
                ModelState.AddModelError(fieldName, isProfilePhoto
                    ? "Profile photos must be valid JPG or PNG image files."
                    : "Documents must be valid PDF, JPG, or PNG files.");
                return null;
            }

            var storedFileName = $"{Guid.NewGuid():N}{ExtensionFor(detectedContentType)}";
            var staged = new StagedUpload(
                stagingPath,
                storedFileName,
                SafeStoredOriginalName(file.FileName),
                detectedContentType,
                file.Length,
                credentialType,
                credentialName,
                issuingOrganization,
                credentialReference);
            stagedUploads.Add(staged);
            return staged;
        }
        catch
        {
            TryDeleteFile(stagingPath);
            throw;
        }
    }

    private static async Task<string?> DetectContentTypeAsync(string path, CancellationToken cancellationToken)
    {
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 8, FileOptions.Asynchronous | FileOptions.SequentialScan);
        if (file.Length < 8) return null;

        var header = new byte[8];
        var bytesRead = await file.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        if (bytesRead >= 5 && header.AsSpan(0, 5).SequenceEqual("%PDF-"u8))
        {
            var tailLength = (int)Math.Min(file.Length, 1024);
            var tail = new byte[tailLength];
            file.Position = file.Length - tailLength;
            var tailBytes = await file.ReadAsync(tail.AsMemory(0, tail.Length), cancellationToken);
            return tailBytes == tail.Length && tail.AsSpan().IndexOf("%%EOF"u8) >= 0 ? "application/pdf" : null;
        }

        if (bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            var end = new byte[2];
            file.Position = file.Length - end.Length;
            var endBytes = await file.ReadAsync(end.AsMemory(), cancellationToken);
            return endBytes == 2 && end[0] == 0xFF && end[1] == 0xD9 ? "image/jpeg" : null;
        }

        if (bytesRead == 8 && header.AsSpan().SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }) && file.Length >= 45)
        {
            var ihdr = new byte[4];
            file.Position = 12;
            var ihdrBytes = await file.ReadAsync(ihdr.AsMemory(), cancellationToken);
            var tail = new byte[12];
            file.Position = file.Length - tail.Length;
            var tailBytes = await file.ReadAsync(tail.AsMemory(), cancellationToken);
            var iend = new byte[] { 0, 0, 0, 0, 0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82 };
            if (ihdrBytes == 4 && ihdr.AsSpan().SequenceEqual("IHDR"u8) && tailBytes == 12 && tail.AsSpan().SequenceEqual(iend))
                return "image/png";
        }

        return null;
    }

    private static string ExtensionFor(string contentType) => contentType switch
    {
        "application/pdf" => ".pdf",
        "image/jpeg" => ".jpg",
        "image/png" => ".png",
        _ => throw new InvalidOperationException("Unsupported validated upload type.")
    };

    private static string SafeStoredOriginalName(string? fileName)
    {
        var leaf = (fileName ?? string.Empty).Replace('\\', '/').Split('/').LastOrDefault() ?? string.Empty;
        var safe = new string(leaf.Where(character => !char.IsControl(character)).Take(255).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(safe) ? "Uploaded document" : safe;
    }

    private static string SafeDownloadName(string? fileName) => SafeStoredOriginalName(fileName);

    private string GetPrivateStorageRoot()
    {
        var root = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "App_Data", "private-uploads"));
        var webRoot = Path.GetFullPath(_environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot"));
        var webRootPrefix = webRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (root.StartsWith(webRootPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Private uploads must be stored outside wwwroot.");
        }
        return root;
    }

    private string? ResolvePrivateFilePath(string fileReference)
    {
        if (!Regex.IsMatch(fileReference, @"\A[a-f0-9]{32}\.(?:pdf|jpg|png)\z", RegexOptions.CultureInvariant)) return null;
        var root = GetPrivateStorageRoot();
        var path = Path.GetFullPath(Path.Combine(root, fileReference));
        var rootPrefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return path.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase) ? path : null;
    }

    private void TryDeleteFile(string path)
    {
        try
        {
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "A temporary therapist upload could not be removed.");
        }
    }

    private bool TryGetCurrentUserId(out int userId) => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    private sealed record TherapistApplicationSnapshot(
        int ApplicationId,
        int ApplicationNumber,
        string? Status,
        string? ReviewNotes,
        DateTime? StatusChangedAt,
        string ProfessionalTitle,
        string Specialization,
        string? ExperienceSummary,
        string? Biography,
        string? Languages,
        string? ConsultationFormats,
        string? ClinicLocation,
        short? YearsExperience,
        string? QualificationName,
        string? QualificationInstitution,
        string? LicenseIssuingOrganization,
        string? LicenseReference);

    private sealed record StagedUpload(
        string StagingPath,
        string StoredFileName,
        string OriginalFileName,
        string ContentType,
        long FileSizeBytes,
        string CredentialType,
        string CredentialName,
        string? IssuingOrganization,
        string? CredentialReference);
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GroupDecision(int groupId, string decision, string? reason)
    {
        if (!TryGetCurrentUserId(out var id)) return Challenge();
        var changed = await ClosureOperations.GroupDecision(_db, id, groupId, decision, reason);
        if (changed) await HttpContext.RequestServices.GetRequiredService<MediaRoomOperations>().Recover(false);
        TempData["ClinicalNotice"] = changed
            ? "Group status updated / تم تحديث حالة الجلسة" : "Action unavailable / الإجراء غير متاح";
        return RedirectToAction(nameof(GroupSessions));
    }}

