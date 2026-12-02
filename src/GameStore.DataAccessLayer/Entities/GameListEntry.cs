// Data Access layer: entity for table game_list_entries (the customer Game List).
namespace GameStore.DataAccessLayer.Entities;

public class GameListEntry
{
    /// Identity primary key (API uses gameId, not this).
    public int Id { get; set; }
    /// Owner (FK to customers); unique with GameId so a game is owned once.
    public int CustomerId { get; set; }
    /// Game owned (FK to games).
    public int GameId { get; set; }
    /// Purchase that gave this game (FK to order_items, unique, 1:1).
    public int OrderItemId { get; set; }
    /// Purchase time (UTC); the 14-day refund window counts from here.
    public DateTime AddedAt { get; set; }
    /// Simulated minutes played, never negative; refund needs less than 120.
    public int PlaytimeMinutes { get; set; }

    public Customer? Customer { get; set; }
    public Game? Game { get; set; }
    public OrderItem? OrderItem { get; set; }
}
