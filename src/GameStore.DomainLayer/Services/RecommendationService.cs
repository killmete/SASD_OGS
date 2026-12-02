// Domain Layer (service): recommended games from the customer's chosen interests (UC-06, E06, D9).
using GameStore.DataAccessLayer;
using GameStore.DataAccessLayer.Entities;
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Errors;
using Microsoft.EntityFrameworkCore;

namespace GameStore.DomainLayer.Services;

/// <summary>
/// D9 in three plain steps: (1) load the customer's interest genre ids; (2) load candidate games from the database;
/// (3) count matching genres and sort in C#. Kept in C# on purpose so the ordering is easy to read and explain.
/// </summary>
public class RecommendationService(GameStoreDbContext db)
{
    // D9: at most 10 recommended games.
    public const int MaxRecommendations = 10;

    /// <summary>
    /// OnSale games with at least one genre in the customer's interests that the customer does not own,
    /// ordered by matching genres (desc), units sold without refunds (desc), title (asc); top 10 (E06).
    /// </summary>
    public async Task<List<GameSummaryDto>> GetRecommendedGamesAsync(int customerId)
    {
        // UC-06 extension 4a: unknown customer -> 404.
        bool customerExists = await db.Customers.AnyAsync(c => c.Id == customerId);
        if (!customerExists)
        {
            throw ApiException.NotFound($"Customer {customerId} not found");
        }

        // Step 1 (D9): the genres the customer chose. No interests -> empty list (UC-06 5a, team decision).
        List<int> interestIds = await db.CustomerInterests.AsNoTracking()
            .Where(ci => ci.CustomerId == customerId)
            .Select(ci => ci.GenreId)
            .ToListAsync();
        if (interestIds.Count == 0)
        {
            return new List<GameSummaryDto>();
        }

        // Step 2 (D9): candidates = OnSale, at least one genre in the interests, not in the customer's Game List.
        // UnitsSold counts order items that were not refunded (refunded_at is null).
        List<Candidate> candidates = await db.Games.AsNoTracking()
            .Where(g => g.Status == GameStatus.OnSale)
            .Where(g => g.GameGenres.Any(gg => interestIds.Contains(gg.GenreId)))
            .Where(g => !db.GameListEntries.Any(e => e.CustomerId == customerId && e.GameId == g.Id))
            .Select(g => new Candidate(
                g.Id,
                g.Title,
                g.Price,
                g.Seller!.DisplayName,
                g.GameGenres.OrderBy(gg => gg.GenreId).Select(gg => new GenreDto(gg.GenreId, gg.Genre!.Name)).ToList(),
                db.OrderItems.Count(oi => oi.GameId == g.Id && oi.RefundedAt == null)))
            .ToListAsync();

        // Step 3 (D9): sort by matching genres desc, then units sold desc, then title asc; keep the top 10.
        // Ordinal title comparison gives the same order on every machine; game id is a last tie-break for equal titles.
        List<Candidate> top = candidates
            .OrderByDescending(c => CountMatchingGenres(c, interestIds))
            .ThenByDescending(c => c.UnitsSold)
            .ThenBy(c => c.Title, StringComparer.Ordinal)
            .ThenBy(c => c.Id)
            .Take(MaxRecommendations)
            .ToList();

        // Manual mapping to the same GameSummaryDto the store search returns (genre names ordered by genre id).
        var result = new List<GameSummaryDto>();
        foreach (Candidate c in top)
        {
            List<string> genreNames = c.Genres.Select(genre => genre.Name).ToList();
            result.Add(new GameSummaryDto(c.Id, c.Title, c.Price, genreNames, c.SellerName));
        }
        return result;
    }

    // How many of the game's genres are in the customer's interests (D9 first sort key).
    private static int CountMatchingGenres(Candidate candidate, List<int> interestIds)
    {
        return candidate.Genres.Count(genre => interestIds.Contains(genre.Id));
    }

    // One candidate game as loaded in step 2 (internal to this service, never returned by the API).
    private record Candidate(int Id, string Title, decimal Price, string SellerName, List<GenreDto> Genres, int UnitsSold);
}
