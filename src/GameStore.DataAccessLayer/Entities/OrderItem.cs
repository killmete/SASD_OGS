// Data Access layer: entity for table order_items (one game inside an order).
namespace GameStore.DataAccessLayer.Entities;

public class OrderItem
{
    /// Identity primary key.
    public int Id { get; set; }
    /// Order this item belongs to (FK); unique with GameId.
    public int OrderId { get; set; }
    /// Game bought (FK to games).
    public int GameId { get; set; }
    /// THB actually paid, copied from games.price at purchase; refunds return this amount.
    public decimal UnitPrice { get; set; }
    /// When the refund succeeded; null = not refunded.
    public DateTime? RefundedAt { get; set; }

    public Order? Order { get; set; }
    public Game? Game { get; set; }
}
