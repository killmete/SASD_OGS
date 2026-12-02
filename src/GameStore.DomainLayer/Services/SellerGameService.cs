// Domain Layer (service): a seller adds, edits, publishes and unlists its own games (UC-11, UC-12). Sales are in SellerSalesService.
using GameStore.DataAccessLayer;
using GameStore.DataAccessLayer.Entities;
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Errors;
using Microsoft.EntityFrameworkCore;

namespace GameStore.DomainLayer.Services;

/// <summary>
/// Seller game management. A seller only ever sees and changes its own games: every lookup filters on
/// game id AND seller id, so another seller's game is simply "not found" (D10).
/// </summary>
public class SellerGameService(GameStoreDbContext db, TimeProvider time)
{
    // games.title is varchar(150) (erd.dbml).
    public const int MaxTitleLength = 150;
    // games.price is numeric(12,2): 10 digits before the point. A bigger value would be a database error (500), so reject it as 400.
    public const decimal MaxPrice = 9_999_999_999.99m;

    /// <summary>All games of the seller in every status, ordered by id (E13).</summary>
    public async Task<List<SellerGameDto>> GetGamesAsync(int sellerId)
    {
        await EnsureSellerExistsAsync(sellerId);

        var games = await db.Games.AsNoTracking()
            .Include(g => g.GameGenres)
            .Where(g => g.SellerId == sellerId)
            .OrderBy(g => g.Id)
            .ToListAsync();
        return games.Select(ToDto).ToList();
    }

    /// <summary>Adds a new game for the seller. A new game is always Draft, so it is not in the store yet (E14, UC-11).</summary>
    public async Task<SellerGameDto> AddGameAsync(int sellerId, SaveGameRequest request)
    {
        await EnsureSellerExistsAsync(sellerId);
        List<int> genreIds = await ValidateAsync(request);

        DateTime utcNow = time.GetUtcNow().UtcDateTime;
        // PostgreSQL keeps microseconds (1 tick = 0.1 µs): cut the rest so this response and later reads show the same time.
        DateTime now = new DateTime(utcNow.Ticks - utcNow.Ticks % 10, DateTimeKind.Utc);

        var game = new Game
        {
            SellerId = sellerId,
            Title = request.Title!.Trim(),
            Description = request.Description,
            Price = request.Price,
            Status = GameStatus.Draft,
            ReleaseDate = request.ReleaseDate,
            CreatedAt = now
        };
        foreach (int genreId in genreIds)
        {
            game.GameGenres.Add(new GameGenre { GenreId = genreId });
        }

        db.Games.Add(game);
        // One SaveChanges inserts the game and its game_genres rows together (all or nothing).
        await db.SaveChangesAsync();
        return ToDto(game);
    }

    /// <summary>
    /// Edits title, description, price, release date and genres (replaced as a whole set). Status never changes here (E15, UC-12, D11).
    /// A new price only affects later purchases: past order_items keep the unit_price that was paid.
    /// </summary>
    public async Task<SellerGameDto> EditGameAsync(int sellerId, int gameId, SaveGameRequest request)
    {
        Game game = await FindOwnGameAsync(sellerId, gameId);
        List<int> genreIds = await ValidateAsync(request);

        game.Title = request.Title!.Trim();
        game.Description = request.Description;
        game.Price = request.Price;
        game.ReleaseDate = request.ReleaseDate;
        ReplaceGenres(game, genreIds);

        // One SaveChanges updates the game and its game_genres rows together (all or nothing).
        await db.SaveChangesAsync();
        return ToDto(game);
    }

    /// <summary>Draft or Unlisted -> OnSale. Needs at least one genre (E16, UC-12, D12).</summary>
    public async Task<SellerGameDto> PublishAsync(int sellerId, int gameId)
    {
        Game game = await FindOwnGameAsync(sellerId, gameId);

        if (game.Status == GameStatus.OnSale)
        {
            throw ApiException.BusinessRule("Game is already on sale");
        }
        // A game on sale must be findable by genre and recommendable by interest (O2).
        if (game.GameGenres.Count == 0)
        {
            throw ApiException.BusinessRule("A game needs at least one genre before publishing");
        }

        game.Status = GameStatus.OnSale;
        await db.SaveChangesAsync();
        return ToDto(game);
    }

    /// <summary>OnSale -> Unlisted: hidden from the store, but owners keep it in their Game List (E17, UC-12, D12).</summary>
    public async Task<SellerGameDto> UnlistAsync(int sellerId, int gameId)
    {
        Game game = await FindOwnGameAsync(sellerId, gameId);

        if (game.Status != GameStatus.OnSale)
        {
            throw ApiException.BusinessRule("Only on-sale games can be unlisted");
        }

        game.Status = GameStatus.Unlisted;
        await db.SaveChangesAsync();
        return ToDto(game);
    }

    // UC-11 extension 1a: unknown seller -> 404.
    private async Task EnsureSellerExistsAsync(int sellerId)
    {
        bool sellerExists = await db.Sellers.AnyAsync(s => s.Id == sellerId);
        if (!sellerExists)
        {
            throw ApiException.NotFound($"Seller {sellerId} not found");
        }
    }

    // D10: one query on game id AND seller id. Another seller's game gives the same 404 as a missing game.
    private async Task<Game> FindOwnGameAsync(int sellerId, int gameId)
    {
        return await db.Games
            .Include(g => g.GameGenres)
            .FirstOrDefaultAsync(g => g.Id == gameId && g.SellerId == sellerId)
            ?? throw ApiException.NotFound($"Game {gameId} not found for seller {sellerId}");
    }

    // UC-11 step 2: checks the request (400 on any problem) and returns the genre ids to save.
    private async Task<List<int>> ValidateAsync(SaveGameRequest request)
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

    // Replace-all: remove genres that are not wanted any more, add the new ones. Unchanged rows stay as they are.
    private static void ReplaceGenres(Game game, List<int> genreIds)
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

    // Manual mapping of a game (with its GameGenres loaded) to the seller's DTO.
    private static SellerGameDto ToDto(Game game)
    {
        var genreIds = game.GameGenres.Select(gg => gg.GenreId).OrderBy(id => id).ToList();
        return new SellerGameDto(
            game.Id, game.Title, game.Description, game.Price, game.Status, game.ReleaseDate, genreIds, game.CreatedAt);
    }
}
