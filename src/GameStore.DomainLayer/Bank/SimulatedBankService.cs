// Domain Layer (bank): simulated bank stored in bank_accounts and bank_transactions of the same database (D2, D13).
using GameStore.DataAccessLayer;
using GameStore.DataAccessLayer.Entities;
using GameStore.DomainLayer.Dtos;
using Microsoft.EntityFrameworkCore;

namespace GameStore.DomainLayer.Bank;

/// <summary>IBankService on our own tables. A frozen account can neither pay nor receive money (D13).</summary>
public class SimulatedBankService(GameStoreDbContext db, TimeProvider time) : IBankService
{
    private const int RecentTransactionCount = 10;

    /// <summary>Takes money out with one conditional UPDATE, then writes a Debit row.</summary>
    public async Task<BankResult> DebitAsync(string accountNo, decimal amount, string reference)
    {
        EnsureCallerTransaction();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        // One SQL statement: UPDATE ... SET balance = balance - amount WHERE balance >= amount AND NOT is_frozen.
        // The check and the subtraction cannot be split, so two payments at once can never spend the same money.
        int updatedRows = await db.BankAccounts
            .Where(a => a.AccountNo == accountNo && a.Balance >= amount && !a.IsFrozen)
            .ExecuteUpdateAsync(setters => setters.SetProperty(a => a.Balance, a => a.Balance - amount));

        if (updatedRows == 0)
        {
            return await FindFailureReasonAsync(accountNo);
        }

        await AddTransactionAsync(accountNo, BankTransactionType.Debit, amount, reference);
        return BankResult.Success;
    }

    /// <summary>Puts money in with one conditional UPDATE (blocked when frozen), then writes a Credit row.</summary>
    public async Task<BankResult> CreditAsync(string accountNo, decimal amount, string reference)
    {
        EnsureCallerTransaction();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        int updatedRows = await db.BankAccounts
            .Where(a => a.AccountNo == accountNo && !a.IsFrozen)
            .ExecuteUpdateAsync(setters => setters.SetProperty(a => a.Balance, a => a.Balance + amount));

        if (updatedRows == 0)
        {
            return await FindFailureReasonAsync(accountNo);
        }

        await AddTransactionAsync(accountNo, BankTransactionType.Credit, amount, reference);
        return BankResult.Success;
    }

    /// <summary>Returns the account and its 10 latest transactions (newest first), or null if not found.</summary>
    public async Task<BankAccountDto?> GetAccountAsync(string accountNo)
    {
        var account = await db.BankAccounts.AsNoTracking()
            .FirstOrDefaultAsync(a => a.AccountNo == accountNo);
        if (account == null)
        {
            return null;
        }

        var transactions = await db.BankTransactions.AsNoTracking()
            .Where(t => t.AccountNo == accountNo)
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id) // same timestamp: the later insert first
            .Take(RecentTransactionCount)
            .ToListAsync();

        var transactionDtos = new List<BankTransactionDto>();
        foreach (var t in transactions)
        {
            transactionDtos.Add(new BankTransactionDto(t.Id, t.Type, t.Amount, t.Reference, t.CreatedAt));
        }

        return new BankAccountDto(account.AccountNo, account.OwnerName, account.Balance, account.IsFrozen, transactionDtos);
    }

    // Without the caller's transaction the UPDATE would commit on its own and could not be rolled back
    // together with the order or refund, so fail loudly instead (programming error, not a user error).
    private void EnsureCallerTransaction()
    {
        if (db.Database.CurrentTransaction == null)
        {
            throw new InvalidOperationException("Open a database transaction before calling DebitAsync/CreditAsync.");
        }
    }

    // The UPDATE changed 0 rows; read the account once to tell the caller why.
    private async Task<BankResult> FindFailureReasonAsync(string accountNo)
    {
        var account = await db.BankAccounts.AsNoTracking()
            .FirstOrDefaultAsync(a => a.AccountNo == accountNo);
        if (account == null)
        {
            return BankResult.AccountNotFound;
        }
        return account.IsFrozen ? BankResult.AccountFrozen : BankResult.InsufficientFunds;
    }

    // Every money movement leaves a bank_transactions row. SaveChanges joins the caller's open transaction.
    // Note: the DbContext is shared, so this SaveChangesAsync also saves any pending changes the caller has added.
    private async Task AddTransactionAsync(string accountNo, BankTransactionType type, decimal amount, string reference)
    {
        db.BankTransactions.Add(new BankTransaction
        {
            AccountNo = accountNo,
            Type = type,
            Amount = amount,
            Reference = reference,
            CreatedAt = time.GetUtcNow().UtcDateTime, // timestamptz needs a UTC DateTime
        });
        await db.SaveChangesAsync();
    }
}
