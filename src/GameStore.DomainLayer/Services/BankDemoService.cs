// Domain Layer (service): demo-only bank endpoints - view an account and deposit money (E19, E20, supports UC-02).
using GameStore.DataAccessLayer;
using GameStore.DomainLayer.Bank;
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Errors;

namespace GameStore.DomainLayer.Services;

/// <summary>
/// Lets the demo check balances and top up accounts. A real bank would not offer deposit through the store (D2).
/// It exists as a service because the bank needs the caller to open the database transaction.
/// </summary>
public class BankDemoService(GameStoreDbContext db, IBankService bank)
{
    private const string DepositReference = "DEPOSIT";
    // balance is numeric(12,2): an unlimited deposit could overflow it and become a 500, so cap it as 400 input.
    public const decimal MaxDeposit = 1_000_000.00m;

    /// <summary>Balance and the 10 latest transactions of an account (E19).</summary>
    public async Task<BankAccountDto> GetAccountAsync(string accountNo)
    {
        return await bank.GetAccountAsync(accountNo)
            ?? throw ApiException.NotFound($"Bank account {accountNo} not found");
    }

    /// <summary>Credits the account with reference DEPOSIT and returns the updated account (E20).</summary>
    public async Task<BankAccountDto> DepositAsync(string accountNo, DepositRequest request)
    {
        if (request.Amount <= 0)
        {
            throw ApiException.BadRequest("amount must be greater than 0");
        }
        // Money is numeric(12,2): more than 2 decimals is invalid input (D3).
        if (decimal.Round(request.Amount, 2) != request.Amount)
        {
            throw ApiException.BadRequest("amount must have at most 2 decimal places");
        }
        if (request.Amount > MaxDeposit)
        {
            throw ApiException.BadRequest("amount must not be greater than 1000000.00");
        }

        // The bank never opens its own transaction; the credit and its bank_transactions row commit together here.
        await using var transaction = await db.Database.BeginTransactionAsync();

        BankResult result = await bank.CreditAsync(accountNo, request.Amount, DepositReference);
        if (result == BankResult.AccountNotFound)
        {
            await transaction.RollbackAsync();
            throw ApiException.NotFound($"Bank account {accountNo} not found");
        }
        if (result == BankResult.AccountFrozen)
        {
            await transaction.RollbackAsync();
            throw ApiException.BusinessRule("Bank account is frozen");
        }

        await transaction.CommitAsync();
        return await GetAccountAsync(accountNo);
    }
}
