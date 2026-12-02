// Tests layer: S1 API tests for UC-01 browse and search (E01, E02, E03) on gamestore_test.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace GameStore.Tests;

[Collection("Database")]
public class BrowseApiTests
{
    [Fact]
    public async Task Genres_returns_all_eight_genres()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var genres = await client.GetFromJsonAsync<JsonElement>("/api/genres", TestContext.Current.CancellationToken);

        Assert.Equal(8, genres.GetArrayLength());
    }

    [Fact]
    public async Task Game_list_contains_only_on_sale_games()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        // Page 1 holds 20 rows, so all 16 on-sale seed games fit on it.
        var games = await client.GetFromJsonAsync<JsonElement>("/api/games", TestContext.Current.CancellationToken);

        // Count only seeded ids (1-18): seller tests add new games (and take them off sale again), this keeps the test robust.
        var ids = games.EnumerateArray().Select(g => g.GetProperty("id").GetInt32()).Where(id => id <= 18).ToList();
        Assert.Equal(16, ids.Count);
        Assert.DoesNotContain(17, ids); // Unlisted
        Assert.DoesNotContain(18, ids); // Draft
    }

    [Fact]
    public async Task Search_is_case_insensitive()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var games = await client.GetFromJsonAsync<JsonElement>("/api/games?search=LANTERN", TestContext.Current.CancellationToken);

        var titles = games.EnumerateArray().Select(g => g.GetProperty("title").GetString()).ToList();
        Assert.Contains("Lantern Keeper", titles);
        Assert.Contains("Hollow Lantern Inn", titles);
    }

    [Fact]
    public async Task Search_never_returns_a_draft_or_unlisted_game()
    {
        TestDatabase.SkipIfUnavailable();
        var ct = TestContext.Current.CancellationToken;
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var draft = await client.GetFromJsonAsync<JsonElement>("/api/games?search=nightbloom", ct);
        var unlisted = await client.GetFromJsonAsync<JsonElement>("/api/games?search=clockwork%20maze", ct);

        Assert.Equal(0, draft.GetArrayLength());
        Assert.Equal(0, unlisted.GetArrayLength());
    }

    [Fact]
    public async Task Search_with_min_price_above_max_price_returns_400()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/games?minPrice=500&maxPrice=100", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Game_detail_of_an_on_sale_game_returns_200()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var game = await client.GetFromJsonAsync<JsonElement>("/api/games/1", TestContext.Current.CancellationToken);

        Assert.Equal("Starfall Tactics", game.GetProperty("title").GetString());
        Assert.Equal(459.00m, game.GetProperty("price").GetDecimal());
    }

    [Theory]
    [InlineData(18)] // Draft
    [InlineData(17)] // Unlisted
    [InlineData(999)] // unknown
    public async Task Game_detail_of_a_game_not_on_sale_returns_404(int gameId)
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync($"/api/games/{gameId}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Customer_and_bank_account_lookups_return_404_when_missing()
    {
        TestDatabase.SkipIfUnavailable();
        var ct = TestContext.Current.CancellationToken;
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var customer = await client.GetAsync("/api/customers/999", ct);
        var account = await client.GetAsync("/api/bank/accounts/000-0-00000-0", ct);

        Assert.Equal(HttpStatusCode.NotFound, customer.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, account.StatusCode);
    }
}
