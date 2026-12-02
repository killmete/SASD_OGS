// Tests layer: S3 API tests for UC-13 seller sales (E18) and the D11 price-change rule on gamestore_test.
// Every test creates its own NEW game via E14 and takes it off sale again in a finally block, so the seeded on-sale count stays 16.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GameStore.DataAccessLayer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static GameStore.Tests.SellerTestHelpers;

namespace GameStore.Tests;

[Collection("Database")]
public class SellerSalesApiTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Editing_the_price_after_a_purchase_leaves_the_old_order_item_price_unchanged()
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

            var (editBody, _) = NewGameBody(150.00m); // D11: price can change in any status
            var edit = await client.PutAsJsonAsync($"/api/sellers/2/games/{id}", editBody, Ct);

            Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
            var edited = await edit.Content.ReadFromJsonAsync<JsonElement>(Ct);
            Assert.Equal(150.00m, edited.GetProperty("price").GetDecimal());
            Assert.Equal("OnSale", edited.GetProperty("status").GetString()); // edit never changes status
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<GameStoreDbContext>();
            var item = db.OrderItems.AsNoTracking().Single(i => i.GameId == id);
            Assert.Equal(100.00m, item.UnitPrice);
            var sales = await client.GetFromJsonAsync<JsonElement>("/api/sellers/2/sales", Ct);
            var row = sales.EnumerateArray().Single(s => s.GetProperty("gameId").GetInt32() == id);
            Assert.Equal(100.00m, row.GetProperty("revenue").GetDecimal()); // revenue uses the price paid
        }
        finally { await TakeOffSale(client, 2, id); }
    }

    [Fact]
    public async Task Sales_report_counts_units_and_revenue_per_game()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        var (id, _) = await AddGame(client, 2, 120.00m);
        try
        {
            await Publish(client, 2, id);
            var before = await client.GetFromJsonAsync<JsonElement>("/api/sellers/2/sales", Ct);
            Assert.Equal(0, before.EnumerateArray().Single(s => s.GetProperty("gameId").GetInt32() == id).GetProperty("unitsSold").GetInt32());

            await client.PostAsJsonAsync("/api/customers/1/orders", new { gameIds = new[] { id } }, Ct);

            var after = await client.GetFromJsonAsync<JsonElement>("/api/sellers/2/sales", Ct);
            var row = after.EnumerateArray().Single(s => s.GetProperty("gameId").GetInt32() == id);
            Assert.Equal(1, row.GetProperty("unitsSold").GetInt32());
            Assert.Equal(0, row.GetProperty("unitsRefunded").GetInt32());
            Assert.Equal(120.00m, row.GetProperty("revenue").GetDecimal());
            var refund = await client.PostAsJsonAsync($"/api/customers/1/game-list/{id}:refund", new { reason = "sales test" }, Ct);
            Assert.Equal(HttpStatusCode.OK, refund.StatusCode);
            var afterRefund = await client.GetFromJsonAsync<JsonElement>("/api/sellers/2/sales", Ct);
            var refundedRow = afterRefund.EnumerateArray().Single(s => s.GetProperty("gameId").GetInt32() == id);
            Assert.Equal(1, refundedRow.GetProperty("unitsSold").GetInt32());
            Assert.Equal(1, refundedRow.GetProperty("unitsRefunded").GetInt32());
            Assert.Equal(0.00m, refundedRow.GetProperty("revenue").GetDecimal());
            var seller1 = await client.GetFromJsonAsync<JsonElement>("/api/sellers/1/sales", Ct);
            Assert.DoesNotContain(id, seller1.EnumerateArray().Select(s => s.GetProperty("gameId").GetInt32()));
        }
        finally { await TakeOffSale(client, 2, id); }
    }
}
