// Tests layer: S5 API tests for UC-05 refunds (E11, E12): approved, second refund, rejected, frozen account, D14, validation.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GameStore.DataAccessLayer.Entities;
using Microsoft.EntityFrameworkCore;
using static GameStore.Tests.RefundTestHelpers;
using static GameStore.Tests.SellerTestHelpers;

namespace GameStore.Tests;

[Collection("Database")]
public class RefundApiTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Approved_refund_credits_the_price_once_and_removes_the_game()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (scope, db) = OpenDb(factory);
        using var _ = scope;
        var gameId = await BuyNewGame(client, 120.00m);
        try
        {
            await Play(client, gameId, 30);
            var balanceBefore = Balance(db);
            var itemId = OrderItemId(db, gameId);

            var response = await Refund(client, gameId, "not my taste");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var result = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
            Assert.Equal("Approved", result.GetProperty("status").GetString());
            Assert.Equal(120.00m, result.GetProperty("amount").GetDecimal());
            Assert.Equal(balanceBefore + 120.00m, result.GetProperty("balanceAfter").GetDecimal());
            Assert.Equal(balanceBefore + 120.00m, Balance(db));
            Assert.Equal(1, RefundCredits(db, itemId));
            var requestId = result.GetProperty("refundRequestId").GetInt32();
            var credit = db.BankTransactions.AsNoTracking().Single(t => t.Reference == "REFUND-" + requestId);
            Assert.Equal(BankTransactionType.Credit, credit.Type);
            Assert.Equal(120.00m, credit.Amount);
            Assert.False(db.GameListEntries.AsNoTracking().Any(e => e.CustomerId == 1 && e.GameId == gameId));
            Assert.NotNull(db.OrderItems.AsNoTracking().Single(i => i.Id == itemId).RefundedAt);
            var row = db.RefundRequests.AsNoTracking().Single(r => r.Id == requestId);
            Assert.Equal(RefundStatus.Approved, row.Status);
            Assert.Equal(30, row.PlaytimeMinutes); // snapshot taken before the entry is deleted (D7)
            Assert.Equal("not my taste", row.Reason);

            var history = await client.GetFromJsonAsync<JsonElement>("/api/customers/1/refund-requests", Ct);
            var first = history.EnumerateArray().First();
            Assert.Equal(requestId, first.GetProperty("id").GetInt32()); // newest first
            Assert.Equal(gameId, first.GetProperty("gameId").GetInt32());
            Assert.Equal(30, first.GetProperty("playtimeMinutes").GetInt32());
            Assert.Equal("Approved", first.GetProperty("status").GetString());
        }
        finally { await Cleanup(client, gameId); }
    }

    [Fact]
    public async Task Second_refund_of_the_same_game_returns_404_and_credits_nothing_more()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (scope, db) = OpenDb(factory);
        using var _ = scope;
        var gameId = await BuyNewGame(client);
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await Refund(client, gameId)).StatusCode);
            var balanceAfterFirst = Balance(db);

            var second = await Refund(client, gameId);

            Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
            Assert.Equal($"Game {gameId} is not in your Game List", await Detail(second));
            Assert.Equal(balanceAfterFirst, Balance(db));
            Assert.Equal(1, RefundCredits(db, OrderItemId(db, gameId)));
        }
        finally { await Cleanup(client, gameId); }
    }

    [Fact]
    public async Task Refund_after_120_minutes_played_returns_422_and_saves_a_rejected_row()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (scope, db) = OpenDb(factory);
        using var _ = scope;
        var gameId = await BuyNewGame(client);
        try
        {
            await Play(client, gameId, 120);
            var balanceBefore = Balance(db);

            var response = await Refund(client, gameId);

            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
            Assert.StartsWith("Refund rejected:", await Detail(response));
            Assert.Equal(balanceBefore, Balance(db));
            Assert.True(db.GameListEntries.AsNoTracking().Any(e => e.CustomerId == 1 && e.GameId == gameId));
            var itemId = OrderItemId(db, gameId);
            Assert.Null(db.OrderItems.AsNoTracking().Single(i => i.Id == itemId).RefundedAt);
            var row = db.RefundRequests.AsNoTracking().Single(r => r.OrderItemId == itemId);
            Assert.Equal(RefundStatus.Rejected, row.Status);
            Assert.Equal(120, row.PlaytimeMinutes);
            Assert.Equal(0, RefundCredits(db, itemId));
        }
        finally { await Cleanup(client, gameId); }
    }

    [Fact]
    public async Task Refund_of_seeded_game_1_bought_over_14_days_ago_returns_422_and_saves_a_rejected_row()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (scope, db) = OpenDb(factory);
        using var _ = scope;
        var balanceBefore = Balance(db);
        var rejectedBefore = db.RefundRequests.AsNoTracking().Count(r => r.OrderItem!.GameId == 1 && r.Status == RefundStatus.Rejected);

        var response = await Refund(client, 1);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var detail = await Detail(response);
        Assert.StartsWith("Refund rejected: Bought ", detail);
        Assert.EndsWith(" days ago (limit 14 days)", detail);
        Assert.Equal(balanceBefore, Balance(db));
        Assert.True(db.GameListEntries.AsNoTracking().Any(e => e.CustomerId == 1 && e.GameId == 1));
        Assert.Equal(rejectedBefore + 1, db.RefundRequests.AsNoTracking().Count(r => r.OrderItem!.GameId == 1 && r.Status == RefundStatus.Rejected));
    }

    [Fact]
    public async Task Refund_to_a_frozen_account_returns_422_and_saves_nothing()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (scope, db) = OpenDb(factory);
        using var _ = scope;
        var gameId = await BuyNewGame(client);
        var itemId = OrderItemId(db, gameId);
        var account = db.BankAccounts.Single(a => a.AccountNo == SomchaiAccount);
        try
        {
            account.IsFrozen = true; // set up through the DbContext: the API has no freeze endpoint
            db.SaveChanges();
            var balanceBefore = Balance(db);

            var response = await Refund(client, gameId);

            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
            Assert.Equal("Bank account is frozen", await Detail(response));
            Assert.Equal(balanceBefore, Balance(db));
            Assert.False(db.RefundRequests.AsNoTracking().Any(r => r.OrderItemId == itemId)); // D6: nothing saved
            Assert.Null(db.OrderItems.AsNoTracking().Single(i => i.Id == itemId).RefundedAt);
            Assert.True(db.GameListEntries.AsNoTracking().Any(e => e.CustomerId == 1 && e.GameId == gameId));
        }
        finally
        {
            account.IsFrozen = false;
            db.SaveChanges();
            await Cleanup(client, gameId);
        }
    }

    [Fact]
    public async Task A_refunded_game_can_be_bought_again_as_a_new_entry()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var gameId = await BuyNewGame(client);
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await Refund(client, gameId)).StatusCode);

            var again = await client.PostAsJsonAsync("/api/customers/1/orders", new { gameIds = new[] { gameId } }, Ct); // D14

            Assert.Equal(HttpStatusCode.Created, again.StatusCode);
            var list = await client.GetFromJsonAsync<JsonElement>("/api/customers/1/game-list", Ct);
            var entry = list.EnumerateArray().Single(e => e.GetProperty("gameId").GetInt32() == gameId);
            Assert.Equal(0, entry.GetProperty("playtimeMinutes").GetInt32());
        }
        finally { await Cleanup(client, gameId); }
    }

    [Fact]
    public async Task Reason_longer_than_500_characters_returns_400_and_500_is_accepted()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var gameId = await BuyNewGame(client);
        try
        {
            var tooLong = await Refund(client, gameId, new string('x', 501));
            Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
            Assert.Equal("reason must be at most 500 characters", await Detail(tooLong));

            var ok = await Refund(client, gameId, new string('x', 500));
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode); // the 400 changed nothing, so the game is still refundable
        }
        finally { await Cleanup(client, gameId); }
    }

    [Fact]
    public async Task Refund_for_an_unknown_customer_returns_404()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();

        var response = await Refund(client, 1, null, 999);
        var history = await client.GetAsync("/api/customers/999/refund-requests", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Customer 999 not found", await Detail(response));
        Assert.Equal(HttpStatusCode.NotFound, history.StatusCode);
    }
}
