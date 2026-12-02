// Data Access layer: entity for table games.
namespace GameStore.DataAccessLayer.Entities;

public class Game
{
    /// <summary>Identity primary key.</summary>
    public int Id { get; set; }
    /// <summary>Owning seller (FK to sellers); cannot change.</summary>
    public int SellerId { get; set; }
    /// <summary>Fictional game title, searched with ILIKE.</summary>
    public string Title { get; set; } = "";
    /// <summary>Description; null = seller has not written one yet.</summary>
    public string? Description { get; set; }
    /// <summary>Current price in THB, must be > 0 (D16); old purchases keep order_items.unit_price.</summary>
    public decimal Price { get; set; }
    /// <summary>Draft (default), OnSale or Unlisted.</summary>
    public GameStatus Status { get; set; }
    /// <summary>Release date for display only; null = not announced.</summary>
    public DateOnly? ReleaseDate { get; set; }
    /// <summary>When the seller added the game (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Navigation: related Seller row (not a column).</summary>
    public Seller? Seller { get; set; }
    /// <summary>Navigation: related gameGenres rows (not a column).</summary>
    public List<GameGenre> GameGenres { get; set; } = new();
}
