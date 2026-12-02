// Tests layer: forces the "unique violation after the debit" path of PurchaseService (S1-m1) with a fake bank.
using System.Net;
using System.Net.Http.Json;
using GameStore.DataAccessLayer;
using GameStore.DataAccessLayer.Entities;
using GameStore.DomainLayer.Bank;
using GameStore.DomainLayer.Dtos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GameStore.Tests;

[Collection("Database")]
public class RollbackAfterDebitTests
{
    // Fake bank: does the real debit, then (like a second browser tab that finished first) commits the
    // same game for the same customer using its OWN connection, so the purchase's insert hits the unique index.
    private class RacingBank(IBankService real, int customerId, int gameId) : IBankService
    {
        public async Task<BankResult> DebitAsync(string accountNo, decimal amount, string reference)
        {
            var result = await real.DebitAsync(accountNo, amount, reference);

            var options = new DbContextOptionsBuilder<GameStoreDbContext>().UseNpgsql(TestDatabase.ConnectionString).Options;
            using var other = new GameStoreDbContext(options);
            var order = new Order { CustomerId = customerId, OrderedAt = DateTime.UtcNow, TotalAmount = 399.00m };
            var item = new OrderItem { Order = order, GameId = gameId, UnitPrice = 399.00m };
            other.GameListEntries.Add(new GameListEntry
                { CustomerId = customerId, GameId = gameId, OrderItem = item, AddedAt = DateTime.UtcNow, PlaytimeMinutes = 0 });
            await other.SaveChangesAsync(); // committed on its own connection, before the purchase inserts its entry
            return result;
        }

        public Task<BankResult> CreditAsync(string accountNo, decimal amount, string reference) =>
            real.CreditAsync(accountNo, amount, reference);

        public Task<BankAccountDto?> GetAccountAsync(string accountNo) => real.GetAccountAsync(accountNo);
    }

    [Fact]
    public async Task Unique_violation_after_the_debit_returns_409_and_rolls_the_money_back()
    {
        TestDatabase.SkipIfUnavailable();
        var ct = TestContext.Current.CancellationToken;
        using var factory = TestDatabase.CreateFactory().WithWebHostBuilder(host => host.ConfigureServices(services =>
        {
            services.RemoveAll<IBankService>();
            services.AddScoped<IBankService>(sp =>
                new RacingBank(ActivatorUtilities.CreateInstance<SimulatedBankService>(sp), customerId: 1, gameId: 10));
        }));
        var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GameStoreDbContext>();
        decimal balanceBefore = db.BankAccounts.AsNoTracking().Single(a => a.AccountNo == "123-4-56789-0").Balance;
        int debitsBefore = db.BankTransactions.AsNoTracking().Count(t => t.Reference.StartsWith("ORDER-"));
        int ordersBefore = db.Orders.AsNoTracking().Count(o => o.CustomerId == 1);

        var response = await client.PostAsJsonAsync("/api/customers/1/orders", new { gameIds = new[] { 10 } }, ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(balanceBefore, db.BankAccounts.AsNoTracking().Single(a => a.AccountNo == "123-4-56789-0").Balance);
        Assert.Equal(debitsBefore, db.BankTransactions.AsNoTracking().Count(t => t.Reference.StartsWith("ORDER-")));
        // Only the fake "other tab" order exists; the purchase's own order was rolled back.
        Assert.Equal(ordersBefore + 1, db.Orders.AsNoTracking().Count(o => o.CustomerId == 1));
    }
}
