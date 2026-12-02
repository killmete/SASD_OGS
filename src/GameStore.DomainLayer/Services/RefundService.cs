// Domain Layer (service): refunds with the Steam-style rule and the refund history (UC-05, D5, D6, D7, D13).
using GameStore.DataAccessLayer;
using GameStore.DataAccessLayer.Entities;
using GameStore.DomainLayer.Bank;
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Errors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
// The API body (Dtos.RefundRequest) and the table row (Entities.RefundRequest) share one name, so give each a clear alias.
using RefundRequestBody = GameStore.DomainLayer.Dtos.RefundRequest;
using RefundRequestRow = GameStore.DataAccessLayer.Entities.RefundRequest;

namespace GameStore.DomainLayer.Services;

/// <summary>Checks RefundRule, then either credits the bank and removes the game (Approved) or only records the attempt (Rejected).</summary>
public class RefundService(GameStoreDbContext db, IBankService bank, TimeProvider time)
{
    /// <summary>Longest reason text accepted (refund_requests.reason is varchar(500)).</summary>
    public const int MaxReasonLength = 500;

    /// <summary>Refunds an owned game (E11). Approved: 200 result. Rejected: the attempt is saved, then 422 with the rule's reason.</summary>
    public async Task<RefundResultDto> RefundAsync(int customerId, int gameId, RefundRequestBody? request)
    {
        string? reason = CleanReason(request?.Reason);

        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == customerId)
            ?? throw ApiException.NotFound($"Customer {customerId} not found");

        DateTime now = time.GetUtcNow().UtcDateTime;

        // One transaction for the whole refund: credit, refunded_at, delete and the refund_requests row commit together.
        await using var transaction = await db.Database.BeginTransactionAsync();

        // SELECT ... FOR UPDATE locks this Game List row until commit. Why: a :play at the same moment must wait,
        // so playtime cannot pass 120 between our rule check and the delete. A second refund also waits, then finds
        // the row deleted and gets 404. Not composed with LINQ so EF sends this SQL exactly as written.
        List<GameListEntry> locked = await db.GameListEntries
            .FromSql($"SELECT * FROM game_list_entries WHERE customer_id = {customerId} AND game_id = {gameId} FOR UPDATE")
            .AsNoTracking()
            .ToListAsync();
        GameListEntry? entry = locked.FirstOrDefault();
        if (entry == null)
        {
            // Also the second refund of the same game: the entry was deleted by the first one (D5).
            await transaction.RollbackAsync();
            throw NotInGameList(gameId);
        }

        var refundRow = new RefundRequestRow
        {
            OrderItemId = entry.OrderItemId,
            RequestedAt = now,
            Reason = reason,
            PlaytimeMinutes = entry.PlaytimeMinutes, // snapshot: the entry is deleted on approval (D7)
        };

        RefundDecision decision = RefundRule.Check(entry.AddedAt, now, entry.PlaytimeMinutes);
        if (!decision.IsAllowed)
        {
            // D6: a rejected attempt is still recorded, then the customer gets 422. Money and Game List are unchanged.
            refundRow.Status = RefundStatus.Rejected;
            refundRow.DecisionNote = decision.RejectReason!;
            db.RefundRequests.Add(refundRow);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            throw ApiException.BusinessRule($"Refund rejected: {decision.RejectReason}");
        }

        return await ApproveAsync(customer.BankAccountNo, entry, refundRow, transaction, now);
    }

    /// <summary>Refund history of the customer (E12): approved and rejected attempts, newest first.</summary>
    public async Task<List<RefundRequestDto>> GetRefundRequestsAsync(int customerId)
    {
        bool exists = await db.Customers.AnyAsync(c => c.Id == customerId);
        if (!exists)
        {
            throw ApiException.NotFound($"Customer {customerId} not found");
        }

        // refund_requests has no customer_id: the owner is found through order_items -> orders.
        List<RefundRequestRow> rows = await db.RefundRequests.AsNoTracking()
            .Include(r => r.OrderItem!.Game)
            .Where(r => r.OrderItem!.Order!.CustomerId == customerId)
            .OrderByDescending(r => r.RequestedAt)
            .ThenByDescending(r => r.Id) // same timestamp: the later insert first
            .ToListAsync();

        var result = new List<RefundRequestDto>();
        foreach (var r in rows)
        {
            result.Add(new RefundRequestDto(
                r.Id, r.OrderItem!.GameId, r.OrderItem.Game!.Title, r.RequestedAt,
                r.Reason, r.PlaytimeMinutes, r.Status, r.DecisionNote));
        }
        return result;
    }

    // UC-05 steps 4.1-4.5, inside the caller's open transaction. Any failure rolls back, so nothing is saved.
    private async Task<RefundResultDto> ApproveAsync(
        string bankAccountNo, GameListEntry entry, RefundRequestRow refundRow,
        IDbContextTransaction transaction, DateTime now)
    {
        // The amount is the price actually paid, read from order_items (never from the request or games.price).
        decimal amount = await db.OrderItems
            .Where(i => i.Id == entry.OrderItemId)
            .Select(i => i.UnitPrice)
            .FirstAsync();

        // 4.1 Insert the request first: the bank reference needs its id (like ORDER-{id}).
        refundRow.Status = RefundStatus.Approved;
        refundRow.DecisionNote =
            $"Bought within {RefundRule.RefundWindowDays} days and played {entry.PlaytimeMinutes} minutes (< {RefundRule.PlaytimeLimitMinutes})";
        db.RefundRequests.Add(refundRow);
        await db.SaveChangesAsync();

        // 4.2 Credit the price paid. A frozen account cannot receive money (D13): roll back, nothing is saved.
        BankResult result = await bank.CreditAsync(bankAccountNo, amount, $"REFUND-{refundRow.Id}");
        if (result != BankResult.Success)
        {
            await transaction.RollbackAsync();
            throw result == BankResult.AccountFrozen
                ? ApiException.BusinessRule("Bank account is frozen")
                : ApiException.BusinessRule($"Bank account {bankAccountNo} not found"); // cannot normally happen (FK)
        }

        // 4.3 Mark the item refunded only if it is not yet. 0 rows = already refunded: roll back so money is returned once.
        int marked = await db.OrderItems
            .Where(i => i.Id == entry.OrderItemId && i.RefundedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.RefundedAt, now));
        if (marked == 0)
        {
            await transaction.RollbackAsync();
            throw NotInGameList(entry.GameId);
        }

        // 4.4 The game leaves the Game List (D5); buying it again later creates a new entry (D14).
        await db.GameListEntries.Where(e => e.Id == entry.Id).ExecuteDeleteAsync();

        // Read inside the transaction so the balance is exactly the result of this credit.
        decimal balanceAfter = await db.BankAccounts.AsNoTracking()
            .Where(a => a.AccountNo == bankAccountNo)
            .Select(a => a.Balance)
            .FirstAsync();

        // 4.5 Commit: money, refunded_at, delete and the Approved row become visible together.
        await transaction.CommitAsync();

        return new RefundResultDto(refundRow.Id, refundRow.Status, amount, refundRow.DecisionNote, balanceAfter);
    }

    // 400 for a too-long reason; empty or blank text is stored as NULL ("no reason given").
    private static string? CleanReason(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return null;
        }
        string trimmed = reason.Trim();
        if (trimmed.Length > MaxReasonLength)
        {
            throw ApiException.BadRequest($"reason must be at most {MaxReasonLength} characters");
        }
        return trimmed;
    }

    // Same 404 text as :play (rest-api.md error table).
    private static ApiException NotInGameList(int gameId) => ApiException.NotFound($"Game {gameId} is not in your Game List");
}
