// Tests layer: API tests for the bank deposit (E20) on gamestore_test.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GameStore.DataAccessLayer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameStore.Tests;

[Collection("Database")]
public class BankDepositApiTests
{
    // Reads the ProblemDetails "detail" text of an error response.
    private static async Task<string> Detail(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return problem.GetProperty("detail").GetString() ?? "";
    }

    private static decimal Balance(GameStoreDbContext db, string accountNo) =>
        db.BankAccounts.AsNoTracking().Single(a => a.AccountNo == accountNo).Balance;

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
    public async Task Deposit_over_one_million_returns_400_and_changes_nothing()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GameStoreDbContext>();
        var balanceBefore = Balance(db, "123-4-56789-0");

        var response = await client.PostAsJsonAsync("/api/bank/accounts/123-4-56789-0:deposit", new { amount = 1000000.01m },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("amount must not be greater than 1000000.00", await Detail(response));
        Assert.Equal(balanceBefore, Balance(db, "123-4-56789-0"));
    }

    [Fact]
    public async Task Deposit_of_exactly_one_million_is_allowed()
    {
        TestDatabase.SkipIfUnavailable();
        using var factory = TestDatabase.CreateFactory();
        var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GameStoreDbContext>();
        var balanceBefore = Balance(db, "123-4-56789-0"); // other tests only compare balance deltas for this account

        var response = await client.PostAsJsonAsync("/api/bank/accounts/123-4-56789-0:deposit", new { amount = 1000000.00m },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(balanceBefore + 1000000.00m, Balance(db, "123-4-56789-0"));
    }
}
