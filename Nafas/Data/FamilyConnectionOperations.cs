using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Nafas.Models;

namespace Nafas.Data;

/// <summary>Shared database workflow for Personal and Family connection requests.</summary>
public static class FamilyConnectionOperations
{
    public static async Task<bool> CreateRequestAsync(NafasDbContext db, int senderId, string? email)
    {
        var normalizedEmail = email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalizedEmail) || normalizedEmail.Length > 254 ||
            !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(normalizedEmail))
            return false;

        var recipientId = await db.Users.AsNoTracking().Where(u => u.Email == normalizedEmail).Select(u => (int?)u.UserId).SingleOrDefaultAsync();
        if (recipientId is null || recipientId == senderId) return false;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            // Lock both participants in a stable order before checking active requests.
            foreach (var id in new[] { senderId, recipientId.Value }.Order())
                await db.Database.SqlQuery<int>($"SELECT UserID AS Value FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE UserID={id}").SingleOrDefaultAsync();
            var sender = await db.Users.Include(user => user.Role)
                .SingleOrDefaultAsync(user => user.UserId == senderId && user.AccountStatus == "Active");
            if (sender?.Role.RoleName is not ("Personal User" or "Family Member")) return false;

            var recipient = await db.Users.Include(user => user.Role)
                .SingleOrDefaultAsync(user => user.Email == normalizedEmail && user.AccountStatus == "Active");
            if (recipient is null || recipient.UserId != recipientId || recipient.UserId == senderId) return false;

            var isPersonalSender = sender.Role.RoleName == "Personal User";
            var expectedRecipientRole = isPersonalSender ? "Family Member" : "Personal User";
            if (recipient.Role.RoleName != expectedRecipientRole) return false;

            var familyId = isPersonalSender ? recipient.UserId : sender.UserId;
            var personalId = isPersonalSender ? sender.UserId : recipient.UserId;
            var now = DateTime.UtcNow;

            if (await db.FamilyConnections.AnyAsync(connection => connection.IsActive &&
                    connection.FamilyUserId == familyId && connection.PersonalUserId == personalId))
                return false;

            var requestCount = await db.FamilyConnections.CountAsync(connection =>
                connection.RequestedByUserId == senderId && connection.RequestedAt >= now.AddHours(-24));
            if (requestCount >= 5) return false;

            if (await db.FamilyConnections.AnyAsync(connection =>
                    connection.FamilyUserId == familyId && connection.PersonalUserId == personalId &&
                    connection.ConnectionStatus == "Rejected" && connection.RespondedAt >= now.AddDays(-7) &&
                    connection.RespondedAt <= now))
                return false;

            var connection = new FamilyConnection
            {
                FamilyUserId = familyId,
                PersonalUserId = personalId,
                RequestedByUserId = senderId,
                ConnectionStatus = "Pending",
                RequestedAt = now,
                IsActive = true
            };
            db.FamilyConnections.Add(connection);
            await db.SaveChangesAsync();

            db.Notifications.Add(new Notification
            {
                RecipientUserId = recipient.UserId,
                NotificationType = "ConnectionRequest",
                ResourceKey = "connection.request.created",
                ConnectionId = connection.ConnectionId,
                CreatedAt = now
            });
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 or 1205 })
        {
            // The filtered unique index is the final protection against a concurrent active duplicate.
            return false;
        }
        catch (SqlException exception) when (exception.Number == 1205)
        {
            // A deadlock victim is a safe failed request; no partial work survives the transaction.
            return false;
        }
    }

    public static async Task<bool> TransitionAsync(NafasDbContext db, int actorId, int connectionId, string? action)
    {
        if (action is not ("accept" or "reject" or "cancel" or "revoke")) return false;

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var actor = await db.Users.Include(user => user.Role)
            .SingleOrDefaultAsync(user => user.UserId == actorId && user.AccountStatus == "Active");
        if (actor?.Role.RoleName is not ("Personal User" or "Family Member")) return false;

        var connection = await db.FamilyConnections
            .SingleOrDefaultAsync(item => item.ConnectionId == connectionId);
        if (connection is null || (connection.FamilyUserId != actorId && connection.PersonalUserId != actorId))
            return false;

        var expectedRole = connection.FamilyUserId == actorId ? "Family Member" : "Personal User";
        if (!string.Equals(actor.Role.RoleName, expectedRole, StringComparison.Ordinal)) return false;

        var isReceiver = connection.RequestedByUserId != actorId;
        var now = DateTime.UtcNow;
        switch (action)
        {
            case "accept" when connection.ConnectionStatus == "Pending" && isReceiver:
                connection.ConnectionStatus = "Accepted";
                connection.RespondedByUserId = actorId;
                connection.RespondedAt = now;
                connection.IsActive = true;
                break;
            case "reject" when connection.ConnectionStatus == "Pending" && isReceiver:
                connection.ConnectionStatus = "Rejected";
                connection.RespondedByUserId = actorId;
                connection.RespondedAt = now;
                connection.IsActive = false;
                break;
            case "cancel" when connection.ConnectionStatus == "Pending" && !isReceiver:
                connection.ConnectionStatus = "Cancelled";
                connection.EndedByUserId = actorId;
                connection.EndedAt = now;
                connection.IsActive = false;
                break;
            case "revoke" when connection.ConnectionStatus == "Accepted":
                connection.ConnectionStatus = "Revoked";
                connection.EndedByUserId = actorId;
                connection.EndedAt = now;
                connection.IsActive = false;
                break;
            default:
                return false;
        }

        var otherUserId = actorId == connection.FamilyUserId ? connection.PersonalUserId : connection.FamilyUserId;
        db.Notifications.Add(new Notification
        {
            RecipientUserId = otherUserId,
            NotificationType = "ConnectionDecision",
            ResourceKey = $"connection.decision.{action}",
            ConnectionId = connection.ConnectionId,
            CreatedAt = now
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    public static async Task<FamilyConnectionManagementViewModel> BuildViewModelAsync(
        NafasDbContext db, int currentUserId, string? feedback)
    {
        var rows = await db.FamilyConnections.AsNoTracking()
            .Where(connection => connection.FamilyUserId == currentUserId || connection.PersonalUserId == currentUserId)
            .OrderByDescending(connection => connection.RequestedAt)
            .Select(connection => new
            {
                connection.ConnectionId,
                connection.FamilyUserId,
                connection.PersonalUserId,
                connection.RequestedByUserId,
                connection.ConnectionStatus,
                connection.RequestedAt,
                OtherUserName = connection.FamilyUserId == currentUserId
                    ? connection.PersonalUser.DisplayName
                    : connection.FamilyUser.DisplayName,
                OtherUserEmail = connection.FamilyUserId == currentUserId
                    ? connection.PersonalUser.Email
                    : connection.FamilyUser.Email
            })
            .ToListAsync();

        var items = rows.Select(connection =>
        {
            var isIncoming = connection.ConnectionStatus == "Pending" && connection.RequestedByUserId != currentUserId;
            var isOutgoing = connection.ConnectionStatus == "Pending" && connection.RequestedByUserId == currentUserId;
            return new FamilyConnectionListItemViewModel
            {
                ConnectionId = connection.ConnectionId,
                // Do not disclose a recipient's registered identity before they accept.
                OtherUserName = isOutgoing ? "Request sent" : connection.OtherUserName,
                OtherUserEmail = isOutgoing ? string.Empty : connection.OtherUserEmail,
                Status = connection.ConnectionStatus,
                RequestedAt = connection.RequestedAt,
                IsIncoming = isIncoming,
                IsOutgoing = isOutgoing
            };
        }).ToList();

        return new FamilyConnectionManagementViewModel
        {
            Feedback = feedback ?? string.Empty,
            Incoming = items.Where(item => item.IsIncoming).ToList(),
            Outgoing = items.Where(item => item.IsOutgoing).ToList(),
            Accepted = items.Where(item => item.Status == "Accepted").ToList(),
            History = items.Where(item => item.Status is "Rejected" or "Cancelled" or "Revoked").ToList()
        };
    }
}
