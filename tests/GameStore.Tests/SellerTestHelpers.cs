// Tests layer: shared helpers for the seller API tests (build bodies, add/publish/unlist games, read problem details).
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace GameStore.Tests;

/// <summary>Small helpers used by SellerGamesApiTests and SellerSalesApiTests.</summary>
public static class SellerTestHelpers
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Makes a request body with a unique title so searches find only this test's game.</summary>
    public static (object Body, string Title) NewGameBody(decimal price = 100.00m, int[]? genreIds = null)
    {
        var title = "S3Test" + Guid.NewGuid().ToString("N")[..10];
        return (new { title, description = "test game", price, releaseDate = "2026-12-01", genreIds = genreIds ?? new[] { 1 } }, title);
    }

    /// <summary>Creates a Draft game for the seller and returns its id and title.</summary>
    public static async Task<(int Id, string Title)> AddGame(HttpClient client, int sellerId, decimal price = 100.00m, int[]? genreIds = null)
    {
        var (body, title) = NewGameBody(price, genreIds);
        var response = await client.PostAsJsonAsync($"/api/sellers/{sellerId}/games", body, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var game = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        return (game.GetProperty("id").GetInt32(), title);
    }

    /// <summary>Calls E15 publish.</summary>
    public static Task<HttpResponseMessage> Publish(HttpClient client, int sellerId, int gameId) =>
        client.PostAsync($"/api/sellers/{sellerId}/games/{gameId}:publish", null, Ct);

    /// <summary>Calls E16 unlist.</summary>
    public static Task<HttpResponseMessage> Unlist(HttpClient client, int sellerId, int gameId) =>
        client.PostAsync($"/api/sellers/{sellerId}/games/{gameId}:unlist", null, Ct);

    /// <summary>Cleanup: ignore the result, it only matters that the game is no longer on sale.</summary>
    public static async Task TakeOffSale(HttpClient client, int sellerId, int gameId) => await Unlist(client, sellerId, gameId);

    /// <summary>E02 search by title; returns the ids found.</summary>
    public static async Task<List<int>> SearchIds(HttpClient client, string title)
    {
        var games = await client.GetFromJsonAsync<JsonElement>("/api/games?search=" + title, Ct);
        return games.EnumerateArray().Select(g => g.GetProperty("id").GetInt32()).ToList();
    }

    /// <summary>Reads the ProblemDetails "detail" text of an error response.</summary>
    public static async Task<string> Detail(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        return problem.GetProperty("detail").GetString() ?? "";
    }

    /// <summary>Reads the genreIds array of a seller game JSON object.</summary>
    public static List<int> GenreIds(JsonElement game) =>
        game.GetProperty("genreIds").EnumerateArray().Select(g => g.GetInt32()).ToList();
}
