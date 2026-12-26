using System.Data;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public static class FamilyConsultationOperations
{
    private static readonly TimeZoneInfo JordanTimeZone = ResolveJordanTimeZone();
    private static readonly HashSet<string> Topics = new(StringComparer.Ordinal)
    {
        "Supporting a Loved One", "Understanding Depression", "Family Communication",
        "Caregiver Wellbeing", "General Consultation"
    };

    public static async Task<FamilyConsultationsViewModel> BuildFamilyViewAsync(
        NafasDbContext db, int familyUserId, string feedback = "")
    {
        var connections = await db.FamilyConnections.AsNoTracking()
            .Where(item => item.FamilyUserId == familyUserId && item.IsActive &&
                           item.ConnectionStatus == "Accepted" &&
                           item.PersonalUser.AccountStatus == "Active" &&
                           item.PersonalUser.Role.RoleName == "Personal User")
            .Select(item => new
            {
                item.ConnectionId,
                item.PersonalUser.DisplayName,
                Permission = db.FamilyConnectionPermissionHistories.AsNoTracking()
                    .Where(permission => permission.ConnectionId == item.ConnectionId &&
                                         permission.PermissionType == "ConsultationRequests")
                    .OrderByDescending(permission => permission.ChangedAt)
                    .ThenByDescending(permission => permission.PermissionEventId)
                    .Select(permission => new { permission.PermissionEventId, permission.PermissionAction })
                    .FirstOrDefault()
            })
            .ToListAsync();

        var options = connections
            .Where(item => item.Permission?.PermissionAction == "Enabled")
            .Select(item => new FamilyConsultationConnectionOption
            {
                ConnectionId = item.ConnectionId,
                PersonalDisplayName = item.DisplayName
            }).ToList();

        var requestsRaw = await db.ConsultationRequests.AsNoTracking()
            .Where(item => item.RequesterUserId == familyUserId)
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.ConsultationRequestId)
            .Select(item => new
            {
                RequestId = item.ConsultationRequestId,
                PersonalUserId = item.PersonalUserId,
                BeneficiaryName = item.PersonalUserId == null || item.PersonalUserId == familyUserId
                    ? "You"
                    : item.PersonalUser!.DisplayName,
                Topic = item.Topic ?? "Consultation",
                Status = item.RequestStatus,
                Format = item.PreferredFormat,
                PreferredDateTime = item.PreferredDateTime,
                CreatedAtUtc = item.CreatedAt,
                LatestConsentDecision = db.ConsultationRequestConsentHistories.AsNoTracking()
                    .Where(consent => consent.ConsultationRequestId == item.ConsultationRequestId &&
                                      consent.PersonalUserId == item.PersonalUserId)
                    .OrderByDescending(consent => consent.ChangedAt)
                    .ThenByDescending(consent => consent.ConsentEventId)
                    .Select(consent => consent.ConsentDecision)
                    .FirstOrDefault()
            }).ToListAsync();
        var requests = requestsRaw.Select(item => new FamilyConsultationRequestItem
        {
            RequestId = item.RequestId,
            BeneficiaryName = item.BeneficiaryName,
            Topic = item.Topic,
            Status = item.Status,
            Format = item.Format,
            PreferredDateTimeJordan = item.PreferredDateTime.HasValue
                ? TimeZoneInfo.ConvertTime(item.PreferredDateTime.Value, JordanTimeZone).DateTime
                : null,
            CreatedAtUtc = item.CreatedAtUtc,
            LatestConsentDecision = item.LatestConsentDecision,
            RequiresBeneficiaryConsent = item.PersonalUserId is not null && item.PersonalUserId != familyUserId
        }).ToList();

        // NafasDB currently has no approved therapist consultation-price source. Keep request submission closed.
        return new FamilyConsultationsViewModel
        {
            Feedback = feedback,
            RequestSubmissionAvailable = false,
            ApprovedPricingAvailable = false,
            Connections = options,
            Requests = requests
        };
    }

    public static async Task<PersonalConsultationsViewModel> BuildPersonalViewAsync(
        NafasDbContext db, int personalUserId, string feedback = "")
    {
        var requests = await db.ConsultationRequests.AsNoTracking()
            .Where(item => item.PersonalUserId == personalUserId && item.FamilyConnectionId != null)
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.ConsultationRequestId)
            .Select(item => new
            {
                item.ConsultationRequestId,
                item.RequesterUser.DisplayName,
                Topic = item.Topic ?? "Consultation",
                item.RequestStatus,
                item.PreferredFormat,
                PreferredDateTime = item.PreferredDateTime,
                item.CreatedAt,
                Latest = db.ConsultationRequestConsentHistories.AsNoTracking()
                    .Where(consent => consent.ConsultationRequestId == item.ConsultationRequestId &&
                                      consent.PersonalUserId == personalUserId)
                    .OrderByDescending(consent => consent.ChangedAt)
                    .ThenByDescending(consent => consent.ConsentEventId)
                    .Select(consent => new { consent.ConsentDecision, consent.ChangedAt })
                    .FirstOrDefault()
            })
            .ToListAsync();

        var model = new PersonalConsultationsViewModel
        {
            Feedback = feedback,
            Requests = requests.Select(item => new PersonalConsultationConsentItem
            {
                RequestId = item.ConsultationRequestId,
                RequesterName = item.DisplayName,
                Topic = item.Topic,
                Status = item.RequestStatus,
                Format = item.PreferredFormat,
                PreferredDateTimeJordan = item.PreferredDateTime.HasValue
                    ? TimeZoneInfo.ConvertTime(item.PreferredDateTime.Value, JordanTimeZone).DateTime
                    : null,
                CreatedAtUtc = item.CreatedAt,
                LatestConsentDecision = item.Latest?.ConsentDecision,
                ConsentChangedAtUtc = item.Latest?.ChangedAt,
                CanApprove = item.Latest?.ConsentDecision != "Approved" && item.RequestStatus == "Pending",
                CanReject = item.Latest?.ConsentDecision != "Rejected" && item.RequestStatus == "Pending",
                CanRevoke = item.Latest?.ConsentDecision == "Approved" && item.RequestStatus == "Pending"
            }).ToList()
        };
        return model;
    }

    public static bool IsValidRequestInput(FamilyConsultationRequestInputModel model)
    {
        if (!Topics.Contains(model.Topic) || model.Format is not ("Online" or "In person") ||
            model.RequestType is not ("Self" or "OnBehalfOfLovedOne")) return false;
        if (model.RequestType == "Self" && model.ConnectionId is not null) return false;
        if (model.RequestType == "OnBehalfOfLovedOne" && model.ConnectionId is null) return false;
        if (model.PreferredLocalDateTime is null) return false;

        var local = DateTime.SpecifyKind(model.PreferredLocalDateTime.Value, DateTimeKind.Unspecified);
        if (local <= TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, JordanTimeZone)) return false;
        return !JordanTimeZone.IsInvalidTime(local) && !JordanTimeZone.IsAmbiguousTime(local);
    }

    public static async Task<bool> RecordConsentAsync(
        NafasDbContext db, int personalUserId, ConsultationConsentInputModel input)
    {
        if (input.Decision is not ("Approved" or "Rejected" or "Revoked")) return false;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var actor = await db.Users.Include(item => item.Role)
            .SingleOrDefaultAsync(item => item.UserId == personalUserId &&
                                          item.AccountStatus == "Active" &&
                                          item.Role.RoleName == "Personal User");
        if (actor is null) return false;

        var request = await db.ConsultationRequests
            .SingleOrDefaultAsync(item => item.ConsultationRequestId == input.RequestId &&
                                          item.PersonalUserId == personalUserId &&
                                          item.FamilyConnectionId != null &&
                                          item.RequesterUserId != personalUserId);
        if (request is null || request.RequestStatus != "Pending") return false;

        var connection = await db.FamilyConnections.Include(item => item.FamilyUser).ThenInclude(user => user.Role)
            .SingleOrDefaultAsync(item => item.ConnectionId == request.FamilyConnectionId &&
                                          item.FamilyUserId == request.RequesterUserId &&
                                          item.PersonalUserId == personalUserId);
        var current = await db.ConsultationRequestConsentHistories
            .Where(item => item.ConsultationRequestId == request.ConsultationRequestId &&
                           item.PersonalUserId == personalUserId)
            .OrderByDescending(item => item.ChangedAt)
            .ThenByDescending(item => item.ConsentEventId)
            .FirstOrDefaultAsync();

        if (input.Decision == "Revoked" && current?.ConsentDecision != "Approved") return false;

        if (input.Decision == "Approved")
        {
            if (connection is null || !connection.IsActive || connection.ConnectionStatus != "Accepted" ||
                connection.FamilyUser.AccountStatus != "Active" ||
                connection.FamilyUser.Role.RoleName != "Family Member") return false;

            var latestPermission = await db.FamilyConnectionPermissionHistories
                .Where(item => item.ConnectionId == connection.ConnectionId &&
                               item.PermissionType == "ConsultationRequests")
                .OrderByDescending(item => item.ChangedAt)
                .ThenByDescending(item => item.PermissionEventId)
                .FirstOrDefaultAsync();
            if (latestPermission?.PermissionAction != "Enabled" ||
                latestPermission.PermissionEventId != request.FamilyPermissionEventId) return false;

            var therapist = await db.Users.Include(item => item.Role).AsNoTracking()
                .SingleOrDefaultAsync(item => item.UserId == request.TherapistUserId &&
                                              item.AccountStatus == "Active" &&
                                              item.Role.RoleName == "Therapist");
            var latestApplicationId = await db.TherapistApplications.AsNoTracking()
                .Where(item => item.TherapistUserId == request.TherapistUserId)
                .OrderByDescending(item => item.SubmittedAt)
                .ThenByDescending(item => item.ApplicationNumber)
                .Select(item => (int?)item.ApplicationId)
                .FirstOrDefaultAsync();
            var latestApplicationStatus = latestApplicationId is null ? null :
                await db.TherapistApplicationStatusHistories.AsNoTracking()
                    .Where(item => item.ApplicationId == latestApplicationId.Value)
                    .OrderByDescending(item => item.ChangedAt)
                    .ThenByDescending(item => item.ApplicationStatusHistoryId)
                    .Select(item => item.ApplicationStatus)
                    .FirstOrDefaultAsync();
            if (therapist is null || latestApplicationStatus != "Approved") return false;
        }

        if (input.Decision == "Rejected" &&
            (connection is null || connection.FamilyUser.Role.RoleName != "Family Member")) return false;
        if (current?.ConsentDecision == input.Decision) return true;

        var now = DateTime.UtcNow;
        db.ConsultationRequestConsentHistories.Add(new ConsultationRequestConsentHistory
        {
            ConsultationRequestId = request.ConsultationRequestId,
            PersonalUserId = personalUserId,
            ConsentDecision = input.Decision,
            ChangedByUserId = personalUserId,
            ChangedAt = now
        });
        var requesterCanReceive = await db.Users.AsNoTracking().Include(item => item.Role)
            .AnyAsync(item => item.UserId == request.RequesterUserId && item.AccountStatus == "Active" &&
                              item.Role.RoleName == "Family Member");
        if (requesterCanReceive)
        {
            db.Notifications.Add(NotificationOperations.CreateConsultationUpdateNotification(
                request.RequesterUserId, request.ConsultationRequestId, now));
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    private static TimeZoneInfo ResolveJordanTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Jordan Standard Time"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman"); }
    }
}
