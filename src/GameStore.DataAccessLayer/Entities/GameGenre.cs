// Data Access layer: entity for table game_genres (many-to-many join).
namespace GameStore.DataAccessLayer.Entities;

public class GameGenre
{
    /// Part of the composite PK (game_id, genre_id); FK to games.
    public int GameId { get; set; }
    /// Part of the composite PK; FK to genres.
    public int GenreId { get; set; }

    public Game? Game { get; set; }
    public Genre? Genre { get; set; }
}
