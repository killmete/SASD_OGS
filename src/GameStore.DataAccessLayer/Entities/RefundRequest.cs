// Data Access layer: entity for table refund_requests (every refund attempt, approved or rejected).
namespace GameStore.DataAccessLayer.Entities;

public class RefundRequest
{
    /// <summary>Identity primary key, used in bank reference REFUND-{id}.</summary>
    public int Id { get; set; }
    /// <summary>Purchase being refunded (FK to order_items); several rejected requests allowed.</summary>
    public int OrderItemId { get; set; }
    /// <summary>When requested (UTC); the "now" used to judge the rules.</summary>
    public DateTime RequestedAt { get; set; }
    /// <summary>Reason from the customer; null = none given.</summary>
    public string? Reason { get; set; }
    /// <summary>Snapshot of playtime minutes when requested (D7).</summary>
    public int PlaytimeMinutes { get; set; }
    /// <summary>Approved or Rejected (no Pending, D6).</summary>
    public RefundStatus Status { get; set; }
    /// <summary>Why the system decided this, same text the API returns.</summary>
    public string DecisionNote { get; set; } = "";

    /// <summary>Navigation: related OrderItem row (not a column).</summary>
    public OrderItem? OrderItem { get; set; }
}
