// Data Access layer: entity for table game_genres (many-to-many join).
namespace GameStore.DataAccessLayer.Entities;

public class GameGenre
{
    /// <summary>Part of the composite PK (game_id, genre_id); FK to games.</summary>
    public int GameId { get; set; }
    /// <summary>Part of the composite PK; FK to genres.</summary>
    public int GenreId { get; set; }

    /// <summary>Navigation: related Game row (not a column).</summary>
    public Game? Game { get; set; }
    /// <summary>Navigation: related Genre row (not a column).</summary>
    public Genre? Genre { get; set; }
}
