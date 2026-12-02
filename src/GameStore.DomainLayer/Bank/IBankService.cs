// Domain Layer (bank): what the store needs from a bank. Only the implementation changes for a real bank (D2).
using GameStore.DomainLayer.Dtos;

namespace GameStore.DomainLayer.Bank;

/// <summary>
/// Simulated bank. Methods do NOT open their own database transaction: the caller (purchase, refund, deposit)
/// opens one, so the money movement and the store's rows commit or roll back together.
/// </summary>
public interface IBankService
{
    /// <summary>Takes money out of the account (amount &gt; 0) and writes a Debit transaction row.</summary>
    Task<BankResult> DebitAsync(string accountNo, decimal amount, string reference);

    /// <summary>Puts money into the account (amount &gt; 0) and writes a Credit transaction row.</summary>
    Task<BankResult> CreditAsync(string accountNo, decimal amount, string reference);

    /// <summary>Returns the account with its 10 latest transactions, or null if the account does not exist.</summary>
    Task<BankAccountDto?> GetAccountAsync(string accountNo);
}
