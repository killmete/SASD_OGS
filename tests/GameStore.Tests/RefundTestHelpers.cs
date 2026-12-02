// Tests layer: shared helpers for the S5 refund tests (buy a fresh game for customer 1, refund, play, read balance/rows).
using System.Net;
using System.Net.Http.Json;
using GameStore.DataAccessLayer;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameStore.Tests;

/// <summary>Helpers for RefundApiTests and RefundConcurrencyTests. All refund tests use customer 1 (account 123-4-56789-0, 20000 THB).</summary>
public static class RefundTestHelpers
{
    /// <summary>Somchai's bank account number (seed).</summary>
    public const string SomchaiAccount = "123-4-56789-0";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Seller 2 adds and publishes a brand-new game (price 100.00) and customer 1 buys it. Returns the game id.</summary>
    public static async Task<int> BuyNewGame(HttpClient client, decimal price = 100.00m)
    {
        var (gameId, _) = await SellerTestHelpers.AddGame(client, 2, price);
        await SellerTestHelpers.Publish(client, 2, gameId);
        var buy = await client.PostAsJsonAsync("/api/customers/1/orders", new { gameIds = new[] { gameId } }, Ct);
        Assert.Equal(HttpStatusCode.Created, buy.StatusCode);
        return gameId;
    }

    /// <summary>Calls E11 refund for customer 1 (reason optional).</summary>
    public static Task<HttpResponseMessage> Refund(HttpClient client, int gameId, string? reason = null, int customerId = 1) =>
        client.PostAsJsonAsync($"/api/customers/{customerId}/game-list/{gameId}:refund", new { reason }, Ct);

    /// <summary>Calls E10 play for customer 1.</summary>
    public static Task<HttpResponseMessage> Play(HttpClient client, int gameId, int minutes) =>
        client.PostAsJsonAsync($"/api/customers/1/game-list/{gameId}:play", new { minutes }, Ct);

    /// <summary>Opens a DbContext on the test database (caller disposes the scope).</summary>
    public static (IServiceScope Scope, GameStoreDbContext Db) OpenDb(WebApplicationFactory<Program> factory)
    {
        var scope = factory.Services.CreateScope();
        return (scope, scope.ServiceProvider.GetRequiredService<GameStoreDbContext>());
    }

    /// <summary>Current balance of Somchai's account.</summary>
    public static decimal Balance(GameStoreDbContext db) =>
        db.BankAccounts.AsNoTracking().Single(a => a.AccountNo == SomchaiAccount).Balance;

    /// <summary>The order item customer 1 bought for this game (the newest one).</summary>
    public static int OrderItemId(GameStoreDbContext db, int gameId) =>
        db.OrderItems.AsNoTracking().Where(i => i.GameId == gameId && i.Order!.CustomerId == 1)
            .OrderByDescending(i => i.Id).Select(i => i.Id).First();

    /// <summary>Number of REFUND-{id} credit rows in the bank history for the refund requests of this order item.</summary>
    public static int RefundCredits(GameStoreDbContext db, int orderItemId)
    {
        var requestIds = db.RefundRequests.AsNoTracking().Where(r => r.OrderItemId == orderItemId).Select(r => "REFUND-" + r.Id).ToList();
        return db.BankTransactions.AsNoTracking().Count(t => requestIds.Contains(t.Reference));
    }

    /// <summary>Cleanup: takes the test game off sale so the on-sale count of other tests stays 16.</summary>
    public static Task Cleanup(HttpClient client, int gameId) => SellerTestHelpers.TakeOffSale(client, 2, gameId);
}
