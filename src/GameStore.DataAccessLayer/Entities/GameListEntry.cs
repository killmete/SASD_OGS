// Data Access layer: entity for table game_list_entries (the customer Game List).
namespace GameStore.DataAccessLayer.Entities;

public class GameListEntry
{
    /// <summary>Identity primary key (API uses gameId, not this).</summary>
    public int Id { get; set; }
    /// <summary>Owner (FK to customers); unique with GameId so a game is owned once.</summary>
    public int CustomerId { get; set; }
    /// <summary>Game owned (FK to games).</summary>
    public int GameId { get; set; }
    /// <summary>Purchase that gave this game (FK to order_items, unique, 1:1).</summary>
    public int OrderItemId { get; set; }
    /// <summary>Purchase time (UTC); the 14-day refund window counts from here.</summary>
    public DateTime AddedAt { get; set; }
    /// <summary>Simulated minutes played, never negative; refund needs less than 120.</summary>
    public int PlaytimeMinutes { get; set; }

    /// <summary>Navigation: related Customer row (not a column).</summary>
    public Customer? Customer { get; set; }
    /// <summary>Navigation: related Game row (not a column).</summary>
    public Game? Game { get; set; }
    /// <summary>Navigation: related OrderItem row (not a column).</summary>
    public OrderItem? OrderItem { get; set; }
}
