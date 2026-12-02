// Data Access layer: entity for table genres (reference data, manual ids).
namespace GameStore.DataAccessLayer.Entities;

public class Genre
{
    /// <summary>Primary key entered manually (1, 2, 3, ...), not identity (D8).</summary>
    public int Id { get; set; }
    /// <summary>Unique genre name in English.</summary>
    public string Name { get; set; } = "";
}
