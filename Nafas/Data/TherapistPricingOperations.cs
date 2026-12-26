using System.Data;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public static class TherapistPricingOperations
{
    public static bool SupportedService(string? service) => service is "Individual" or "Family";

    public static async Task<TherapistApplication?> ApprovedApplicationAsync(NafasDbContext db, int id)
    {
        if (!await db.Users.AsNoTracking().AnyAsync(u => u.UserId == id && u.AccountStatus == "Active" && u.Role.RoleName == "Therapist"))
            return null;
        var app = await db.TherapistApplications.AsNoTracking().Where(a => a.TherapistUserId == id)
            .OrderByDescending(a => a.ApplicationNumber).ThenByDescending(a => a.SubmittedAt).ThenByDescending(a => a.ApplicationId)
            .FirstOrDefaultAsync();
        if (app is null) return null;
        var status = await db.TherapistApplicationStatusHistories.AsNoTracking().Where(h => h.ApplicationId == app.ApplicationId)
            .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.ApplicationStatusHistoryId)
            .Select(h => h.ApplicationStatus).FirstOrDefaultAsync();
        return status == "Approved" ? app : null;
    }

    public static async Task<List<PriceItem>> PricesAsync(NafasDbContext db, int therapistId)
    {
        var proposals = await db.TherapistPriceProposals.AsNoTracking().Where(p => p.TherapistUserId == therapistId)
            .OrderByDescending(p => p.SubmittedAt).ThenByDescending(p => p.PriceProposalId).ToListAsync();
        var ids = proposals.Select(p => p.PriceProposalId).ToList();
        var reviews = await db.TherapistPriceReviewHistories.AsNoTracking().Where(r => ids.Contains(r.PriceProposalId))
            .OrderByDescending(r => r.PriceReviewId).ToListAsync();
        // The newest approval or withdrawal controls the service. A withdrawal never revives an older price.
        var effective = reviews.Where(r => r.Decision == "Approved" || r.Decision == "Withdrawn")
            .GroupBy(r => proposals.First(p => p.PriceProposalId == r.PriceProposalId).ServiceType)
            .Select(g => g.First()).Where(r => r.Decision == "Approved").Select(r => r.PriceReviewId).ToHashSet();
        return proposals.Select(p =>
        {
            var review = reviews.FirstOrDefault(r => r.PriceProposalId == p.PriceProposalId);
            return new PriceItem { ProposalId = p.PriceProposalId, ReviewId = review?.PriceReviewId,
                ServiceType = p.ServiceType, Amount = p.Amount, Currency = p.Currency, Duration = p.DurationMinutes,
                SubmittedAt = p.SubmittedAt, Decision = review?.Decision ?? "Pending", Notes = review?.ReviewNotes,
                ReviewedAt = review?.ReviewedAt, History = reviews.Where(r => r.PriceProposalId == p.PriceProposalId).Select(r => new PriceDecisionItem(r.Decision, r.ReviewNotes, r.ReviewedAt)).ToList(), IsEffective = review is not null && effective.Contains(review.PriceReviewId) };
        }).ToList();
    }

    internal static Task<int> LockUserAsync(NafasDbContext db, int id) =>
        db.Database.SqlQuery<int>($"SELECT UserID AS Value FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE UserID = {id}").FirstOrDefaultAsync();

    public static async Task<string?> SubmitAsync(NafasDbContext db, int id, PriceProposalInput input)
    {
        if (!SupportedService(input.ServiceType) || input.Currency != "JOD" || input.Amount <= 0 ||
            input.Amount > 99999999.999m || decimal.Round(input.Amount, 3) != input.Amount || input.DurationMinutes <= 0)
            return "Invalid price proposal.";
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await LockUserAsync(db, id) == 0 || await ApprovedApplicationAsync(db, id) is null)
            return "Therapist approval is required.";
        var prices = await PricesAsync(db, id);
        if (prices.Any(p => p.ServiceType == input.ServiceType && p.Decision == "Pending"))
            return "A proposal for this service is already pending.";
        var now = await db.Database.SqlQuery<DateTime>($"SELECT SYSUTCDATETIME() AS Value").SingleAsync();
        db.TherapistPriceProposals.Add(new TherapistPriceProposal { TherapistUserId = id, ServiceType = input.ServiceType,
            Amount = input.Amount, Currency = "JOD", DurationMinutes = input.DurationMinutes, SubmittedAt = now });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return null;
    }

    public static Task<bool> CanPriceAdminAsync(NafasDbContext db, int id) =>
        db.Users.AsNoTracking().AnyAsync(u => u.UserId == id && u.AccountStatus == "Active" && u.Role.RoleName == "Admin" &&
            u.AdminPermissionAssignmentAdminUsers.Any(a => a.RevokedAt == null && a.Permission.PermissionCode == "pricing.manage"));

    public static async Task<string?> ReviewAsync(NafasDbContext db, int adminId, PriceReviewInput input)
    {
        var notes = input.Notes?.Trim();
        if (input.Decision is not ("Approved" or "Rejected" or "NeedsChanges" or "Withdrawn") ||
            notes?.Length > 1000 || (input.Decision != "Approved" && string.IsNullOrWhiteSpace(notes)))
            return "A valid decision and, where required, a reason are needed.";
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (!await CanPriceAdminAsync(db, adminId)) return "Not authorized.";
        var proposal = await db.TherapistPriceProposals.AsNoTracking().SingleOrDefaultAsync(p => p.PriceProposalId == input.ProposalId);
        if (proposal is null || !SupportedService(proposal.ServiceType) || proposal.TherapistUserId == adminId)
            return "Proposal unavailable.";
        if (await LockUserAsync(db, proposal.TherapistUserId) == 0) return "Therapist unavailable.";
        var item = (await PricesAsync(db, proposal.TherapistUserId)).Single(p => p.ProposalId == proposal.PriceProposalId);
        if (input.Decision == "Withdrawn" ? !item.IsEffective : item.Decision != "Pending")
            return "This decision is no longer available.";
        if (input.Decision == "Approved" && await ApprovedApplicationAsync(db, proposal.TherapistUserId) is null)
            return "Therapist is not currently approved.";
        var now = await db.Database.SqlQuery<DateTime>($"SELECT SYSUTCDATETIME() AS Value").SingleAsync();
        db.TherapistPriceReviewHistories.Add(new TherapistPriceReviewHistory { PriceProposalId = proposal.PriceProposalId,
            Decision = input.Decision, ReviewedByAdminUserId = adminId, ReviewNotes = notes, ReviewedAt = now });
        db.AuditLogs.Add(new AuditLog { ActorUserId = adminId, ActionCode = "therapist.price." + input.Decision.ToLowerInvariant(),
            EntityType = "TherapistPriceProposal", EntityId = proposal.PriceProposalId.ToString(), OccurredAt = now });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return null;
    }

    public static async Task<List<DirectoryTherapist>> DirectoryAsync(NafasDbContext db, string service)
    {
        if (!SupportedService(service)) return [];
        var ids = await db.TherapistProfiles.AsNoTracking().Where(p => p.IsDirectoryListed &&
            p.TherapistUser.AccountStatus == "Active" && p.TherapistUser.Role.RoleName == "Therapist")
            .Select(p => p.TherapistUserId).ToListAsync();
        List<DirectoryTherapist> result = [];
        foreach (var id in ids)
        {
            var app = await ApprovedApplicationAsync(db, id);
            if (app is null) continue;
            var profile = await db.TherapistProfiles.AsNoTracking().SingleAsync(p => p.TherapistUserId == id);
            var name = await db.Users.AsNoTracking().Where(u => u.UserId == id).Select(u => u.DisplayName).SingleAsync();
            var prices = (await PricesAsync(db, id)).Where(p => p.IsEffective && p.ServiceType == service).ToList();
            var windows = profile.AvailabilityStatus == "Available"
                ? await db.TherapistAvailabilityWindows.AsNoTracking()
                    .Where(w => w.TherapistUserId == id && w.EndsAt > DateTimeOffset.UtcNow)
                    .OrderBy(w => w.StartsAt).Take(3)
                    .Select(w => new DirectoryAvailabilityWindow(w.StartsAt, w.EndsAt)).ToListAsync()
                : [];
            result.Add(new DirectoryTherapist { TherapistId = id, Name = name, Title = app.ProfessionalTitle, Specialization = app.Specialization,
                Biography = app.Biography, Languages = app.Languages, Formats = app.ConsultationFormats,
                OffersInPerson = app.ConsultationFormats is "In person" or "Online and in person" && !string.IsNullOrWhiteSpace(app.ClinicLocation),
                Availability = profile.AvailabilityStatus, AvailabilityWindows = windows, Prices = prices, BookingEligible = profile.AvailabilityStatus == "Available" && prices.Count > 0 && (app.ConsultationFormats is "Online" or "Online and in person" || (app.ConsultationFormats == "In person" && !string.IsNullOrWhiteSpace(app.ClinicLocation))) });
        }
        return result;
    }
}

