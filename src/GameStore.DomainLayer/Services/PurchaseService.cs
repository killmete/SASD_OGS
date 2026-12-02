// Domain Layer (service): buying games all-or-nothing and the order history (UC-02, UC-07).
using System.Globalization;
using GameStore.DataAccessLayer;
using GameStore.DataAccessLayer.Entities;
using GameStore.DomainLayer.Bank;
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Errors;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GameStore.DomainLayer.Services;

/// <summary>Checkout: validate, debit the simulated bank, create the order and fill the Game List in one transaction (D4).</summary>
public class PurchaseService(GameStoreDbContext db, IBankService bank, TimeProvider time)
{
    /// <summary>Buys the given games for the customer (E07). Prices come from the database, never from the request.</summary>
    public async Task<OrderDto> BuyGamesAsync(int customerId, BuyGamesRequest request)
    {
        // --- Step 2: validate (nothing is written yet) ---
        List<int> gameIds = request.GameIds ?? new List<int>();
        if (gameIds.Count == 0 || gameIds.Distinct().Count() != gameIds.Count)
        {
            throw ApiException.BadRequest("gameIds must not be empty or contain duplicates");
        }

        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == customerId)
            ?? throw ApiException.NotFound($"Customer {customerId} not found");

        List<Game> games = await LoadGamesInRequestOrderAsync(gameIds);
        await EnsureNotOwnedAsync(customerId, gameIds);

        // --- Step 3: total from database prices ---
        decimal total = games.Sum(g => g.Price);
        DateTime utcNow = time.GetUtcNow().UtcDateTime;
        // PostgreSQL keeps microseconds (1 tick = 0.1 µs): cut the rest so this response and the history show the same time.
        DateTime now = new DateTime(utcNow.Ticks - utcNow.Ticks % 10, DateTimeKind.Utc);

        // --- Step 4: one transaction; any failure rolls everything back, so money and games always match ---
        await using var transaction = await db.Database.BeginTransactionAsync();

        // 4.1 Insert the order first: the bank reference needs its id.
        var order = new Order { CustomerId = customerId, OrderedAt = now, TotalAmount = total };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        // 4.2 Debit. The bank's single conditional UPDATE decides "enough money and not frozen".
        BankResult result = await bank.DebitAsync(customer.BankAccountNo, total, $"ORDER-{order.Id}");
        if (result != BankResult.Success)
        {
            await transaction.RollbackAsync();
            throw await BankFailureAsync(result, customer.BankAccountNo, total);
        }

        // 4.3 + 4.4 One order item per game (unit_price = price paid) and one Game List entry linked to it.
        foreach (var game in games)
        {
            var item = new OrderItem { OrderId = order.Id, GameId = game.Id, UnitPrice = game.Price };
            order.Items.Add(item);
            // Navigation instead of an id: EF fills order_item_id after inserting the item.
            db.GameListEntries.Add(new GameListEntry
            {
                CustomerId = customerId, GameId = game.Id, OrderItem = item, AddedAt = now, PlaytimeMinutes = 0
            });
        }

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Double click: another request bought the same game a moment ago and hit
            // unique (customer_id, game_id). Rolling back also undoes this request's debit, so money is taken once.
            await transaction.RollbackAsync();
            throw await AlreadyOwnedConflictAsync(customerId, gameIds);
        }

        // Read the balance inside the transaction so it is exactly the result of this debit.
        decimal balanceAfter = await db.BankAccounts.AsNoTracking()
            .Where(a => a.AccountNo == customer.BankAccountNo)
            .Select(a => a.Balance)
            .FirstAsync();

        await transaction.CommitAsync();

        return ToOrderDto(order, games, balanceAfter);
    }

    /// <summary>Order history of the customer, newest first, with the price paid and refund time of each item (E08).</summary>
    public async Task<List<OrderDto>> GetOrdersAsync(int customerId)
    {
        bool customerExists = await db.Customers.AnyAsync(c => c.Id == customerId);
        if (!customerExists)
        {
            throw ApiException.NotFound($"Customer {customerId} not found");
        }

        return await db.Orders.AsNoTracking()
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.OrderedAt)
            .ThenByDescending(o => o.Id)
            .Select(o => new OrderDto(
                o.Id,
                o.OrderedAt,
                o.TotalAmount,
                o.Items.OrderBy(i => i.Id)
                    .Select(i => new OrderItemDto(i.Id, i.GameId, i.Game!.Title, i.UnitPrice, i.RefundedAt))
                    .ToList(),
                null)) // balanceAfter is only shown right after a purchase
            .ToListAsync();
    }

    // UC-02 2c/2d: every id must exist (404), then every game must be OnSale (422). Returned in request order.
    private async Task<List<Game>> LoadGamesInRequestOrderAsync(List<int> gameIds)
    {
        var found = await db.Games.AsNoTracking().Where(g => gameIds.Contains(g.Id)).ToListAsync();

        var games = new List<Game>();
        foreach (int id in gameIds)
        {
            var game = found.FirstOrDefault(g => g.Id == id)
                ?? throw ApiException.NotFound($"Game {id} not found");
            games.Add(game);
        }
        foreach (var game in games)
        {
            if (game.Status != GameStatus.OnSale)
            {
                throw ApiException.BusinessRule($"Game {game.Id} is not on sale");
            }
        }
        return games;
    }

    // UC-02 2e: a game already in the Game List cannot be bought again (409), checked before any money moves.
    private async Task EnsureNotOwnedAsync(int customerId, List<int> gameIds)
    {
        int? ownedId = await FindFirstOwnedGameIdAsync(customerId, gameIds);
        if (ownedId != null)
        {
            throw ApiException.Conflict($"Game {ownedId} is already in your Game List");
        }
    }

    // After a unique violation the other purchase has committed, so we can name the game it bought.
    private async Task<ApiException> AlreadyOwnedConflictAsync(int customerId, List<int> gameIds)
    {
        // Fallback to the first requested id so the 409 always names a game.
        int gameId = await FindFirstOwnedGameIdAsync(customerId, gameIds) ?? gameIds[0];
        return ApiException.Conflict($"Game {gameId} is already in your Game List");
    }

    // First requested game (in request order) that is already in the customer's Game List, or null if none.
    private async Task<int?> FindFirstOwnedGameIdAsync(int customerId, List<int> gameIds)
    {
        var owned = await db.GameListEntries.AsNoTracking()
            .Where(e => e.CustomerId == customerId && gameIds.Contains(e.GameId))
            .Select(e => e.GameId)
            .ToListAsync();

        foreach (int id in gameIds)
        {
            if (owned.Contains(id))
            {
                return id;
            }
        }
        return null;
    }

    // Turns a failed debit into the 422 message of rest-api.md. Called after rollback, so the balance is unchanged.
    private async Task<ApiException> BankFailureAsync(BankResult result, string accountNo, decimal total)
    {
        if (result == BankResult.AccountFrozen)
        {
            return ApiException.BusinessRule("Bank account is frozen");
        }
        if (result == BankResult.InsufficientFunds)
        {
            // BankResult has no balance, so read it once for the message.
            decimal balance = await db.BankAccounts.AsNoTracking()
                .Where(a => a.AccountNo == accountNo)
                .Select(a => a.Balance)
                .FirstAsync();
            // Invariant culture: always "1748.00", whatever the server language is.
            return ApiException.BusinessRule(string.Create(CultureInfo.InvariantCulture,
                $"Insufficient funds: need {total:0.00}, balance {balance:0.00}"));
        }
        // Cannot normally happen (customers.bank_account_no is a foreign key), but never fail silently.
        return ApiException.BusinessRule($"Bank account {accountNo} not found");
    }

    // Manual mapping of the new order to the response DTO.
    private static OrderDto ToOrderDto(Order order, List<Game> games, decimal balanceAfter)
    {
        var items = new List<OrderItemDto>();
        foreach (var item in order.Items)
        {
            string title = games.First(g => g.Id == item.GameId).Title;
            items.Add(new OrderItemDto(item.Id, item.GameId, title, item.UnitPrice, null));
        }
        return new OrderDto(order.Id, order.OrderedAt, order.TotalAmount, items, balanceAfter);
    }
}
