// Data Access layer: entity for table bank_transactions (every money movement).
namespace GameStore.DataAccessLayer.Entities;

public class BankTransaction
{
    /// <summary>Identity primary key.</summary>
    public int Id { get; set; }
    /// <summary>Account the money moved in (FK to bank_accounts).</summary>
    public string AccountNo { get; set; } = "";
    /// <summary>Direction of money: Debit = out, Credit = in.</summary>
    public BankTransactionType Type { get; set; }
    /// <summary>Amount in THB, always positive; direction comes from Type.</summary>
    public decimal Amount { get; set; }
    /// <summary>Source text: ORDER-{orderId}, REFUND-{refundRequestId} or DEPOSIT (not a FK).</summary>
    public string Reference { get; set; } = "";
    /// <summary>When the money moved (UTC).</summary>
    public DateTime CreatedAt { get; set; }
}
