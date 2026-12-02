// Tests layer: creates the separate 'gamestore_test' database once per test run and builds API test hosts on it.
using GameStore.DataAccessLayer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace GameStore.Tests;

/// <summary>Owns the test database: reads the local connection string, swaps the database name, resets it once per run.</summary>
public static class TestDatabase
{
    private const string TestDatabaseName = "gamestore_test";
    private static readonly Lazy<string?> SkipReasonLazy = new(Prepare);

    /// <summary>Connection string of the test database (only valid when SkipReason is null).</summary>
    public static string ConnectionString { get; private set; } = "";

    /// <summary>Null when the database is ready; otherwise the reason DB tests must be skipped.</summary>
    public static string? SkipReason => SkipReasonLazy.Value;

    /// <summary>Skips the current test (with a clear message) when the local PostgreSQL is not reachable.</summary>
    public static void SkipIfUnavailable()
    {
        if (SkipReason is not null)
            Assert.Skip(SkipReason);
    }

    /// <summary>Creates an API host (WebApplicationFactory) that uses the test database instead of 'gamestore'.</summary>
    public static WebApplicationFactory<Program> CreateFactory()
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Development");
            host.ConfigureServices(services =>
            {
                // Replace the DbContext registration made in Program.cs so the API talks to gamestore_test.
                services.RemoveAll<DbContextOptions<GameStoreDbContext>>();
                services.AddDbContext<GameStoreDbContext>(o => o.UseNpgsql(ConnectionString));
            });
        });
    }

    // Runs once: find the dev connection string, point it at gamestore_test, drop + migrate.
    private static string? Prepare()
    {
        try
        {
            var baseConnection = ReadDevConnectionString();
            var builder = new NpgsqlConnectionStringBuilder(baseConnection) { Database = TestDatabaseName, Timeout = 5 };
            ConnectionString = builder.ConnectionString;

            using var db = new GameStoreDbContext(
                new DbContextOptionsBuilder<GameStoreDbContext>().UseNpgsql(ConnectionString).Options);
            db.Database.EnsureDeleted();
            db.Database.Migrate();
            return null;
        }
        catch (Exception ex)
        {
            return "PostgreSQL test database not available, skipping DB tests: " + ex.Message;
        }
    }

    // Same files and order as the API: appsettings.Development.json, then the git-ignored .local.json override.
    private static string ReadDevConnectionString()
    {
        var folder = FindApiProjectFolder();
        var config = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(folder, "appsettings.Development.json"), optional: false)
            .AddJsonFile(Path.Combine(folder, "appsettings.Development.local.json"), optional: true)
            .Build();
        return config.GetConnectionString("GameStore")
            ?? throw new InvalidOperationException("ConnectionStrings:GameStore not found.");
    }

    // Walk up from the test binaries until GameStore.sln is found, then go to the API project folder.
    private static string FindApiProjectFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "GameStore.sln")))
            dir = dir.Parent;
        if (dir is null)
            throw new DirectoryNotFoundException("GameStore.sln not found above " + AppContext.BaseDirectory);
        return Path.Combine(dir.FullName, "src", "GameStore.DomainLayer");
    }
}
