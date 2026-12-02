// Domain Layer (service): store front and customer profile - genres, game search, game details, customer (UC-01, UC-06).
using GameStore.DataAccessLayer;
using GameStore.DataAccessLayer.Entities;
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Errors;
using Microsoft.EntityFrameworkCore;

namespace GameStore.DomainLayer.Services;

/// <summary>Read-only queries of the store. Customers only ever see OnSale games here (D15).</summary>
public class GameSearchService(GameStoreDbContext db)
{
    // Fixed page size (D20): the client cannot choose it.
    public const int PageSize = 20;

    /// <summary>All genres ordered by id (E01).</summary>
    public async Task<List<GenreDto>> GetGenresAsync()
    {
        return await db.Genres.AsNoTracking()
            .OrderBy(g => g.Id)
            .Select(g => new GenreDto(g.Id, g.Name))
            .ToListAsync();
    }

    /// <summary>Searches OnSale games by title (ILIKE), genre and price range; 20 per page ordered by title (E02).</summary>
    public async Task<List<GameSummaryDto>> SearchGamesAsync(
        string? search, int? genreId, decimal? minPrice, decimal? maxPrice, int page)
    {
        ValidateSearch(minPrice, maxPrice, page);

        // Very large page numbers cannot contain games; this also stops (page - 1) * 20 from overflowing.
        if (page - 1 > int.MaxValue / PageSize)
        {
            return new List<GameSummaryDto>();
        }

        var query = db.Games.AsNoTracking().Where(g => g.Status == GameStatus.OnSale);

        if (!string.IsNullOrWhiteSpace(search))
        {
            // ILIKE = case-insensitive LIKE (D20). % and _ typed by the user are escaped so they match literally.
            string pattern = "%" + EscapeLikePattern(search.Trim()) + "%";
            query = query.Where(g => EF.Functions.ILike(g.Title, pattern, "\\"));
        }
        if (genreId != null)
        {
            // An unknown genre id simply matches nothing (UC-01 2b), so no error here.
            query = query.Where(g => g.GameGenres.Any(gg => gg.GenreId == genreId));
        }
        if (minPrice != null)
        {
            query = query.Where(g => g.Price >= minPrice);
        }
        if (maxPrice != null)
        {
            query = query.Where(g => g.Price <= maxPrice);
        }

        return await query
            .OrderBy(g => g.Title)
            .ThenBy(g => g.Id) // same title: stable order between pages
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(g => new GameSummaryDto(
                g.Id,
                g.Title,
                g.Price,
                g.GameGenres.OrderBy(gg => gg.GenreId).Select(gg => gg.Genre!.Name).ToList(),
                g.Seller!.DisplayName))
            .ToListAsync();
    }

    /// <summary>Details of one OnSale game; Draft/Unlisted or missing games are 404 (E03, D15).</summary>
    public async Task<GameDetailDto> GetGameAsync(int gameId)
    {
        var game = await db.Games.AsNoTracking()
            .Where(g => g.Id == gameId && g.Status == GameStatus.OnSale)
            .Select(g => new GameDetailDto(
                g.Id,
                g.Title,
                g.Description,
                g.Price,
                g.ReleaseDate,
                g.GameGenres.OrderBy(gg => gg.GenreId).Select(gg => new GenreDto(gg.GenreId, gg.Genre!.Name)).ToList(),
                g.SellerId,
                g.Seller!.DisplayName))
            .FirstOrDefaultAsync();

        return game ?? throw ApiException.NotFound($"Game {gameId} not found");
    }

    /// <summary>A customer with bank account number and interest genre ids (E04).</summary>
    public async Task<CustomerDto> GetCustomerAsync(int customerId)
    {
        var customer = await db.Customers.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == customerId)
            ?? throw ApiException.NotFound($"Customer {customerId} not found");

        var interestGenreIds = await db.CustomerInterests.AsNoTracking()
            .Where(ci => ci.CustomerId == customerId)
            .OrderBy(ci => ci.GenreId)
            .Select(ci => ci.GenreId)
            .ToListAsync();

        return new CustomerDto(customer.Id, customer.DisplayName, customer.Email, customer.BankAccountNo, interestGenreIds);
    }

    // UC-01 extension 2a: a bad price range or page number is invalid input (400).
    private static void ValidateSearch(decimal? minPrice, decimal? maxPrice, int page)
    {
        if (page < 1)
        {
            throw ApiException.BadRequest("page must be 1 or greater");
        }
        if (minPrice < 0 || maxPrice < 0)
        {
            throw ApiException.BadRequest("minPrice and maxPrice must not be negative");
        }
        if (minPrice > maxPrice)
        {
            throw ApiException.BadRequest("minPrice must not be greater than maxPrice");
        }
    }

    // Backslash is the escape character passed to ILike above.
    private static string EscapeLikePattern(string text)
    {
        return text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
    }
}
