// Data Access layer: entity for table order_items (one game inside an order).
namespace GameStore.DataAccessLayer.Entities;

public class OrderItem
{
    /// <summary>Identity primary key.</summary>
    public int Id { get; set; }
    /// <summary>Order this item belongs to (FK); unique with GameId.</summary>
    public int OrderId { get; set; }
    /// <summary>Game bought (FK to games).</summary>
    public int GameId { get; set; }
    /// <summary>THB actually paid, copied from games.price at purchase; refunds return this amount.</summary>
    public decimal UnitPrice { get; set; }
    /// <summary>When the refund succeeded; null = not refunded.</summary>
    public DateTime? RefundedAt { get; set; }

    /// <summary>Navigation: related Order row (not a column).</summary>
    public Order? Order { get; set; }
    /// <summary>Navigation: related Game row (not a column).</summary>
    public Game? Game { get; set; }
}
