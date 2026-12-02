// Data Access layer: entity for table games.
namespace GameStore.DataAccessLayer.Entities;

public class Game
{
    /// Identity primary key.
    public int Id { get; set; }
    /// Owning seller (FK to sellers); cannot change.
    public int SellerId { get; set; }
    /// Fictional game title, searched with ILIKE.
    public string Title { get; set; } = "";
    /// Description; null = seller has not written one yet.
    public string? Description { get; set; }
    /// Current price in THB, must be > 0 (D16); old purchases keep order_items.unit_price.
    public decimal Price { get; set; }
    /// Draft (default), OnSale or Unlisted.
    public GameStatus Status { get; set; }
    /// Release date for display only; null = not announced.
    public DateOnly? ReleaseDate { get; set; }
    /// When the seller added the game (UTC).
    public DateTime CreatedAt { get; set; }

    public Seller? Seller { get; set; }
    public List<GameGenre> GameGenres { get; set; } = new();
}
