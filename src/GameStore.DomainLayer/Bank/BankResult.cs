// Domain Layer (bank): result of a debit or credit on the simulated bank.
namespace GameStore.DomainLayer.Bank;

/// <summary>Outcome of IBankService.DebitAsync / CreditAsync. Callers map failures to 404 or 422.</summary>
public enum BankResult
{
    Success,
    AccountNotFound,
    AccountFrozen,
    InsufficientFunds
}
