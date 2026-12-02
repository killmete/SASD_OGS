// Data Access layer: entity for table customer_interests (many-to-many join).
namespace GameStore.DataAccessLayer.Entities;

public class CustomerInterest
{
    /// <summary>Part of the composite PK (customer_id, genre_id); FK to customers.</summary>
    public int CustomerId { get; set; }
    /// <summary>Part of the composite PK; genre the customer likes, used for recommendations (D9).</summary>
    public int GenreId { get; set; }

    /// <summary>Navigation: related Customer row (not a column).</summary>
    public Customer? Customer { get; set; }
    /// <summary>Navigation: related Genre row (not a column).</summary>
    public Genre? Genre { get; set; }
}
