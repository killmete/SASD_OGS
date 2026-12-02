// Data Access layer: entity for table sellers.
namespace GameStore.DataAccessLayer.Entities;

public class Seller
{
    /// Identity primary key, used in URL /api/sellers/{sellerId}.
    public int Id { get; set; }
    /// Studio or seller name shown on game pages.
    public string DisplayName { get; set; } = "";
    /// Unique contact email.
    public string Email { get; set; } = "";
    /// Registration time (UTC).
    public DateTime CreatedAt { get; set; }
}
