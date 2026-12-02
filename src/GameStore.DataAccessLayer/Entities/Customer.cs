// Data Access layer: entity for table customers.
namespace GameStore.DataAccessLayer.Entities;

public class Customer
{
    /// <summary>Identity primary key, used in URLs (D1).</summary>
    public int Id { get; set; }
    /// <summary>Name shown in the store.</summary>
    public string DisplayName { get; set; } = "";
    /// <summary>Unique email (not used for login yet).</summary>
    public string Email { get; set; } = "";
    /// <summary>Bank account debited on purchase and credited on refund (FK to bank_accounts).</summary>
    public string BankAccountNo { get; set; } = "";
    /// <summary>Registration time (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Navigation: related BankAccount row (not a column).</summary>
    public BankAccount? BankAccount { get; set; }
}
