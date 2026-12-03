// Tests layer: T5 API tests for E15 edit: an on-sale game needs at least one genre, a Draft may have none.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static GameStore.Tests.SellerTestHelpers;

namespace GameStore.Tests;

[Collection("Database")]
public class SellerGenreRuleApiTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Editing_an_on_sale_game_with_empty_or_missing_genres_returns_400()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (id, title) = await AddGame(client, 2);
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await Publish(client, 2, id)).StatusCode);

            var empty = await client.PutAsJsonAsync($"/api/sellers/2/games/{id}",
                new { title, description = "x", price = 100.00m, releaseDate = "2026-12-01", genreIds = new int[0] }, Ct);
            var missing = await client.PutAsJsonAsync($"/api/sellers/2/games/{id}",
                new { title, description = "x", price = 100.00m, releaseDate = "2026-12-01" }, Ct);

            Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
            Assert.Equal("An on-sale game needs at least one genre", await Detail(empty));
            Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
            Assert.Equal("An on-sale game needs at least one genre", await Detail(missing));
            var own = await client.GetFromJsonAsync<JsonElement>("/api/sellers/2/games", Ct);
            var game = own.EnumerateArray().Single(g => g.GetProperty("id").GetInt32() == id);
            Assert.Equal(new List<int> { 1 }, GenreIds(game)); // genres unchanged
        }
        finally { await TakeOffSale(client, 2, id); }
    }

    [Fact]
    public async Task Saving_a_draft_with_empty_genres_returns_200()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (id, title) = await AddGame(client, 2);

        var response = await client.PutAsJsonAsync($"/api/sellers/2/games/{id}",
            new { title, description = "x", price = 100.00m, releaseDate = "2026-12-01", genreIds = new int[0] }, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
