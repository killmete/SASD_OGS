// Tests layer: S4 API tests for UC-06 interests and recommendations (E04, E05, E06, D9) on gamestore_test.
// Assertions are property-based (other tests buy games and add seller games); every test restores the seed interests.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace GameStore.Tests;

[Collection("Database")]
public class RecommendationApiTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Task<HttpResponseMessage> PutInterests(HttpClient client, int customerId, object body) =>
        client.PutAsJsonAsync($"/api/customers/{customerId}/interests", body, Ct);

    private static async Task<JsonElement> Recommended(HttpClient client, int customerId) =>
        await client.GetFromJsonAsync<JsonElement>($"/api/customers/{customerId}/recommended-games", Ct);

    private static async Task<List<int>> InterestsOf(HttpClient client, int customerId)
    {
        var customer = await client.GetFromJsonAsync<JsonElement>($"/api/customers/{customerId}", Ct);
        return customer.GetProperty("interestGenreIds").EnumerateArray().Select(g => g.GetInt32()).ToList();
    }

    private static async Task RestoreSeedInterests(HttpClient client)
    {
        await PutInterests(client, 1, new { genreIds = new[] { 3, 4 } });
        await PutInterests(client, 2, new { genreIds = new[] { 1, 2 } });
        await PutInterests(client, 3, new { genreIds = new[] { 7 } });
    }

    // Counts how many of the game's genre names belong to the interest genres.
    private static int Matches(JsonElement game, List<string> interestNames) =>
        game.GetProperty("genres").EnumerateArray().Count(g => interestNames.Contains(g.GetString()!));

    private static async Task<Dictionary<int, string>> GenreNames(HttpClient client)
    {
        var genres = await client.GetFromJsonAsync<JsonElement>("/api/genres", Ct);
        return genres.EnumerateArray().ToDictionary(g => g.GetProperty("id").GetInt32(), g => g.GetProperty("name").GetString()!);
    }

    [Fact]
    public async Task Put_interests_replaces_all_and_customer_endpoint_shows_the_new_set()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        try
        {
            var response = await PutInterests(client, 3, new { genreIds = new[] { 5, 2 } });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var genres = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
            Assert.Equal(new[] { 2, 5 }, genres.EnumerateArray().Select(g => g.GetProperty("id").GetInt32()).ToArray());
            Assert.Equal(new List<int> { 2, 5 }, (await InterestsOf(client, 3)).Order().ToList());

            await PutInterests(client, 3, new { genreIds = new[] { 4 } });
            Assert.Equal(new List<int> { 4 }, await InterestsOf(client, 3));
        }
        finally { await RestoreSeedInterests(client); }
    }

    [Fact]
    public async Task Duplicate_unknown_or_missing_genre_ids_return_400_and_keep_old_interests()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        try
        {
            var duplicate = await PutInterests(client, 3, new { genreIds = new[] { 2, 2 } });
            var unknown = await PutInterests(client, 3, new { genreIds = new[] { 1, 999 } });
            var missing = await PutInterests(client, 3, new { });

            Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
            Assert.Equal(new List<int> { 7 }, await InterestsOf(client, 3));
        }
        finally { await RestoreSeedInterests(client); }
    }

    [Fact]
    public async Task Unknown_customer_returns_404_for_both_interests_and_recommendations()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var put = await PutInterests(client, 999, new { genreIds = new[] { 1 } });
        var get = await client.GetAsync("/api/customers/999/recommended-games", Ct);

        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task Empty_interests_clear_the_set_and_recommendations_become_an_empty_array()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        try
        {
            var response = await PutInterests(client, 3, new { genreIds = new int[0] });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Empty(await InterestsOf(client, 3));
            Assert.Equal(0, (await Recommended(client, 3)).GetArrayLength());
        }
        finally { await RestoreSeedInterests(client); }
    }

    [Fact]
    public async Task Recommendations_follow_D9_on_sale_matching_genre_not_owned_sorted_and_at_most_10()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var names = await GenreNames(client);
        var interestNames = new List<string> { names[3], names[4] };

        var recommended = await Recommended(client, 1);

        var games = recommended.EnumerateArray().ToList();
        Assert.InRange(games.Count, 1, 10);
        var ownedIds = (await client.GetFromJsonAsync<JsonElement>("/api/customers/1/game-list", Ct))
            .EnumerateArray().Select(e => e.GetProperty("gameId").GetInt32()).ToList();
        var onSaleIds = (await client.GetFromJsonAsync<JsonElement>("/api/games", Ct))
            .EnumerateArray().Select(g => g.GetProperty("id").GetInt32()).ToList();
        foreach (var game in games)
        {
            Assert.Contains(game.GetProperty("id").GetInt32(), onSaleIds);
            Assert.DoesNotContain(game.GetProperty("id").GetInt32(), ownedIds);
            Assert.True(Matches(game, interestNames) >= 1);
        }
        var matchCounts = games.Select(g => Matches(g, interestNames)).ToList();
        Assert.Equal(matchCounts.OrderByDescending(m => m).ToList(), matchCounts);
    }

    [Fact]
    public async Task A_game_matching_two_interest_genres_ranks_above_games_matching_one()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var names = await GenreNames(client);
        var (gameId, _) = await SellerTestHelpers.AddGame(client, 2, 5.00m, new[] { 6, 7 });
        try
        {
            await SellerTestHelpers.Publish(client, 2, gameId);
            await PutInterests(client, 3, new { genreIds = new[] { 6, 7 } });

            var games = (await Recommended(client, 3)).EnumerateArray().ToList();

            var interestNames = new List<string> { names[6], names[7] };
            var counts = games.Select(g => Matches(g, interestNames)).ToList();
            Assert.Equal(counts.OrderByDescending(m => m).ToList(), counts);
            var position = games.FindIndex(g => g.GetProperty("id").GetInt32() == gameId);
            Assert.True(position >= 0, "the new two-genre game should be recommended");
            Assert.Equal(2, counts[position]);
        }
        finally
        {
            await SellerTestHelpers.TakeOffSale(client, 2, gameId);
            await RestoreSeedInterests(client);
        }
    }

    [Fact]
    public async Task A_bought_game_disappears_from_recommendations()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (gameId, _) = await SellerTestHelpers.AddGame(client, 2, 5.00m, new[] { 6, 7 });
        try
        {
            await SellerTestHelpers.Publish(client, 2, gameId);
            await PutInterests(client, 1, new { genreIds = new[] { 6, 7 } });
            await client.PostAsJsonAsync("/api/bank/accounts/123-4-56789-0:deposit", new { amount = 100.00m }, Ct);
            var before = (await Recommended(client, 1)).EnumerateArray().Select(g => g.GetProperty("id").GetInt32()).ToList();

            var buy = await client.PostAsJsonAsync("/api/customers/1/orders", new { gameIds = new[] { gameId } }, Ct);

            Assert.Contains(gameId, before);
            Assert.Equal(HttpStatusCode.Created, buy.StatusCode);
            var after = (await Recommended(client, 1)).EnumerateArray().Select(g => g.GetProperty("id").GetInt32()).ToList();
            Assert.DoesNotContain(gameId, after);
        }
        finally
        {
            await SellerTestHelpers.TakeOffSale(client, 2, gameId);
            await RestoreSeedInterests(client);
        }
    }
}
