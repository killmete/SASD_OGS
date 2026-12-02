// Tests layer: pure unit tests (no database) for the refund rule boundaries used by UC-03, UC-04, UC-05.
using GameStore.DomainLayer.Services;

namespace GameStore.Tests;

public class RefundRuleTests
{
    private static readonly DateTime Bought = new(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Allowed_at_14_days_minus_1_minute()
    {
        var decision = RefundRule.Check(Bought, Bought.AddDays(14).AddMinutes(-1), 0);

        Assert.True(decision.IsAllowed);
        Assert.Null(decision.RejectReason);
    }

    [Fact]
    public void Allowed_at_exactly_14_days()
    {
        var decision = RefundRule.Check(Bought, Bought.AddDays(14), 0);

        Assert.True(decision.IsAllowed);
    }

    [Fact]
    public void Rejected_at_14_days_plus_1_minute()
    {
        var decision = RefundRule.Check(Bought, Bought.AddDays(14).AddMinutes(1), 0);

        Assert.False(decision.IsAllowed);
        Assert.Equal("Bought 15 days ago (limit 14 days)", decision.RejectReason);
    }

    [Fact]
    public void Allowed_at_119_minutes_played()
    {
        var decision = RefundRule.Check(Bought, Bought.AddDays(1), 119);

        Assert.True(decision.IsAllowed);
        Assert.Null(decision.RejectReason);
    }

    [Fact]
    public void Rejected_at_120_minutes_played()
    {
        var decision = RefundRule.Check(Bought, Bought.AddDays(1), 120);

        Assert.False(decision.IsAllowed);
        Assert.Equal("Played 120 minutes (must be < 120)", decision.RejectReason);
    }

    [Fact]
    public void Rejected_at_more_than_120_minutes_played()
    {
        var decision = RefundRule.Check(Bought, Bought.AddDays(1), 500);

        Assert.False(decision.IsAllowed);
        Assert.Equal("Played 500 minutes (must be < 120)", decision.RejectReason);
    }

    [Fact]
    public void Too_late_reason_is_reported_first_when_both_conditions_fail()
    {
        var decision = RefundRule.Check(Bought, Bought.AddDays(20), 300);

        Assert.False(decision.IsAllowed);
        Assert.Equal("Bought 20 days ago (limit 14 days)", decision.RejectReason);
    }

    [Fact]
    public void Deadline_is_purchase_time_plus_14_days()
    {
        Assert.Equal(Bought.AddDays(14), RefundRule.Deadline(Bought));
    }
}
