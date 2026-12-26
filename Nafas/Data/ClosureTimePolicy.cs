namespace Nafas.Data;

// Pure time rules. Production callers supply server time; no request or browser
// value can override the authoritative clock.
public static class ClosureTimePolicy
{
    public static bool CanComplete(DateTimeOffset end, DateTimeOffset now) => end <= now;
    public static bool IsClosedMonth(DateOnly month, DateTimeOffset now) =>
        month.Day == 1 && month < new DateOnly(now.UtcDateTime.Year, now.UtcDateTime.Month, 1);
    public static decimal? UserRefundPercentage(DateTimeOffset start, DateTimeOffset now) =>
        start <= now ? null : start - now > TimeSpan.FromHours(24) ? 100m : 50m;
}
