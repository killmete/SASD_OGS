// Domain Layer (business rule): the Steam-style refund rule as one pure method (used by UC-03, UC-04, UC-05).
namespace GameStore.DomainLayer.Services;

/// <summary>Result of the refund rule. RejectReason is null when the refund is allowed.</summary>
public record RefundDecision(bool IsAllowed, string? RejectReason);

/// <summary>
/// Refund is allowed when the game was bought at most 14 days ago AND played less than 120 minutes.
/// Pure (no database, no clock): the caller passes "now" from TimeProvider, so tests can use any time.
/// </summary>
public static class RefundRule
{
    /// <summary>Refund window: now - purchasedAt must be at most this many days.</summary>
    public const int RefundWindowDays = 14;

    /// <summary>Playtime must be strictly less than this many minutes.</summary>
    public const int PlaytimeLimitMinutes = 120;

    /// <summary>Last moment a refund is still allowed (purchasedAt + 14 days).</summary>
    public static DateTime Deadline(DateTime purchasedAt) => purchasedAt.AddDays(RefundWindowDays);

    /// <summary>Checks both conditions; the time condition is checked first.</summary>
    public static RefundDecision Check(DateTime purchasedAt, DateTime now, int playtimeMinutes)
    {
        if (now > Deadline(purchasedAt))
        {
            // Ceiling: 14 days and 1 hour is already "15 days ago", so the message never says "14 days (limit 14)".
            int daysAgo = (int)Math.Ceiling((now - purchasedAt).TotalDays);
            return new RefundDecision(false, $"Bought {daysAgo} days ago (limit {RefundWindowDays} days)");
        }
        if (playtimeMinutes >= PlaytimeLimitMinutes)
        {
            return new RefundDecision(false, $"Played {playtimeMinutes} minutes (must be < {PlaytimeLimitMinutes})");
        }
        return new RefundDecision(true, null);
    }
}
