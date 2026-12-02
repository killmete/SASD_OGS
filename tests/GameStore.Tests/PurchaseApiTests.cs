// Tests layer: S1 API tests for UC-02 buy games and the bank deposit (E07, E08, E20) on gamestore_test.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GameStore.DataAccessLayer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameStore.Tests;

[Collection("Database")]
public class PurchaseApiTests
{
    // Posts a purchase for the given customer and game ids.
    private static Task<HttpResponseMessage> Buy(HttpClient client, int customerId, params int[] gameIds) =>
        client.PostAsJsonAsync($"/api/customers/{customerId}/orders", new { gameIds }, TestContext.Current.CancellationToken);

    // Reads the ProblemDetails "detail" text of an error response.
    private static async Task<string> Detail(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return problem.GetProperty("detail").GetString() ?? "";
    }

    private static decimal Balance(GameStoreDbContext db, string accountNo) =>
        db.BankAccounts.AsNoTracking().Single(a => a.AccountNo == accountNo).Balance;

    [Fact]
    public async Task Buying_a_game_already_owned_returns_409_and_takes_no_money()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GameStoreDbContext>();
        var balanceBefore = Balance(db, "123-4-56789-0");
        var ordersBefore = db.Orders.Count(o => o.CustomerId == 1);

        var response = await Buy(client, 1, 1); // customer 1 already owns game 1

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Game 1 is already in your Game List", await Detail(response));
        Assert.Equal(balanceBefore, Balance(db, "123-4-56789-0"));
        Assert.Equal(ordersBefore, db.Orders.Count(o => o.CustomerId == 1));
    }

    [Fact]
    public async Task Buying_with_insufficient_funds_returns_422_balance_unchanged_and_no_order()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GameStoreDbContext>();
        var balanceBefore = Balance(db, "234-5-67890-1");

        var response = await Buy(client, 2, 5); // game 5 costs 890.00, customer 2 has about 50

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.StartsWith("Insufficient funds: need 890.00", await Detail(response));
        Assert.Equal(balanceBefore, Balance(db, "234-5-67890-1"));
        Assert.Equal(0, db.Orders.Count(o => o.CustomerId == 2));
        Assert.Equal(0, db.GameListEntries.Count(e => e.CustomerId == 2 && e.GameId == 5));
    }

    [Fact]
    public async Task Buying_with_a_frozen_account_returns_422()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GameStoreDbContext>();
        var balanceBefore = Balance(db, "345-6-78901-2");

        var response = await Buy(client, 3, 2);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("Bank account is frozen", await Detail(response));
        Assert.Equal(balanceBefore, Balance(db, "345-6-78901-2"));
        Assert.Equal(0, db.Orders.Count(o => o.CustomerId == 3));
        Assert.Equal(0, db.GameListEntries.Count(e => e.CustomerId == 3 && e.GameId == 2));
    }

    [Theory]
    [InlineData(18)] // Draft
    [InlineData(17)] // Unlisted
    public async Task Buying_a_game_that_is_not_on_sale_returns_422(int gameId)
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var response = await Buy(client, 1, gameId);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal($"Game {gameId} is not on sale", await Detail(response));
    }

    [Fact]
    public async Task Buying_an_unknown_game_returns_404()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var response = await Buy(client, 1, 999);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Game 999 not found", await Detail(response));
    }

    [Fact]
    public async Task Buying_for_an_unknown_customer_returns_404()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var response = await Buy(client, 999, 2);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Customer 999 not found", await Detail(response));
    }

    [Fact]
    public async Task Buying_with_empty_game_ids_returns_400()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var response = await Buy(client, 1);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("gameIds must not be empty or contain duplicates", await Detail(response));
    }

    [Fact]
    public async Task Buying_with_duplicate_game_ids_returns_400()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var response = await Buy(client, 1, 2, 2);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("gameIds must not be empty or contain duplicates", await Detail(response));
    }

    [Fact]
    public async Task Successful_purchase_returns_201_with_database_prices_and_records_everything()
    {
        TestDatabase.SkipIfUnavailable();
        var ct = TestContext.Current.CancellationToken;
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GameStoreDbContext>();
        var balanceBefore = Balance(db, "123-4-56789-0");
        var expectedTotal = db.Games.Where(g => g.Id == 2 || g.Id == 3).Sum(g => g.Price); // 199 + 329

        var response = await Buy(client, 1, 2, 3); // customer 1 does not own games 2 and 3

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var order = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        Assert.Equal(expectedTotal, order.GetProperty("totalAmount").GetDecimal());
        Assert.Equal(2, order.GetProperty("items").GetArrayLength());
        Assert.Equal(balanceBefore - expectedTotal, order.GetProperty("balanceAfter").GetDecimal());
        Assert.Equal(balanceBefore - expectedTotal, Balance(db, "123-4-56789-0"));

        var orderId = order.GetProperty("orderId").GetInt32();
        var ownedIds = db.GameListEntries.AsNoTracking().Where(e => e.CustomerId == 1).Select(e => e.GameId).ToList();
        Assert.Contains(2, ownedIds);
        Assert.Contains(3, ownedIds);
        var debit = db.BankTransactions.AsNoTracking().Single(t => t.Reference == "ORDER-" + orderId);
        Assert.Equal(expectedTotal, debit.Amount);
        Assert.Equal("123-4-56789-0", debit.AccountNo);

        // E08 order history lists the new order, newest first.
        var history = await client.GetFromJsonAsync<JsonElement>("/api/customers/1/orders", ct);
        Assert.Equal(orderId, history[0].GetProperty("orderId").GetInt32());
    }

    [Fact]
    public async Task Deposit_into_a_frozen_account_returns_422()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/bank/accounts/345-6-78901-2:deposit", new { amount = 100.00m },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("Bank account is frozen", await Detail(response));
    }

    [Fact]
    public async Task Deposit_of_zero_returns_400()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/bank/accounts/123-4-56789-0:deposit", new { amount = 0 },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("amount must be greater than 0", await Detail(response));
    }

    [Fact]
    public async Task Double_click_purchase_creates_one_order_one_debit_and_one_game_list_entry()
    {
        TestDatabase.SkipIfUnavailable();
        var ct = TestContext.Current.CancellationToken;
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GameStoreDbContext>();
        var price = db.Games.Single(g => g.Id == 4).Price; // game 4 is not bought by any other test for customer 1
        var balanceBefore = Balance(db, "123-4-56789-0");
        var ordersBefore = db.Orders.Count(o => o.CustomerId == 1);

        var responses = await Task.WhenAll(Buy(client, 1, 4), Buy(client, 1, 4));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        var loser = responses.Single(r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal("Game 4 is already in your Game List", await Detail(loser));
        var winner = responses.Single(r => r.StatusCode == HttpStatusCode.Created);
        var order = await winner.Content.ReadFromJsonAsync<JsonElement>(ct);
        var orderId = order.GetProperty("orderId").GetInt32();

        Assert.Equal(balanceBefore - price, Balance(db, "123-4-56789-0"));
        Assert.Equal(ordersBefore + 1, db.Orders.AsNoTracking().Count(o => o.CustomerId == 1));
        Assert.Equal(1, db.BankTransactions.AsNoTracking().Count(t => t.Reference == "ORDER-" + orderId));
        Assert.Equal(1, db.GameListEntries.AsNoTracking().Count(e => e.CustomerId == 1 && e.GameId == 4));
    }
}
