// Domain Layer (service): the customer's Game List and simulated play time (UC-03, UC-04).
using GameStore.DataAccessLayer;
using GameStore.DataAccessLayer.Entities;
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Errors;
using Microsoft.EntityFrameworkCore;

namespace GameStore.DomainLayer.Services;

/// <summary>Reads the Game List and adds play time. Unlisted games stay in the list and can still be played (D12).</summary>
public class GameListService(GameStoreDbContext db, TimeProvider time)
{
    /// <summary>Smallest number of minutes for one play call.</summary>
    public const int MinPlayMinutes = 1;

    /// <summary>Largest number of minutes for one play call (1440 = 1 day).</summary>
    public const int MaxPlayMinutes = 1440;

    /// <summary>All games the customer owns now, newest purchase first (E09).</summary>
    public async Task<List<GameListEntryDto>> GetGameListAsync(int customerId)
    {
        await EnsureCustomerExistsAsync(customerId);

        // No filter on game status: a game the seller unlisted is still owned (D12).
        List<GameListEntry> entries = await db.GameListEntries.AsNoTracking()
            .Include(e => e.Game)
            .Where(e => e.CustomerId == customerId)
            .OrderByDescending(e => e.AddedAt)
            .ThenBy(e => e.GameId) // games bought in one order share AddedAt; keep a stable order
            .ToListAsync();

        DateTime now = time.GetUtcNow().UtcDateTime;
        var result = new List<GameListEntryDto>();
        foreach (var entry in entries)
        {
            result.Add(ToDto(entry, now));
        }
        return result;
    }

    /// <summary>Adds simulated minutes to the playtime of an owned game and returns the updated entry (E10).</summary>
    public async Task<GameListEntryDto> PlayAsync(int customerId, int gameId, PlayRequest request)
    {
        int minutes = request.Minutes ?? 0; // missing minutes -> same 400 as 0
        if (minutes < MinPlayMinutes || minutes > MaxPlayMinutes)
        {
            throw ApiException.BadRequest($"minutes must be between {MinPlayMinutes} and {MaxPlayMinutes}");
        }

        await EnsureCustomerExistsAsync(customerId);

        // One UPDATE ... SET playtime_minutes = playtime_minutes + @minutes: the database does the addition,
        // so two plays at the same time cannot overwrite each other (no read-then-write gap).
        int updated = await db.GameListEntries
            .Where(e => e.CustomerId == customerId && e.GameId == gameId)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.PlaytimeMinutes, e => e.PlaytimeMinutes + minutes));
        if (updated == 0)
        {
            throw ApiException.NotFound($"Game {gameId} is not in your Game List");
        }

        // Read the row back to return the new total and the refund status after playing.
        var entry = await db.GameListEntries.AsNoTracking()
            .Include(e => e.Game)
            .FirstOrDefaultAsync(e => e.CustomerId == customerId && e.GameId == gameId)
            // A refund could delete the row between the UPDATE and this read; then the game is no longer owned.
            ?? throw ApiException.NotFound($"Game {gameId} is not in your Game List");

        return ToDto(entry, time.GetUtcNow().UtcDateTime);
    }

    // UC-03 1a / UC-04 1a: an unknown customer is 404, not an empty list.
    private async Task EnsureCustomerExistsAsync(int customerId)
    {
        bool exists = await db.Customers.AnyAsync(c => c.Id == customerId);
        if (!exists)
        {
            throw ApiException.NotFound($"Customer {customerId} not found");
        }
    }

    // Manual mapping; IsRefundable uses the same pure rule as the refund itself (UC-05).
    private static GameListEntryDto ToDto(GameListEntry entry, DateTime now)
    {
        bool isRefundable = RefundRule.Check(entry.AddedAt, now, entry.PlaytimeMinutes).IsAllowed;
        return new GameListEntryDto(
            entry.GameId,
            entry.Game!.Title,
            entry.AddedAt,
            entry.PlaytimeMinutes,
            RefundRule.Deadline(entry.AddedAt),
            isRefundable);
    }
}
