// Data Access layer: fixed seed data (fictional names, fixed UTC timestamps) used by HasData.
using GameStore.DataAccessLayer.Entities;
using Microsoft.EntityFrameworkCore;

namespace GameStore.DataAccessLayer;

public static class SeedData
{
    // Fixed instants only (never DateTime.UtcNow): seed must be identical on every machine.
    private static DateTime Utc(int year, int month, int day, int hour = 3) =>
        new DateTime(year, month, day, hour, 0, 0, DateTimeKind.Utc);

    // Npgsql migrations reset identity sequences after HasData (setval), so the first real order gets id 2 and does not collide.
    /// <summary>Adds all seed rows to the model (called from OnModelCreating).</summary>
    public static void Apply(ModelBuilder b)
    {
        SeedBank(b);
        SeedPeople(b);
        SeedGenres(b);
        SeedGames(b);
        SeedPastPurchase(b);
    }

    private static void SeedBank(ModelBuilder b)
    {
        // Customer 1 well funded, customer 2 low balance, customer 3 frozen.
        b.Entity<BankAccount>().HasData(
            new BankAccount { AccountNo = "123-4-56789-0", OwnerName = "Somchai Jaidee", Balance = 20000.00m, IsFrozen = false },
            new BankAccount { AccountNo = "234-5-67890-1", OwnerName = "Malee Sukjai", Balance = 50.00m, IsFrozen = false },
            new BankAccount { AccountNo = "345-6-78901-2", OwnerName = "Preecha Rungrueang", Balance = 5000.00m, IsFrozen = true });
    }

    private static void SeedPeople(ModelBuilder b)
    {
        b.Entity<Customer>().HasData(
            new Customer { Id = 1, DisplayName = "Somchai", Email = "somchai@example.com", BankAccountNo = "123-4-56789-0", CreatedAt = Utc(2026, 11, 1) },
            new Customer { Id = 2, DisplayName = "Malee", Email = "malee@example.com", BankAccountNo = "234-5-67890-1", CreatedAt = Utc(2026, 11, 2) },
            new Customer { Id = 3, DisplayName = "Preecha", Email = "preecha@example.com", BankAccountNo = "345-6-78901-2", CreatedAt = Utc(2026, 11, 3) });

        b.Entity<Seller>().HasData(
            new Seller { Id = 1, DisplayName = "Moonlit Pixel Studio", Email = "hello@moonlitpixel.example", CreatedAt = Utc(2026, 10, 15) },
            new Seller { Id = 2, DisplayName = "Copper Kettle Games", Email = "contact@copperkettle.example", CreatedAt = Utc(2026, 10, 16) });

        // Interests drive recommendations (D9).
        b.Entity<CustomerInterest>().HasData(
            new CustomerInterest { CustomerId = 1, GenreId = 3 },
            new CustomerInterest { CustomerId = 1, GenreId = 4 },
            new CustomerInterest { CustomerId = 2, GenreId = 1 },
            new CustomerInterest { CustomerId = 2, GenreId = 2 },
            new CustomerInterest { CustomerId = 3, GenreId = 7 });
    }

    private static void SeedGenres(ModelBuilder b)
    {
        b.Entity<Genre>().HasData(
            new Genre { Id = 1, Name = "Action" },
            new Genre { Id = 2, Name = "RPG" },
            new Genre { Id = 3, Name = "Strategy" },
            new Genre { Id = 4, Name = "Puzzle" },
            new Genre { Id = 5, Name = "Simulation" },
            new Genre { Id = 6, Name = "Adventure" },
            new Genre { Id = 7, Name = "Racing" },
            new Genre { Id = 8, Name = "Horror" });
    }

    // Helper to keep the game list short: one row per game.
    private static Game G(int id, int sellerId, string title, string? description, decimal price,
        GameStatus status, DateOnly? release, int createdDay) =>
        new Game
        {
            Id = id, SellerId = sellerId, Title = title, Description = description, Price = price,
            Status = status, ReleaseDate = release, CreatedAt = Utc(2026, 11, createdDay, 4)
        };

    private static void SeedGames(ModelBuilder b)
    {
        var sale = GameStatus.OnSale;
        b.Entity<Game>().HasData(
            // Seller 1: Moonlit Pixel Studio (games 1-9)
            G(1, 1, "Starfall Tactics", "Turn-based strategy among drifting space stations.", 459.00m, sale, new DateOnly(2026, 9, 20), 1),
            G(2, 1, "Lantern Keeper", "Light puzzles in a sleepy lighthouse town.", 199.00m, sale, new DateOnly(2026, 9, 25), 1),
            G(3, 1, "Crimson Hollow", "Survive the night in an abandoned orchard house.", 329.00m, sale, new DateOnly(2026, 10, 5), 2),
            G(4, 1, "Drift Meadow", "Relaxed kart racing across rolling hills.", 279.00m, sale, new DateOnly(2026, 10, 12), 2),
            G(5, 1, "Ember Blade Chronicles", "Story-driven role-playing with a forge at its heart.", 890.00m, sale, new DateOnly(2026, 10, 20), 3),
            G(6, 1, "Tiny Harbor Tycoon", "Build and manage a small fishing harbor.", 349.00m, sale, new DateOnly(2026, 10, 28), 3),
            G(7, 1, "Paper Fox Run", "Fast side-scrolling action with folded paper foes.", 159.00m, sale, new DateOnly(2026, 11, 1), 4),
            G(8, 1, "Tidal Cipher", "Decode ocean currents in a puzzle adventure.", 249.00m, sale, new DateOnly(2026, 11, 8), 4),
            G(9, 1, "Quiet Orbit", null, 129.00m, sale, null, 5),
            // Seller 2: Copper Kettle Games (games 10-18)
            G(10, 2, "Kettle Kingdoms", "Brew, trade and expand your tea empire.", 399.00m, sale, new DateOnly(2026, 9, 30), 1),
            G(11, 2, "Rustbound Racers", "Salvage-yard cars, no brakes, lots of sparks.", 299.00m, sale, new DateOnly(2026, 10, 8), 2),
            G(12, 2, "Moss and Mortar", "Cozy city builder grown from living walls.", 369.00m, sale, new DateOnly(2026, 10, 15), 2),
            G(13, 2, "Hollow Lantern Inn", "Run an inn for ghosts and keep them happy.", 219.00m, sale, new DateOnly(2026, 10, 22), 3),
            G(14, 2, "Gearwing Skirmish", "Arcade dogfights with clockwork planes.", 189.00m, sale, new DateOnly(2026, 11, 3), 3),
            G(15, 2, "Sunken Atlas", "Explore drowned cities with a mapmaker's tools.", 559.00m, sale, new DateOnly(2026, 11, 10), 4),
            G(16, 2, "Thread of Embers", "Tactical role-playing with a stitched magic system.", 679.00m, sale, new DateOnly(2026, 11, 15), 4),
            G(17, 2, "Old Clockwork Maze", "Classic maze puzzler, withdrawn from the store.", 99.00m, GameStatus.Unlisted, new DateOnly(2026, 8, 1), 1),
            // Game 18 is the Draft game: no release date, not on sale yet.
            G(18, 2, "Nightbloom Garden", "Work in progress: a gardening horror story.", 149.00m, GameStatus.Draft, null, 6));

        // Genre links (game_id, genre_id). Genres: 1 Action, 2 RPG, 3 Strategy, 4 Puzzle, 5 Simulation, 6 Adventure, 7 Racing, 8 Horror.
        int[][] links =
        {
            new[] { 1, 3 }, new[] { 2, 4 }, new[] { 3, 8 }, new[] { 3, 6 }, new[] { 4, 7 }, new[] { 5, 2 }, new[] { 5, 6 },
            new[] { 6, 5 }, new[] { 6, 3 }, new[] { 7, 1 }, new[] { 8, 4 }, new[] { 8, 6 }, new[] { 9, 6 }, new[] { 9, 5 },
            new[] { 10, 3 }, new[] { 10, 5 }, new[] { 11, 7 }, new[] { 11, 1 }, new[] { 12, 5 }, new[] { 12, 3 },
            new[] { 13, 8 }, new[] { 13, 5 }, new[] { 14, 1 }, new[] { 15, 6 }, new[] { 15, 4 }, new[] { 16, 2 }, new[] { 16, 3 },
            new[] { 17, 4 }, new[] { 18, 8 }, new[] { 18, 5 }
        };
        foreach (var link in links)
        {
            b.Entity<GameGenre>().HasData(new GameGenre { GameId = link[0], GenreId = link[1] });
        }
    }

    // Customer 1 bought game 1 on 10 Nov 2026 (23 days before 3 Dec 2026): the "refund too late" demo.
    private static void SeedPastPurchase(ModelBuilder b)
    {
        var deposited = Utc(2026, 11, 1, 5);
        var bought = Utc(2026, 11, 10, 9);

        b.Entity<BankTransaction>().HasData(
            new BankTransaction { Id = 1, AccountNo = "123-4-56789-0", Type = BankTransactionType.Credit, Amount = 20459.00m, Reference = "DEPOSIT", CreatedAt = deposited },
            new BankTransaction { Id = 2, AccountNo = "123-4-56789-0", Type = BankTransactionType.Debit, Amount = 459.00m, Reference = "ORDER-1", CreatedAt = bought });
        b.Entity<Order>().HasData(
            new Order { Id = 1, CustomerId = 1, OrderedAt = bought, TotalAmount = 459.00m });
        b.Entity<OrderItem>().HasData(
            new OrderItem { Id = 1, OrderId = 1, GameId = 1, UnitPrice = 459.00m, RefundedAt = null });
        // Only 45 minutes played, so the single reason to reject a refund is the 14-day window.
        b.Entity<GameListEntry>().HasData(
            new GameListEntry { Id = 1, CustomerId = 1, GameId = 1, OrderItemId = 1, AddedAt = bought, PlaytimeMinutes = 45 });
    }
}
