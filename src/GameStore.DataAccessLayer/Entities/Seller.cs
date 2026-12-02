// Data Access layer: entity for table sellers.
namespace GameStore.DataAccessLayer.Entities;

public class Seller
{
    /// <summary>Identity primary key, used in URL /api/sellers/{sellerId}.</summary>
    public int Id { get; set; }
    /// <summary>Studio or seller name shown on game pages.</summary>
    public string DisplayName { get; set; } = "";
    /// <summary>Unique contact email.</summary>
    public string Email { get; set; } = "";
    /// <summary>Registration time (UTC).</summary>
    public DateTime CreatedAt { get; set; }
}
