using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace Nafas.Data;

public static class TherapistDemoSessions
{
    public const string RecoveryAction = "demo.admin.credentials.recovered";
    public const string EpochClaim = "nafas:therapist-demo-session-epoch";

    public static async Task<long> GetEpochAsync(NafasDbContext db, CancellationToken cancellationToken = default) =>
        await db.AuditLogs.AsNoTracking().Where(a => a.ActionCode == RecoveryAction)
            .Select(a => (long?)a.AuditLogId).MaxAsync(cancellationToken) ?? 0;

    public static string Format(long epoch) => epoch.ToString(CultureInfo.InvariantCulture);

    public static bool Matches(string? claim, long epoch) =>
        string.Equals(claim, Format(epoch), StringComparison.Ordinal);
}
