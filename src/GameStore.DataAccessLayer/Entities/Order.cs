// Data Access layer: entity for table orders (one successful checkout).
namespace GameStore.DataAccessLayer.Entities;

public class Order
{
    /// Identity primary key, used in bank reference ORDER-{id}.
    public int Id { get; set; }
    /// Customer who bought (FK to customers).
    public int CustomerId { get; set; }
    /// When payment succeeded (UTC).
    public DateTime OrderedAt { get; set; }
    /// THB actually debited = sum of item unit prices; not reduced by refunds.
    public decimal TotalAmount { get; set; }

    public Customer? Customer { get; set; }
    public List<OrderItem> Items { get; set; } = new();
}
