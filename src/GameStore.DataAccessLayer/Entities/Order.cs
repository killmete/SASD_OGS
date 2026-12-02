// Data Access layer: entity for table orders (one successful checkout).
namespace GameStore.DataAccessLayer.Entities;

public class Order
{
    /// <summary>Identity primary key, used in bank reference ORDER-{id}.</summary>
    public int Id { get; set; }
    /// <summary>Customer who bought (FK to customers).</summary>
    public int CustomerId { get; set; }
    /// <summary>When payment succeeded (UTC).</summary>
    public DateTime OrderedAt { get; set; }
    /// <summary>THB actually debited = sum of item unit prices; not reduced by refunds.</summary>
    public decimal TotalAmount { get; set; }

    /// <summary>Navigation: related Customer row (not a column).</summary>
    public Customer? Customer { get; set; }
    /// <summary>Navigation: related items rows (not a column).</summary>
    public List<OrderItem> Items { get; set; } = new();
}
