// Tests layer: S5 concurrency tests for refunds: two refunds, or a refund and a play, at the same moment (D5 row lock).
using System.Net;
using static GameStore.Tests.RefundTestHelpers;

namespace GameStore.Tests;

[Collection("Database")]
public class RefundConcurrencyTests
{
    [Fact]
    public async Task Two_refunds_at_the_same_time_give_one_200_one_404_and_one_credit()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (scope, db) = OpenDb(factory);
        using var _ = scope;
        var gameId = await BuyNewGame(client, 150.00m);
        try
        {
            var balanceBefore = Balance(db);

            var responses = await Task.WhenAll(Refund(client, gameId), Refund(client, gameId));

            Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
            Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.NotFound));
            Assert.Equal(balanceBefore + 150.00m, Balance(db));
            Assert.Equal(1, RefundCredits(db, OrderItemId(db, gameId)));
        }
        finally { await Cleanup(client, gameId); }
    }

    [Fact]
    public async Task Refund_and_a_play_that_reaches_120_minutes_never_give_a_refund_after_120()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (scope, db) = OpenDb(factory);
        using var _ = scope;
        var gameId = await BuyNewGame(client, 150.00m);
        try
        {
            await Play(client, gameId, 100);
            var balanceBefore = Balance(db);
            var itemId = OrderItemId(db, gameId);

            var refund = Refund(client, gameId);
            var play = Play(client, gameId, 30); // would take playtime to 130
            var responses = await Task.WhenAll(refund, play);

            // The row lock decides the order. Either way money moves at most once and matches the refund answer.
            if (responses[0].StatusCode == HttpStatusCode.OK)
            {
                Assert.Equal(balanceBefore + 150.00m, Balance(db)); // refund first: the play then finds no entry
                Assert.Equal(HttpStatusCode.NotFound, responses[1].StatusCode);
                Assert.Equal(1, RefundCredits(db, itemId));
            }
            else
            {
                Assert.Equal(HttpStatusCode.UnprocessableEntity, responses[0].StatusCode); // play first: playtime is 130
                Assert.Equal(HttpStatusCode.OK, responses[1].StatusCode);
                Assert.Equal(balanceBefore, Balance(db));
                Assert.Equal(0, RefundCredits(db, itemId));
            }
        }
        finally { await Cleanup(client, gameId); }
    }
}
