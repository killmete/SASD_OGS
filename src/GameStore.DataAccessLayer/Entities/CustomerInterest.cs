// Data Access layer: entity for table customer_interests (many-to-many join).
namespace GameStore.DataAccessLayer.Entities;

public class CustomerInterest
{
    /// Part of the composite PK (customer_id, genre_id); FK to customers.
    public int CustomerId { get; set; }
    /// Part of the composite PK; genre the customer likes, used for recommendations (D9).
    public int GenreId { get; set; }

    public Customer? Customer { get; set; }
    public Genre? Genre { get; set; }
}
