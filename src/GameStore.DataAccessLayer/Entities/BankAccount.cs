// Data Access layer: entity for table bank_accounts (simulated bank account).
namespace GameStore.DataAccessLayer.Entities;

public class BankAccount
{
    /// <summary>Account number entered manually, text like 123-4-56789-0 (PK, not generated).</summary>
    public string AccountNo { get; set; } = "";
    /// <summary>Owner name as the bank knows it.</summary>
    public string OwnerName { get; set; } = "";
    /// <summary>Current balance in THB, never negative.</summary>
    public decimal Balance { get; set; }
    /// <summary>True = account frozen: no debit and no credit (D13).</summary>
    public bool IsFrozen { get; set; }
}
