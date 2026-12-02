// Data Access layer: entity for table refund_requests (every refund attempt, approved or rejected).
namespace GameStore.DataAccessLayer.Entities;

public class RefundRequest
{
    /// Identity primary key, used in bank reference REFUND-{id}.
    public int Id { get; set; }
    /// Purchase being refunded (FK to order_items); several rejected requests allowed.
    public int OrderItemId { get; set; }
    /// When requested (UTC); the "now" used to judge the rules.
    public DateTime RequestedAt { get; set; }
    /// Reason from the customer; null = none given.
    public string? Reason { get; set; }
    /// Snapshot of playtime minutes when requested (D7).
    public int PlaytimeMinutes { get; set; }
    /// Approved or Rejected (no Pending, D6).
    public RefundStatus Status { get; set; }
    /// Why the system decided this, same text the API returns.
    public string DecisionNote { get; set; } = "";

    public OrderItem? OrderItem { get; set; }
}
