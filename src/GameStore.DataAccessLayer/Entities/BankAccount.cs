// Data Access layer: entity for table bank_accounts (simulated bank account).
namespace GameStore.DataAccessLayer.Entities;

public class BankAccount
{
    /// Account number entered manually, text like 123-4-56789-0 (PK, not generated).
    public string AccountNo { get; set; } = "";
    /// Owner name as the bank knows it.
    public string OwnerName { get; set; } = "";
    /// Current balance in THB, never negative.
    public decimal Balance { get; set; }
    /// True = account frozen: no debit and no credit (D13).
    public bool IsFrozen { get; set; }
}
