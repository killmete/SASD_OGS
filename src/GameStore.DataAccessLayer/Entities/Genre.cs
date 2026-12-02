// Data Access layer: entity for table genres (reference data, manual ids).
namespace GameStore.DataAccessLayer.Entities;

public class Genre
{
    /// Primary key entered manually (1, 2, 3, ...), not identity (D8).
    public int Id { get; set; }
    /// Unique genre name in English.
    public string Name { get; set; } = "";
}
