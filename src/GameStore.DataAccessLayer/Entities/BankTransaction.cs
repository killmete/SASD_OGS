// Data Access layer: entity for table bank_transactions (every money movement).
namespace GameStore.DataAccessLayer.Entities;

public class BankTransaction
{
    /// Identity primary key.
    public int Id { get; set; }
    /// Account the money moved in (FK to bank_accounts).
    public string AccountNo { get; set; } = "";
    /// Direction of money: Debit = out, Credit = in.
    public BankTransactionType Type { get; set; }
    /// Amount in THB, always positive; direction comes from Type.
    public decimal Amount { get; set; }
    /// Source text: ORDER-{orderId}, REFUND-{refundRequestId} or DEPOSIT (not a FK).
    public string Reference { get; set; } = "";
    /// When the money moved (UTC).
    public DateTime CreatedAt { get; set; }
}
