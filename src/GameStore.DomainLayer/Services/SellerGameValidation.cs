// Domain Layer (service helper): input checks and genre replace-all for seller games (UC-11, UC-12), used by SellerGameService.
using GameStore.DataAccessLayer;
using GameStore.DataAccessLayer.Entities;
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Errors;
using Microsoft.EntityFrameworkCore;

namespace GameStore.DomainLayer.Services;

/// <summary>
/// Static helpers split out of SellerGameService to keep it short. No state: the DbContext is passed in.
/// </summary>
public static class SellerGameValidation
{
    // games.title is varchar(150) (erd.dbml).
    public const int MaxTitleLength = 150;
    // games.price is numeric(12,2): 10 digits before the point. A bigger value would be a database error (500), so reject it as 400.
    public const decimal MaxPrice = 9_999_999_999.99m;

    /// <summary>UC-11 step 2: checks the request (400 on any problem) and returns the genre ids to save.</summary>
    public static async Task<List<int>> ValidateAsync(GameStoreDbContext db, SaveGameRequest request)
    {
        string title = request.Title?.Trim() ?? "";
        if (title.Length == 0)
        {
            throw ApiException.BadRequest("title must not be empty");
        }
        if (title.Length > MaxTitleLength)
        {
            throw ApiException.BadRequest($"title must be at most {MaxTitleLength} characters");
        }

        if (request.Price <= 0)
        {
            throw ApiException.BadRequest("price must be greater than 0");
        }
        // Money is numeric(12,2): more than 2 decimals is invalid input (D3).
        if (decimal.Round(request.Price, 2) != request.Price)
        {
            throw ApiException.BadRequest("price must have at most 2 decimal places");
        }
        if (request.Price > MaxPrice)
        {
            throw ApiException.BadRequest("price must be at most 9999999999.99");
        }

        List<int> genreIds = request.GenreIds ?? new List<int>();
        if (genreIds.Distinct().Count() != genreIds.Count)
        {
            throw ApiException.BadRequest("genreIds must not contain duplicates");
        }

        var existingIds = await db.Genres.AsNoTracking()
            .Where(g => genreIds.Contains(g.Id))
            .Select(g => g.Id)
            .ToListAsync();
        foreach (int id in genreIds)
        {
            // Unknown genre id is invalid input (400), not "not found" (404): the URL itself is fine.
            if (!existingIds.Contains(id))
            {
                throw ApiException.BadRequest($"Genre {id} does not exist");
            }
        }
        return genreIds;
    }

    /// <summary>Replace-all: removes genres no longer wanted and adds new ones; unchanged rows stay as they are.</summary>
    public static void ReplaceGenres(Game game, List<int> genreIds)
    {
        game.GameGenres.RemoveAll(gg => !genreIds.Contains(gg.GenreId));
        foreach (int genreId in genreIds)
        {
            bool alreadyLinked = game.GameGenres.Any(gg => gg.GenreId == genreId);
            if (!alreadyLinked)
            {
                game.GameGenres.Add(new GameGenre { GenreId = genreId });
            }
        }
    }
}
