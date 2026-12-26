using System.Data;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public static class ConsultationOperations
{
    public static Task<bool> CanProgressForCareAsync(NafasDbContext db, ConsultationRequest request) => CanProgressAsync(db, request);
    private static readonly TimeZoneInfo Jordan = GetJordan();
    private static TimeZoneInfo GetJordan()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Jordan Standard Time"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman"); }
    }

    public static DateTimeOffset? PreferredTime(DateTime? value, DateTimeOffset now)
    {
        if (value is null) return null;
        // PreferredDateTime is datetimeoffset(0); use the same precision for duplicate checks.
        var local = DateTime.SpecifyKind(value.Value.AddTicks(-(value.Value.Ticks % TimeSpan.TicksPerSecond)), DateTimeKind.Unspecified);
        if (Jordan.IsInvalidTime(local) || Jordan.IsAmbiguousTime(local)) return null;
        var result = new DateTimeOffset(local, Jordan.GetUtcOffset(local));
        return result > now ? result : null;
    }

    public static string JordanTime(DateTimeOffset value) =>
        TimeZoneInfo.ConvertTime(value, Jordan).ToString("yyyy-MM-dd HH:mm zzz");

    public static bool SupportsFormat(string? formats, string? format) =>
        format is "Online" or "In person" &&
        (formats == "Online and in person" || formats == format);

    // Call inside the scheduling transaction after locking the therapist row.
    // This validates a proposed interval only; it never confirms a session or payment.
    public static async Task<bool> IsSlotAvailableAsync(NafasDbContext db, int therapistId,
        DateTimeOffset start, int durationMinutes, int? excludingSessionId = null)
    {
        if (db.Database.CurrentTransaction is null || durationMinutes <= 0 || start <= DateTimeOffset.UtcNow)
            return false;
        if (await TherapistPricingOperations.LockUserAsync(db, therapistId) == 0 ||
            await TherapistPricingOperations.ApprovedApplicationAsync(db, therapistId) is null) return false;
        var profile = await db.TherapistProfiles.AsNoTracking().SingleOrDefaultAsync(p => p.TherapistUserId == therapistId);
        if (profile?.AvailabilityStatus != "Available") return false;
        var end = start.AddMinutes(durationMinutes);
        return !await db.TherapistSessions.AsNoTracking().AnyAsync(s =>
            s.ConsultationRequest.TherapistUserId == therapistId && s.SessionStatus == "Scheduled" &&
            s.TherapistSessionId != excludingSessionId && s.SessionStartAt < end && s.SessionEndAt > start);
    }

    private static Task<bool> ActiveRoleAsync(NafasDbContext db, int id, string role) =>
        db.Users.AsNoTracking().AnyAsync(u => u.UserId == id && u.AccountStatus == "Active" && u.Role.RoleName == role);

    private static async Task<int?> CurrentPermissionAsync(NafasDbContext db, int connectionId, int familyId, int personalId)
    {
        var valid = await db.FamilyConnections.AsNoTracking().AnyAsync(c =>
            c.ConnectionId == connectionId && c.FamilyUserId == familyId && c.PersonalUserId == personalId &&
            c.IsActive && c.ConnectionStatus == "Accepted" &&
            c.FamilyUser.AccountStatus == "Active" && c.FamilyUser.Role.RoleName == "Family Member" &&
            c.PersonalUser.AccountStatus == "Active" && c.PersonalUser.Role.RoleName == "Personal User");
        if (!valid) return null;
        var latest = await db.FamilyConnectionPermissionHistories.AsNoTracking()
            .Where(p => p.ConnectionId == connectionId && p.PermissionType == "ConsultationRequests")
            .OrderByDescending(p => p.ChangedAt).ThenByDescending(p => p.PermissionEventId)
            .Select(p => new { p.PermissionEventId, p.PermissionAction, p.ChangedByUserId }).FirstOrDefaultAsync();
        return latest?.PermissionAction == "Enabled" && latest.ChangedByUserId == personalId ? latest.PermissionEventId : null;
    }

    private static async Task<bool> StandingPermissionValidAsync(NafasDbContext db, ConsultationRequest request)
    {
        if (request.FamilyConnectionId is null) return true;
        if (request.PersonalUserId is not int personal || request.FamilyPermissionEventId is not int permission) return false;
        return await CurrentPermissionAsync(db, request.FamilyConnectionId.Value, request.RequesterUserId, personal) == permission;
    }

    private static async Task<string?> LatestConsentAsync(NafasDbContext db, ConsultationRequest request)
    {
        if (request.FamilyConnectionId is null) return null;
        return await db.ConsultationRequestConsentHistories.AsNoTracking()
            .Where(c => c.ConsultationRequestId == request.ConsultationRequestId &&
                        c.PersonalUserId == request.PersonalUserId && c.ChangedByUserId == request.PersonalUserId)
            .OrderByDescending(c => c.ChangedAt).ThenByDescending(c => c.ConsentEventId)
            .Select(c => c.ConsentDecision).FirstOrDefaultAsync();
    }

    private static async Task<bool> ValidSnapshotAsync(NafasDbContext db, ConsultationRequest request)
    {
        if (request.PriceReviewId is null || request.PriceAmountSnapshot is null ||
            request.PriceCurrencySnapshot != "JOD" || request.DurationMinutesSnapshot is not > 0) return false;
        var review = await db.TherapistPriceReviewHistories.AsNoTracking().SingleOrDefaultAsync(r => r.PriceReviewId == request.PriceReviewId);
        if (review?.Decision != "Approved") return false;
        var proposal = await db.TherapistPriceProposals.AsNoTracking().SingleOrDefaultAsync(p => p.PriceProposalId == review.PriceProposalId);
        var expectedService = request.FamilyConnectionId is not null || request.PersonalUserId == request.RequesterUserId
            ? "Individual" : "Family";
        if (proposal is null || proposal.TherapistUserId != request.TherapistUserId ||
            proposal.ServiceType != expectedService ||
            proposal.Amount != request.PriceAmountSnapshot || proposal.Currency != request.PriceCurrencySnapshot ||
            proposal.DurationMinutes != request.DurationMinutesSnapshot) return false;
        // Replacement prices do not reprice an existing request. A formal withdrawal of its proposal blocks progression.
        return !await db.TherapistPriceReviewHistories.AsNoTracking()
            .AnyAsync(r => r.PriceProposalId == proposal.PriceProposalId && r.Decision == "Withdrawn");
    }

    private static async Task<bool> CanProgressAsync(NafasDbContext db, ConsultationRequest request)
    {
        var requesterRole = request.FamilyConnectionId is null && request.PersonalUserId == request.RequesterUserId
            ? "Personal User" : "Family Member";
        var app = await TherapistPricingOperations.ApprovedApplicationAsync(db, request.TherapistUserId);
        var profile = await db.TherapistProfiles.AsNoTracking()
            .SingleOrDefaultAsync(p => p.TherapistUserId == request.TherapistUserId);
        return await ActiveRoleAsync(db, request.RequesterUserId, requesterRole) &&
            (request.FamilyConnectionId is null || (request.PersonalUserId is int personal &&
                await ActiveRoleAsync(db, personal, "Personal User"))) &&
            app is not null && profile?.IsDirectoryListed == true && profile.AvailabilityStatus == "Available" &&
            SupportsFormat(app.ConsultationFormats, request.PreferredFormat) &&
            (request.PreferredFormat != "In person" || !string.IsNullOrWhiteSpace(app.ClinicLocation)) &&
            await StandingPermissionValidAsync(db, request) &&
            (request.FamilyConnectionId is null || await LatestConsentAsync(db, request) == "Approved") &&
            await ValidSnapshotAsync(db, request);
    }

    private static void Notify(NafasDbContext db, int recipient, int requestId, DateTime now, string key) =>
        NotificationOperations.AddConsultationUpdate(db, recipient, requestId, now, key);

    public static async Task<string?> SubmitAsync(NafasDbContext db, int actorId, string role, ConsultationInput input)
    {
        var now = DateTimeOffset.UtcNow;
        var preferred = PreferredTime(input.PreferredLocalDateTime, now);
        var topic = input.Topic?.Trim();
        var message = input.Message?.Trim();
        if (role is not ("Personal User" or "Family Member") || string.IsNullOrWhiteSpace(topic) || topic.Length > 120 ||
            message?.Length > 1000 || preferred is null || input.Format is not ("Online" or "In person") ||
            (role == "Personal User" && input.ConnectionId is not null)) return "Review the consultation details.";
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        // Price review and submission serialize on the same therapist row.
        if (await TherapistPricingOperations.LockUserAsync(db, input.TherapistUserId) == 0 ||
            !await ActiveRoleAsync(db, actorId, role)) return "Consultation unavailable.";
        var app = await TherapistPricingOperations.ApprovedApplicationAsync(db, input.TherapistUserId);
        var profile = await db.TherapistProfiles.AsNoTracking().SingleOrDefaultAsync(p => p.TherapistUserId == input.TherapistUserId);
        if (app is null || profile is null || !profile.IsDirectoryListed || profile.AvailabilityStatus != "Available" ||
            !SupportsFormat(app.ConsultationFormats, input.Format) ||
            (input.Format == "In person" && string.IsNullOrWhiteSpace(app.ClinicLocation))) return "Consultation unavailable.";
        int? personal = role == "Personal User" ? actorId : null;
        int? permission = null;
        if (input.ConnectionId is int connectionId)
        {
            personal = await db.FamilyConnections.AsNoTracking().Where(c => c.ConnectionId == connectionId && c.FamilyUserId == actorId)
                .Select(c => (int?)c.PersonalUserId).SingleOrDefaultAsync();
            if (personal is null) return "Consultation unavailable.";
            permission = await CurrentPermissionAsync(db, connectionId, actorId, personal.Value);
            if (permission is null) return "Consultation permission is required.";
        }
        var service = role == "Family Member" && input.ConnectionId is null ? "Family" : "Individual";
        var price = (await TherapistPricingOperations.PricesAsync(db, input.TherapistUserId))
            .SingleOrDefault(p => p.ServiceType == service && p.IsEffective);
        if (price?.ReviewId is null || price.Amount <= 0 || price.Currency != "JOD" || price.Duration <= 0)
            return "An approved price is required.";
        // A preferred time is still only a request. Avoid offering an already occupied interval.
        if (!await IsSlotAvailableAsync(db, input.TherapistUserId, preferred.Value, price.Duration))
            return "The preferred time is unavailable.";
        // A retried pending form must not create a second request or notification.
        var duplicate = await db.ConsultationRequests.AsNoTracking().AnyAsync(r =>
            r.RequesterUserId == actorId && r.TherapistUserId == input.TherapistUserId &&
            r.FamilyConnectionId == input.ConnectionId && r.RequestStatus == "Pending" &&
            r.Topic == topic && r.Message == message && r.PreferredDateTime == preferred &&
            r.PreferredFormat == input.Format);
        if (duplicate) return null;
        var request = new ConsultationRequest { RequesterUserId = actorId, PersonalUserId = personal,
            TherapistUserId = input.TherapistUserId, FamilyConnectionId = input.ConnectionId, FamilyPermissionEventId = permission,
            Topic = topic, Message = message, PreferredDateTime = preferred, PreferredFormat = input.Format,
            RequestStatus = "Pending", CreatedAt = now.UtcDateTime, PriceReviewId = price.ReviewId,
            PriceAmountSnapshot = price.Amount, PriceCurrencySnapshot = price.Currency, DurationMinutesSnapshot = price.Duration };
        db.ConsultationRequests.Add(request);
        await db.SaveChangesAsync();
        if (input.ConnectionId is not null)
            Notify(db, personal!.Value, request.ConsultationRequestId, now.UtcDateTime, "consultation.consent.requested");
        else
            Notify(db, input.TherapistUserId, request.ConsultationRequestId, now.UtcDateTime, "consultation.request.created");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return null;
    }

    public static async Task<bool> ConsentAsync(NafasDbContext db, int actorId, int requestId, string decision)
    {
        if (decision is not ("Approved" or "Rejected" or "Revoked")) return false;
        var therapistId = await db.ConsultationRequests.AsNoTracking().Where(r => r.ConsultationRequestId == requestId &&
            r.PersonalUserId == actorId).Select(r => (int?)r.TherapistUserId).SingleOrDefaultAsync();
        if (therapistId is null) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        // Use the same lock order as therapist review and price changes.
        await TherapistPricingOperations.LockUserAsync(db, therapistId.Value);
        await db.Database.SqlQuery<int>($"SELECT ConsultationRequestID AS Value FROM dbo.ConsultationRequests WITH (UPDLOCK,HOLDLOCK) WHERE ConsultationRequestID={requestId}").FirstOrDefaultAsync();
        var request = await db.ConsultationRequests.SingleOrDefaultAsync(r => r.ConsultationRequestId == requestId &&
            r.PersonalUserId == actorId && r.RequesterUserId != actorId && r.FamilyConnectionId != null);
        if (request is null || !await ActiveRoleAsync(db, actorId, "Personal User")) return false;
        var current = await LatestConsentAsync(db, request);
        if (decision != "Revoked" && !await StandingPermissionValidAsync(db, request)) return false;
        if (decision == "Approved" && (await TherapistPricingOperations.ApprovedApplicationAsync(db, request.TherapistUserId) is null ||
            !await ValidSnapshotAsync(db, request))) return false;
        if (current == decision) return true;
        if (decision == "Revoked" && current != "Approved") return false;
        if (decision != "Revoked" && request.RequestStatus != "Pending") return false;
        var now = DateTime.UtcNow;
        db.ConsultationRequestConsentHistories.Add(new ConsultationRequestConsentHistory {
            ConsultationRequestId = requestId, PersonalUserId = actorId, ChangedByUserId = actorId,
            ConsentDecision = decision, ChangedAt = now });
        if (await ActiveRoleAsync(db, request.RequesterUserId, "Family Member"))
            Notify(db, request.RequesterUserId, requestId, now, "consultation.consent.updated");
        if (decision is "Approved" or "Revoked" && await ActiveRoleAsync(db, request.TherapistUserId, "Therapist"))
            Notify(db, request.TherapistUserId, requestId, now,
                decision == "Approved" ? "consultation.request.created" : "consultation.consent.updated");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return true;
    }

    public static async Task<bool> ReviewAsync(NafasDbContext db, int therapistId, int requestId, string decision)
    {
        if (decision is not ("Accepted" or "Declined")) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await TherapistPricingOperations.LockUserAsync(db, therapistId);
        await db.Database.SqlQuery<int>($"SELECT ConsultationRequestID AS Value FROM dbo.ConsultationRequests WITH (UPDLOCK,HOLDLOCK) WHERE ConsultationRequestID={requestId}").FirstOrDefaultAsync();
        var request = await db.ConsultationRequests.SingleOrDefaultAsync(r => r.ConsultationRequestId == requestId && r.TherapistUserId == therapistId);
        if (request is null || request.RequestStatus != "Pending" ||
            (decision == "Accepted" && !(request.PreferredDateTime > DateTimeOffset.UtcNow)) ||
            await TherapistPricingOperations.ApprovedApplicationAsync(db, therapistId) is null ||
            !await CanProgressAsync(db, request)) return false;
        request.RequestStatus = decision;
        request.UpdatedAt = DateTime.UtcNow;
        db.AuditLogs.Add(new AuditLog { ActorUserId = therapistId, ActionCode = "consultation." + decision.ToLowerInvariant(),
            EntityType = "ConsultationRequest", EntityId = requestId.ToString(), OccurredAt = request.UpdatedAt.Value });
        if (request.RequesterUserId != therapistId && await db.Users.AnyAsync(u => u.UserId == request.RequesterUserId && u.AccountStatus == "Active"))
            Notify(db, request.RequesterUserId, requestId, request.UpdatedAt.Value, "consultation.therapist.updated");
        if (request.FamilyConnectionId is not null && request.PersonalUserId is int personal &&
            await ActiveRoleAsync(db, personal, "Personal User"))
            Notify(db, personal, requestId, request.UpdatedAt.Value, "consultation.therapist.updated");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return true;
    }

    public static async Task<ConsultationPage> UserPageAsync(NafasDbContext db, int actorId, string role, string? feedback)
    {
        var directory = await TherapistPricingOperations.DirectoryAsync(db, role == "Family Member" ? "Family" : "Individual");
        if (role == "Family Member")
        {
            var individual = await TherapistPricingOperations.DirectoryAsync(db, "Individual");
            directory = directory.Select(t => {
                var other = individual.SingleOrDefault(i => i.TherapistId == t.TherapistId);
                return new DirectoryTherapist { TherapistId = t.TherapistId, Name = t.Name, Title = t.Title,
                    Specialization = t.Specialization, Biography = t.Biography, Languages = t.Languages,
                    Formats = t.Formats, OffersInPerson = t.OffersInPerson, Availability = t.Availability, BookingEligible = t.Availability == "Available" &&
                        (t.BookingEligible || other?.BookingEligible == true), Prices = t.Prices.Concat(other?.Prices ?? []).ToList() };
            }).ToList();
        }
        List<FamilyConsultationConnectionOption> connections = [];
        if (role == "Family Member")
        {
            var candidates = await db.FamilyConnections.AsNoTracking()
                .Where(c => c.FamilyUserId == actorId && c.IsActive && c.ConnectionStatus == "Accepted" &&
                    c.PersonalUser.AccountStatus == "Active" && c.PersonalUser.Role.RoleName == "Personal User")
                .Select(c => new { c.ConnectionId, c.PersonalUserId, c.PersonalUser.DisplayName }).ToListAsync();
            foreach (var c in candidates)
                if (await CurrentPermissionAsync(db, c.ConnectionId, actorId, c.PersonalUserId) is not null)
                    connections.Add(new FamilyConsultationConnectionOption { ConnectionId = c.ConnectionId, PersonalDisplayName = c.DisplayName });
        }
        var rows = await RowsAsync(db, actorId, role);
        var sessionCandidates = await db.TherapistSessions.AsNoTracking().Where(s =>
            (role == "Personal User" && (s.ConsultationRequest.PersonalUserId == actorId ||
                (s.ConsultationRequest.PersonalUserId == null && s.ConsultationRequest.RequesterUserId == actorId))) ||
            (role == "Family Member" && s.ConsultationRequest.RequesterUserId == actorId &&
                s.ConsultationRequest.FamilyConnectionId == null))
            .OrderByDescending(s => s.SessionStartAt)
            .Select(s => new { Session = s, Request = s.ConsultationRequest,
                Therapist = s.ConsultationRequest.TherapistUser.DisplayName,
                Beneficiary = s.ConsultationRequest.PersonalUser == null ? s.ConsultationRequest.RequesterUser.DisplayName : s.ConsultationRequest.PersonalUser.DisplayName }).ToListAsync();
        List<SessionRow> sessions = [];
        foreach (var item in sessionCandidates)
        {
            if (item.Request.FamilyConnectionId is not null && !await CanProgressAsync(db, item.Request)) continue;
            var requestDisplay = rows.FirstOrDefault(r => r.Id == item.Session.ConsultationRequestId);
            sessions.Add(new SessionRow { Id = item.Session.TherapistSessionId, RequestId = item.Session.ConsultationRequestId,
                Therapist = item.Therapist, Beneficiary = item.Beneficiary, Start = item.Session.SessionStartAt,
                End = item.Session.SessionEndAt, Status = item.Session.SessionStatus,
                CanViewPaymentStatus = requestDisplay?.CanViewPaymentStatus == true, PaymentStatus = requestDisplay?.PaymentStatus });
        }
        return new ConsultationPage { Directory = directory, Connections = connections, Requests = rows, Sessions = sessions, Feedback = feedback };
    }

    public static async Task<List<ConsultationRow>> RowsAsync(NafasDbContext db, int actorId, string role)
    {
        var query = db.ConsultationRequests.AsNoTracking();
        query = role switch {
            "Personal User" => query.Where(r => r.RequesterUserId == actorId || (r.PersonalUserId == actorId && r.FamilyConnectionId != null)),
            "Family Member" => query.Where(r => r.RequesterUserId == actorId),
            "Therapist" => query.Where(r => r.TherapistUserId == actorId),
            "Admin" => query,
            _ => query.Where(r => false)
        };
        var records = await query.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.ConsultationRequestId)
            .Select(r => new { Request = r, Requester = r.RequesterUser.DisplayName,
                Beneficiary = r.PersonalUser == null ? r.RequesterUser.DisplayName : r.PersonalUser.DisplayName,
                Therapist = r.TherapistUser.DisplayName,
                PaymentStatus = (role == "Personal User" || role == "Family Member") && r.RequesterUserId == actorId
                    ? db.Payments.Where(p => p.ConsultationRequestId == r.ConsultationRequestId && p.PayingUserId == actorId)
                        .OrderByDescending(p => p.PaymentId).Select(p => p.Status).FirstOrDefault() : null }).ToListAsync();
        List<ConsultationRow> result = [];
        foreach (var row in records)
        {
            var r = row.Request;
            var consent = await LatestConsentAsync(db, r);
            var progress = (role == "Therapist" || role == "Personal User") && await CanProgressAsync(db, r);
            var consentAvailable = role == "Personal User" && r.PersonalUserId == actorId && r.FamilyConnectionId != null &&
                r.RequestStatus == "Pending" && await StandingPermissionValidAsync(db, r);
            // Do not reveal on-behalf request details to a therapist before the beneficiary authorizes access.
            var reveal = role != "Therapist" || progress;
            if (role == "Family Member" && r.FamilyConnectionId is not null &&
                !await StandingPermissionValidAsync(db, r)) reveal = false;
            result.Add(new ConsultationRow { Id = r.ConsultationRequestId, Requester = reveal ? row.Requester : "",
                Beneficiary = !reveal ? "" : row.Beneficiary, Therapist = row.Therapist,
                Topic = reveal && role != "Admin" && !(role == "Family Member" && r.FamilyConnectionId != null)
                    ? r.Topic ?? "" : "", CreatedAt = r.CreatedAt, DecisionAt = r.UpdatedAt,
                Message = reveal && role == "Therapist" ? r.Message : null, Status = r.RequestStatus,
                Format = reveal ? r.PreferredFormat : null, Preferred = reveal ? r.PreferredDateTime : null,
                Amount = reveal ? r.PriceAmountSnapshot : null, Currency = reveal ? r.PriceCurrencySnapshot : null,
                Duration = reveal ? r.DurationMinutesSnapshot : null, Consent = reveal ? consent : null,
                CanViewPaymentStatus = reveal && (role == "Personal User" || role == "Family Member") && r.RequesterUserId == actorId,
                PaymentStatus = reveal ? row.PaymentStatus : null,
                  CanPay = role is "Personal User" or "Family Member" && r.RequesterUserId == actorId &&
                      r.RequestStatus == "Accepted" && await CanProgressAsync(db, r) &&
                      await AppointmentOperations.CanPreparePaymentAsync(db, r) &&
                      !await db.Payments.AnyAsync(p => p.ConsultationRequestId == r.ConsultationRequestId &&
                          (p.Status == "Pending" || p.Status == "Verified")),
                CanReview = role == "Therapist" && r.RequestStatus == "Pending" && progress,
                RequiresBeneficiaryConsent = r.FamilyConnectionId is not null,
                CanConsent = consentAvailable,
                CanRevoke = role == "Personal User" && r.PersonalUserId == actorId && consent == "Approved" });
        }
        return result;
    }

    public static async Task<CareRecordsPage> CarePageAsync(NafasDbContext db, int actorId, string role)
    {
        var requests = await RowsAsync(db, actorId, role);
        var sessionQuery = db.TherapistSessions.AsNoTracking()
            .Where(s => role == "Admin" || (role == "Therapist" && s.ConsultationRequest.TherapistUserId == actorId));
        var candidates = await sessionQuery
            .OrderByDescending(s => s.SessionStartAt)
            .Select(s => new { Session = s, Request = s.ConsultationRequest,
                Therapist = s.ConsultationRequest.TherapistUser.DisplayName,
                Beneficiary = s.ConsultationRequest.PersonalUser == null ? s.ConsultationRequest.RequesterUser.DisplayName : s.ConsultationRequest.PersonalUser.DisplayName }).ToListAsync();
        List<SessionRow> sessions = [];
        foreach (var item in candidates)
        {
            if (role == "Therapist" && item.Request.FamilyConnectionId is not null && !await CanProgressAsync(db, item.Request)) continue;
            var requestDisplay = requests.FirstOrDefault(r => r.Id == item.Session.ConsultationRequestId);
            sessions.Add(new SessionRow { Id = item.Session.TherapistSessionId, RequestId = item.Session.ConsultationRequestId,
                Therapist = item.Therapist, Beneficiary = item.Beneficiary, Start = item.Session.SessionStartAt,
                End = item.Session.SessionEndAt, Status = item.Session.SessionStatus,
                CanViewPaymentStatus = requestDisplay?.CanViewPaymentStatus == true, PaymentStatus = requestDisplay?.PaymentStatus });
        }
        // Assignment activation is blocked until a separate mutual-care agreement is approved.
        var clients = new List<CareClient>();
        if (role == "Therapist" && await TherapistPricingOperations.ApprovedApplicationAsync(db, actorId) is not null)
        {
            var clientIds = db.TherapistAssignments.AsNoTracking().Where(a => a.TherapistUserId == actorId &&
                a.Status == "Active" && a.EndedAt == null).Select(a => a.PersonalUserId);
            clients = await db.Users.AsNoTracking().Where(u => clientIds.Contains(u.UserId) &&
                u.AccountStatus == "Active" && u.Role.RoleName == "Personal User")
                .Select(u => new CareClient { Id = u.UserId, Name = u.DisplayName }).ToListAsync();
        }
        return new CareRecordsPage { Requests = requests, Sessions = sessions, Clients = clients };
    }
}
