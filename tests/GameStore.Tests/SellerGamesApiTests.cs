// Tests layer: S3 API tests for UC-11/12 seller game endpoints (E13-E17) on gamestore_test.
// Every test creates its own NEW game via E14 and takes it off sale again in a finally block, so the seeded on-sale count stays 16.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static GameStore.Tests.SellerTestHelpers;

namespace GameStore.Tests;

[Collection("Database")]
public class SellerGamesApiTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Adding_a_game_returns_201_draft_and_it_is_not_in_the_store()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (body, title) = NewGameBody();

        var response = await client.PostAsJsonAsync("/api/sellers/2/games", body, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var game = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        var id = game.GetProperty("id").GetInt32();
        Assert.Equal("Draft", game.GetProperty("status").GetString());
        Assert.Equal(100.00m, game.GetProperty("price").GetDecimal());
        Assert.Empty(await SearchIds(client, title)); // E02 search
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/games/{id}", Ct)).StatusCode); // E03 detail
        var own = await client.GetFromJsonAsync<JsonElement>("/api/sellers/2/games", Ct); // E13 shows every status
        Assert.Contains(id, own.EnumerateArray().Select(g => g.GetProperty("id").GetInt32()));
    }

    [Fact]
    public async Task Seller_game_list_shows_all_statuses_of_that_seller_only()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var own = await client.GetFromJsonAsync<JsonElement>("/api/sellers/2/games", Ct);

        var ids = own.EnumerateArray().Select(g => g.GetProperty("id").GetInt32()).ToList();
        Assert.Contains(17, ids); // Unlisted
        Assert.Contains(18, ids); // Draft
        Assert.Contains(10, ids);
        Assert.DoesNotContain(1, ids); // seller 1's game
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/sellers/999/games", Ct)).StatusCode);
    }

    [Fact]
    public async Task Publishing_a_game_without_a_genre_returns_422_and_it_stays_draft()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (id, title) = await AddGame(client, 2, genreIds: Array.Empty<int>());

        var response = await Publish(client, 2, id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("A game needs at least one genre before publishing", await Detail(response));
        Assert.Empty(await SearchIds(client, title));
    }

    [Fact]
    public async Task Publishing_makes_the_game_on_sale_and_visible_in_search()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (id, title) = await AddGame(client, 2);
        try
        {
            var response = await Publish(client, 2, id);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var game = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
            Assert.Equal("OnSale", game.GetProperty("status").GetString());
            Assert.Contains(id, await SearchIds(client, title));
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/games/{id}", Ct)).StatusCode);
        }
        finally { await TakeOffSale(client, 2, id); }
    }

    [Fact]
    public async Task Publishing_a_game_that_is_already_on_sale_returns_422()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (id, _) = await AddGame(client, 2);
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await Publish(client, 2, id)).StatusCode);

            var second = await Publish(client, 2, id);

            Assert.Equal(HttpStatusCode.UnprocessableEntity, second.StatusCode);
            Assert.Equal("Game is already on sale", await Detail(second));
        }
        finally { await TakeOffSale(client, 2, id); }
    }

    [Fact]
    public async Task Unlisting_removes_the_game_from_search_and_it_can_be_published_again()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (id, title) = await AddGame(client, 2);
        try
        {
            await Publish(client, 2, id);

            var response = await Unlist(client, 2, id);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var game = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
            Assert.Equal("Unlisted", game.GetProperty("status").GetString());
            Assert.Empty(await SearchIds(client, title));
            Assert.Equal(HttpStatusCode.OK, (await Publish(client, 2, id)).StatusCode); // Unlisted -> OnSale
            Assert.Contains(id, await SearchIds(client, title));
        }
        finally { await TakeOffSale(client, 2, id); }
    }

    [Fact]
    public async Task Unlisting_a_draft_returns_422()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (id, _) = await AddGame(client, 2);

        var response = await Unlist(client, 2, id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("Only on-sale games can be unlisted", await Detail(response));
    }

    [Fact]
    public async Task An_unlisted_game_stays_in_the_buyers_game_list_and_can_be_played()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (id, _) = await AddGame(client, 2, 100.00m);
        try
        {
            await Publish(client, 2, id);
            var buy = await client.PostAsJsonAsync("/api/customers/1/orders", new { gameIds = new[] { id } }, Ct);
            Assert.Equal(HttpStatusCode.Created, buy.StatusCode);

            Assert.Equal(HttpStatusCode.OK, (await Unlist(client, 2, id)).StatusCode); // D12

            var list = await client.GetFromJsonAsync<JsonElement>("/api/customers/1/game-list", Ct);
            Assert.Contains(id, list.EnumerateArray().Select(e => e.GetProperty("gameId").GetInt32()));
            var play = await client.PostAsJsonAsync($"/api/customers/1/game-list/{id}:play", new { minutes = 5 }, Ct);
            Assert.Equal(HttpStatusCode.OK, play.StatusCode);
        }
        finally { await TakeOffSale(client, 2, id); }
    }

    [Fact]
    public async Task Another_seller_cannot_publish_unlist_or_edit_a_game_and_gets_404()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (id, _) = await AddGame(client, 1); // seller 1's game
        var (editBody, _) = NewGameBody(999.00m);

        var publish = await Publish(client, 2, id); // seller 2 tries
        var unlist = await Unlist(client, 2, id);
        var edit = await client.PutAsJsonAsync($"/api/sellers/2/games/{id}", editBody, Ct);

        Assert.Equal(HttpStatusCode.NotFound, publish.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unlist.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);
        Assert.Equal($"Game {id} not found for seller 2", await Detail(publish));
        var own = await client.GetFromJsonAsync<JsonElement>("/api/sellers/1/games", Ct);
        var game = own.EnumerateArray().Single(g => g.GetProperty("id").GetInt32() == id);
        Assert.Equal("Draft", game.GetProperty("status").GetString()); // unchanged
        Assert.Equal(100.00m, game.GetProperty("price").GetDecimal());
    }

    [Fact]
    public async Task Unknown_seller_or_unknown_game_returns_404()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (body, _) = NewGameBody();

        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("/api/sellers/999/games", body, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/sellers/999/sales", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Publish(client, 2, 999)).StatusCode);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("10.999")]
    [InlineData("100.001")]
    public async Task Adding_or_editing_with_a_bad_price_returns_400(string price)
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (id, _) = await AddGame(client, 2);
        // Raw JSON so the decimal text is sent exactly as written.
        var json = "{\"title\":\"Bad price\",\"price\":" + price + ",\"genreIds\":[1]}";

        var add = await client.PostAsync("/api/sellers/2/games", new StringContent(json, System.Text.Encoding.UTF8, "application/json"), Ct);
        var edit = await client.PutAsync($"/api/sellers/2/games/{id}", new StringContent(json, System.Text.Encoding.UTF8, "application/json"), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, add.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, edit.StatusCode);
    }

    [Fact]
    public async Task Adding_with_empty_title_or_unknown_or_duplicate_genre_returns_400()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var noTitle = await client.PostAsJsonAsync("/api/sellers/2/games", new { title = "", price = 10.00m, genreIds = new[] { 1 } }, Ct);
        var badGenre = await client.PostAsJsonAsync("/api/sellers/2/games", new { title = "X", price = 10.00m, genreIds = new[] { 999 } }, Ct);
        var dupGenre = await client.PostAsJsonAsync("/api/sellers/2/games", new { title = "X", price = 10.00m, genreIds = new[] { 1, 1 } }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, noTitle.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badGenre.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, dupGenre.StatusCode);
    }

    [Fact]
    public async Task Editing_with_new_genres_replaces_the_old_ones()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (id, _) = await AddGame(client, 2, genreIds: new[] { 1, 3 });
        var (editBody, _) = NewGameBody(100.00m, new[] { 3, 4 });

        var edit = await client.PutAsJsonAsync($"/api/sellers/2/games/{id}", editBody, Ct);

        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        var edited = await edit.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal(new List<int> { 3, 4 }, GenreIds(edited).Order().ToList());
        var own = await client.GetFromJsonAsync<JsonElement>("/api/sellers/2/games", Ct); // E13
        var listed = own.EnumerateArray().Single(g => g.GetProperty("id").GetInt32() == id);
        Assert.Equal(new List<int> { 3, 4 }, GenreIds(listed).Order().ToList());
    }

    [Fact]
    public async Task Adding_a_game_with_a_151_character_title_returns_400()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var tooLong = await client.PostAsJsonAsync("/api/sellers/2/games", new { title = new string('a', 151), price = 10.00m, genreIds = new[] { 1 } }, Ct);
        var maxLength = await client.PostAsJsonAsync("/api/sellers/2/games", new { title = "S3Max" + new string('b', 145), price = 10.00m, genreIds = new[] { 1 } }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(HttpStatusCode.Created, maxLength.StatusCode); // 150 is the allowed maximum
    }
}
