using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Nafas.Models;

namespace Nafas.Data;

/// <summary>Database-backed, preset-only Family support messages and recipient interactions.</summary>
public static class FamilySupportMessageOperations
{
    public const int DailyLimit = 3;

    private static readonly IReadOnlyList<SupportMessagePresetViewModel> ApprovedPresets =
    [
        new() { Code = "HereForYou", EnglishText = "I'm here for you." },
        new() { Code = "TakeYourTime", EnglishText = "Take your time. There's no rush." },
        new() { Code = "ThinkingOfYou", EnglishText = "Thinking of you today." },
        new() { Code = "NotAlone", EnglishText = "You're not alone." },
        new() { Code = "ProudOfYou", EnglishText = "I'm proud of you." },
        new() { Code = "OneStepAtATime", EnglishText = "One step at a time." }
    ];

    private static readonly HashSet<string> ApprovedCodes =
        ApprovedPresets.Select(item => item.Code).ToHashSet(StringComparer.Ordinal);

    public static IReadOnlyList<SupportMessagePresetViewModel> Presets => ApprovedPresets;

    public static async Task AttachFamilyUsageAsync(
        NafasDbContext db, int familyUserId, FamilyConnectionManagementViewModel model)
    {
        var available = model.PermissionConnections
            .Where(connection => connection.IsAvailable &&
                connection.Permissions.Any(permission => permission.Code == "SupportMessages" && permission.IsEnabled))
            .ToList();
        if (available.Count == 0) return;

        var ids = available.Select(item => item.ConnectionId).ToArray();
        var now = DateTime.UtcNow;
        var start = now.Date;
        var tomorrow = start.AddDays(1);
        var counts = await db.FamilySupportMessages.AsNoTracking()
            .Where(item => ids.Contains(item.ConnectionId) && item.SentAt >= start && item.SentAt < tomorrow)
            .GroupBy(item => item.ConnectionId)
            .Select(group => new { ConnectionId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.ConnectionId, item => item.Count);

        foreach (var connection in available)
        {
            var used = counts.GetValueOrDefault(connection.ConnectionId);
            connection.CanSendSupportMessage = used < DailyLimit;
            connection.SupportMessagesRemainingToday = Math.Max(0, DailyLimit - used);
            connection.SupportMessagePresets = Presets;
        }
    }

    public static async Task<FamilySupportMessageSendResult> SendAsync(
        NafasDbContext db, int familyUserId, int connectionId, string? messageCode)
    {
        if (string.IsNullOrWhiteSpace(messageCode) || !ApprovedCodes.Contains(messageCode))
            return FamilySupportMessageSendResult.InvalidMessage;

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var family = await db.Users.Include(item => item.Role)
                .SingleOrDefaultAsync(item => item.UserId == familyUserId && item.AccountStatus == "Active");
            if (family?.Role.RoleName != "Family Member")
                return await RollbackAsync(transaction, FamilySupportMessageSendResult.NotAllowed);

            var connection = await db.FamilyConnections
                .FromSqlInterpolated($"SELECT * FROM dbo.FamilyConnections WITH (UPDLOCK, HOLDLOCK) WHERE ConnectionID = {connectionId} AND FamilyUserID = {familyUserId}")
                .SingleOrDefaultAsync();
            if (connection is null || !connection.IsActive || connection.ConnectionStatus != "Accepted")
                return await RollbackAsync(transaction, FamilySupportMessageSendResult.NotAllowed);

            var personal = await db.Users.Include(item => item.Role)
                .SingleOrDefaultAsync(item => item.UserId == connection.PersonalUserId && item.AccountStatus == "Active");
            if (personal?.Role.RoleName != "Personal User" ||
                !await FamilyPermissionOperations.CanAccessAsync(db, familyUserId, connectionId, "SupportMessages"))
                return await RollbackAsync(transaction, FamilySupportMessageSendResult.NotAllowed);

            var now = DateTime.UtcNow;
            var dayStartUtc = now.Date;
            var nextDayUtc = dayStartUtc.AddDays(1);
            var sentToday = await db.FamilySupportMessages.CountAsync(item =>
                item.ConnectionId == connectionId && item.SentAt >= dayStartUtc && item.SentAt < nextDayUtc);
            if (sentToday >= DailyLimit)
                return await RollbackAsync(transaction, FamilySupportMessageSendResult.DailyLimitReached);

            var message = new FamilySupportMessage
            {
                ConnectionId = connectionId,
                SenderUserId = familyUserId,
                RecipientUserId = personal.UserId,
                MessageCode = messageCode,
                SentAt = now
            };
            db.FamilySupportMessages.Add(message);
            await db.SaveChangesAsync();

            db.Notifications.Add(NotificationOperations.CreateSupportMessageNotification(
                personal.UserId, message.FamilySupportMessageId, appreciation: false, now));
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return FamilySupportMessageSendResult.Sent;
        }
        catch (SqlException exception) when (exception.Number == 1205)
        {
            await transaction.RollbackAsync();
            return FamilySupportMessageSendResult.TemporarilyUnavailable;
        }
        catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 1205 })
        {
            await transaction.RollbackAsync();
            return FamilySupportMessageSendResult.TemporarilyUnavailable;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public static async Task<IReadOnlyList<SupportMessageItemViewModel>> GetReceivedAsync(
        NafasDbContext db, int personalUserId)
    {
        var user = await db.Users.AsNoTracking().Include(item => item.Role)
            .SingleOrDefaultAsync(item => item.UserId == personalUserId && item.AccountStatus == "Active");
        if (user?.Role.RoleName != "Personal User") return [];

        var messages = await (from item in db.FamilySupportMessages.AsNoTracking()
            join sender in db.Users.AsNoTracking() on item.SenderUserId equals sender.UserId
            where item.RecipientUserId == personalUserId
            orderby item.SentAt descending, item.FamilySupportMessageId descending
            select new
            {
                item.FamilySupportMessageId,
                item.ConnectionId,
                item.SenderUserId,
                SenderDisplayName = sender.DisplayName,
                item.MessageCode,
                item.SentAt,
                item.ReadAt,
                item.DismissedAt,
                item.AppreciatedAt
            })
            .ToListAsync();
        var activePermission = new Dictionary<int, bool>();
        foreach (var connectionId in messages.Select(item => item.ConnectionId).Distinct())
        {
            var connection = await db.FamilyConnections.AsNoTracking()
                .SingleOrDefaultAsync(item => item.ConnectionId == connectionId && item.PersonalUserId == personalUserId);
            activePermission[connectionId] = connection is not null &&
                await FamilyPermissionOperations.CanAccessAsync(db, connection.FamilyUserId, connectionId, "SupportMessages");
        }

        var textByCode = ApprovedPresets.ToDictionary(item => item.Code, item => item.EnglishText, StringComparer.Ordinal);
        return messages.Select(item => new SupportMessageItemViewModel
        {
            MessageId = item.FamilySupportMessageId,
            SenderDisplayName = item.SenderDisplayName,
            EnglishText = textByCode[item.MessageCode],
            SentAtUtc = item.SentAt,
            IsRead = item.ReadAt is not null,
            IsDismissed = item.DismissedAt is not null,
            IsAppreciated = item.AppreciatedAt is not null,
            CanAppreciate = item.AppreciatedAt is null && activePermission.GetValueOrDefault(item.ConnectionId)
        }).ToList();
    }

    public static async Task<PersonalSupportMessageActionResult> UpdateReceivedAsync(
        NafasDbContext db, int personalUserId, long messageId, string? action)
    {
        if (action is not ("read" or "dismiss" or "appreciate"))
            return PersonalSupportMessageActionResult.InvalidAction;

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var personal = await db.Users.Include(item => item.Role)
                .SingleOrDefaultAsync(item => item.UserId == personalUserId && item.AccountStatus == "Active");
            if (personal?.Role.RoleName != "Personal User")
                return await RollbackAsync(transaction, PersonalSupportMessageActionResult.NotAllowed);

            var message = await db.FamilySupportMessages
                .FromSqlInterpolated($"SELECT * FROM dbo.FamilySupportMessages WITH (UPDLOCK, HOLDLOCK) WHERE FamilySupportMessageID = {messageId} AND RecipientUserID = {personalUserId}")
                .SingleOrDefaultAsync();
            if (message is null)
                return await RollbackAsync(transaction, PersonalSupportMessageActionResult.NotAllowed);

            var now = DateTime.UtcNow;
            switch (action)
            {
                case "read" when message.ReadAt is null:
                    message.ReadAt = now;
                    break;
                case "dismiss" when message.DismissedAt is null:
                    message.DismissedAt = now;
                    break;
                case "appreciate" when message.AppreciatedAt is null:
                    var connection = await db.FamilyConnections.AsNoTracking()
                        .SingleOrDefaultAsync(item => item.ConnectionId == message.ConnectionId &&
                            item.FamilyUserId == message.SenderUserId && item.PersonalUserId == personalUserId);
                    if (connection is null || !await FamilyPermissionOperations.CanAccessAsync(
                            db, message.SenderUserId, message.ConnectionId, "SupportMessages", now))
                        return await RollbackAsync(transaction, PersonalSupportMessageActionResult.NotAllowed);
                    message.AppreciatedAt = now;
                    db.Notifications.Add(NotificationOperations.CreateSupportMessageNotification(
                        message.SenderUserId, message.FamilySupportMessageId, appreciation: true, now));
                    break;
                default:
                    await transaction.CommitAsync();
                    return PersonalSupportMessageActionResult.Unchanged;
            }

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return PersonalSupportMessageActionResult.Changed;
        }
        catch (SqlException exception) when (exception.Number == 1205)
        {
            await transaction.RollbackAsync();
            return PersonalSupportMessageActionResult.NotAllowed;
        }
        catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 1205 })
        {
            await transaction.RollbackAsync();
            return PersonalSupportMessageActionResult.NotAllowed;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static async Task<T> RollbackAsync<T>(IDbContextTransaction transaction, T result)
    {
        await transaction.RollbackAsync();
        return result;
    }
}
