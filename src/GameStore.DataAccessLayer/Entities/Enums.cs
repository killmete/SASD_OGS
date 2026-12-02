// Data Access layer: enums stored as smallint codes (data-dictionary.md, D19).
namespace GameStore.DataAccessLayer.Entities;

/// <summary>Game lifecycle: 0-Draft, 1-OnSale, 2-Unlisted.</summary>
public enum GameStatus : short
{
    Draft = 0,
    OnSale = 1,
    Unlisted = 2
}

/// <summary>Refund decision: 0-Approved, 1-Rejected (no Pending, D6).</summary>
public enum RefundStatus : short
{
    Approved = 0,
    Rejected = 1
}

/// <summary>Money direction: 0-Debit (out), 1-Credit (in).</summary>
public enum BankTransactionType : short
{
    Debit = 0,
    Credit = 1
}
