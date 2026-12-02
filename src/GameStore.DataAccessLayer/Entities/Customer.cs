// Data Access layer: entity for table customers.
namespace GameStore.DataAccessLayer.Entities;

public class Customer
{
    /// Identity primary key, used in URLs (D1).
    public int Id { get; set; }
    /// Name shown in the store.
    public string DisplayName { get; set; } = "";
    /// Unique email (not used for login yet).
    public string Email { get; set; } = "";
    /// Bank account debited on purchase and credited on refund (FK to bank_accounts).
    public string BankAccountNo { get; set; } = "";
    /// Registration time (UTC).
    public DateTime CreatedAt { get; set; }

    public BankAccount? BankAccount { get; set; }
}
