// Tests layer: S2 API tests for UC-03 Game List and UC-04 play (E09, E10) on gamestore_test.
// "Now" is the real clock (TimeProvider.System); the seeded game 1 was bought on 10 Nov 2026, so it is always past its 14-day window.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GameStore.DataAccessLayer;
using GameStore.DataAccessLayer.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace GameStore.Tests;

[Collection("Database")]
public class GameListApiTests
{
    // Buys one game for customer 1 inside the test, so the 14-day window starts now. Each test uses its own game id (6-9).
    private static async Task BuyForSomchai(HttpClient client, int gameId)
    {
        var response = await client.PostAsJsonAsync("/api/customers/1/orders", new { gameIds = new[] { gameId } },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static Task<HttpResponseMessage> Play(HttpClient client, int customerId, int gameId, object body) =>
        client.PostAsJsonAsync($"/api/customers/{customerId}/game-list/{gameId}:play", body, TestContext.Current.CancellationToken);

    private static async Task<string> Detail(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return problem.GetProperty("detail").GetString() ?? "";
    }

    [Fact]
    public async Task Game_list_of_customer_1_contains_seeded_game_1_and_it_is_not_refundable()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var list = await client.GetFromJsonAsync<JsonElement>("/api/customers/1/game-list", TestContext.Current.CancellationToken);

        JsonElement? game1 = null;
        foreach (var entry in list.EnumerateArray())
        {
            if (entry.GetProperty("gameId").GetInt32() == 1) game1 = entry;
        }
        Assert.NotNull(game1);
        Assert.Equal(45, game1.Value.GetProperty("playtimeMinutes").GetInt32());
        Assert.False(game1.Value.GetProperty("isRefundable").GetBoolean());
        Assert.Equal(game1.Value.GetProperty("addedAt").GetDateTime().AddDays(14), game1.Value.GetProperty("refundDeadline").GetDateTime());
    }

    [Fact]
    public async Task Game_list_of_a_customer_with_no_games_is_an_empty_array()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/customers/3/game-list", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(0, list.GetArrayLength());
    }

    [Fact]
    public async Task Game_list_of_an_unknown_customer_returns_404()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/customers/999/game-list", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Customer 999 not found", await Detail(response));
    }

    [Fact]
    public async Task Playing_twice_adds_the_minutes_together()
    {
        TestDatabase.SkipIfUnavailable();
        var ct = TestContext.Current.CancellationToken;
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        await BuyForSomchai(client, 6);

        var first = await Play(client, 1, 6, new { minutes = 30 });
        var second = await Play(client, 1, 6, new { minutes = 15 });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(30, (await first.Content.ReadFromJsonAsync<JsonElement>(ct)).GetProperty("playtimeMinutes").GetInt32());
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var entry = await second.Content.ReadFromJsonAsync<JsonElement>(ct);
        Assert.Equal(45, entry.GetProperty("playtimeMinutes").GetInt32());
        Assert.Equal(6, entry.GetProperty("gameId").GetInt32());
        Assert.True(entry.GetProperty("isRefundable").GetBoolean());
    }

    [Fact]
    public async Task Playing_up_to_120_minutes_makes_the_game_not_refundable()
    {
        TestDatabase.SkipIfUnavailable();
        var ct = TestContext.Current.CancellationToken;
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        await BuyForSomchai(client, 7);

        var at119 = await (await Play(client, 1, 7, new { minutes = 119 })).Content.ReadFromJsonAsync<JsonElement>(ct);
        var at120 = await (await Play(client, 1, 7, new { minutes = 1 })).Content.ReadFromJsonAsync<JsonElement>(ct);

        Assert.Equal(119, at119.GetProperty("playtimeMinutes").GetInt32());
        Assert.True(at119.GetProperty("isRefundable").GetBoolean());
        Assert.Equal(120, at120.GetProperty("playtimeMinutes").GetInt32());
        Assert.False(at120.GetProperty("isRefundable").GetBoolean());

        // E09 shows the same status.
        var list = await client.GetFromJsonAsync<JsonElement>("/api/customers/1/game-list", ct);
        JsonElement? game7 = null;
        foreach (var entry in list.EnumerateArray())
        {
            if (entry.GetProperty("gameId").GetInt32() == 7) game7 = entry;
        }
        Assert.NotNull(game7); // fails loudly if the entry is missing, instead of passing on an empty loop
        Assert.False(game7.Value.GetProperty("isRefundable").GetBoolean());

        // The list is newest first: addedAt never goes up from one entry to the next.
        DateTime? previous = null;
        foreach (var entry in list.EnumerateArray())
        {
            var addedAt = entry.GetProperty("addedAt").GetDateTime();
            if (previous != null) Assert.True(addedAt <= previous.Value);
            previous = addedAt;
        }
    }

    [Fact]
    public async Task Ten_parallel_plays_of_10_minutes_add_up_to_100()
    {
        TestDatabase.SkipIfUnavailable();
        var ct = TestContext.Current.CancellationToken;
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        await BuyForSomchai(client, 8);

        var plays = Enumerable.Range(0, 10).Select(_ => Play(client, 1, 8, new { minutes = 10 })).ToArray();
        var responses = await Task.WhenAll(plays);

        foreach (var response in responses) Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await client.GetFromJsonAsync<JsonElement>("/api/customers/1/game-list", ct);
        foreach (var entry in list.EnumerateArray())
        {
            if (entry.GetProperty("gameId").GetInt32() == 8)
                Assert.Equal(100, entry.GetProperty("playtimeMinutes").GetInt32());
        }
    }

    private static void SetStatus(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory, int gameId, GameStatus status)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GameStoreDbContext>();
        db.Games.Single(g => g.Id == gameId).Status = status;
        db.SaveChanges();
    }

    [Fact]
    public async Task A_game_unlisted_after_purchase_stays_in_the_game_list_and_can_be_played()
    {
        TestDatabase.SkipIfUnavailable();
        var ct = TestContext.Current.CancellationToken;
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        await BuyForSomchai(client, 9);

        // D12: the seller takes the game off sale; owners keep it.
        SetStatus(factory, 9, GameStatus.Unlisted);

        try
        {
            var list = await client.GetFromJsonAsync<JsonElement>("/api/customers/1/game-list", ct);
            var ids = list.EnumerateArray().Select(e => e.GetProperty("gameId").GetInt32()).ToList();
            Assert.Contains(9, ids);
            var play = await Play(client, 1, 9, new { minutes = 5 });
            Assert.Equal(HttpStatusCode.OK, play.StatusCode);
        }
        finally
        {
            SetStatus(factory, 9, GameStatus.OnSale); // other tests count on-sale games in the shared database
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1441)]
    [InlineData(-5)]
    public async Task Playing_with_minutes_out_of_range_returns_400(int minutes)
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var response = await Play(client, 1, 1, new { minutes });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("minutes must be between 1 and 1440", await Detail(response));
    }

    [Fact]
    public async Task Playing_with_minutes_missing_returns_400()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var response = await Play(client, 1, 1, new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("minutes must be between 1 and 1440", await Detail(response));
    }

    [Fact]
    public async Task Playing_a_game_not_owned_returns_404()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var response = await Play(client, 2, 5, new { minutes = 10 }); // customer 2 owns nothing

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Game 5 is not in your Game List", await Detail(response));
    }

    [Fact]
    public async Task Playing_for_an_unknown_customer_returns_404()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var response = await Play(client, 999, 1, new { minutes = 10 });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Customer 999 not found", await Detail(response));
    }
}
