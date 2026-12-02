// Tests layer: S0 smoke test - migrations apply to gamestore_test and the seed data has the expected counts.
using GameStore.DataAccessLayer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameStore.Tests;

public class SeedSmokeTests
{
    [Fact]
    public void Migrations_apply_and_seed_counts_are_correct()
    {
        TestDatabase.SkipIfUnavailable();

        // The API host runs against gamestore_test; resolving the DbContext proves the app wiring works too.
        using var factory = TestDatabase.CreateFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GameStoreDbContext>();

        Assert.Equal(18, db.Games.Count());
        Assert.Equal(8, db.Genres.Count());
        Assert.Equal(3, db.Customers.Count());
        Assert.Equal(3, db.BankAccounts.Count());
    }
}
