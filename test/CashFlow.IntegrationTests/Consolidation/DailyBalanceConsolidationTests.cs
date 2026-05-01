using System.Net;
using System.Net.Http.Json;
using CashFlow.IntegrationTests.Abstractions;
using CashFlow.Modules.Consolidation.Application.DailyBalances.GetDailyBalance;

namespace CashFlow.IntegrationTests.Consolidation;

public class DailyBalanceConsolidationTests(IntegrationTestWebAppFactory factory)
    : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetDailyBalance_WhenNoTransactions_Returns404()
    {
        string date = new DateOnly(2025, 1, 1).ToString("yyyy-MM-dd");

        HttpResponseMessage response = await HttpClient.GetAsync($"daily-balances/{date}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetDailyBalance_AfterCreditTransaction_ReflectsNetBalance()
    {
        DateOnly date = new(2025, 3, 10);
        decimal amount = 500m;

        await HttpClient.PostAsJsonAsync("transactions", new
        {
            Amount = amount,
            Type = "Credit",
            Description = "Sale",
            OccurredOn = date
        });

        await WaitForMessagesProcessedAsync();

        HttpResponseMessage response = await HttpClient.GetAsync($"daily-balances/{date:yyyy-MM-dd}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var balance = await response.Content.ReadFromJsonAsync<DailyBalanceResponse>();
        balance!.TotalCredits.Should().Be(amount);
        balance.TotalDebits.Should().Be(0m);
        balance.NetBalance.Should().Be(amount);
    }

    [Fact]
    public async Task GetDailyBalance_AfterMixedTransactions_ReflectsCorrectBalance()
    {
        DateOnly date = new(2025, 3, 11);

        await HttpClient.PostAsJsonAsync("transactions", new
        {
            Amount = 1000m,
            Type = "Credit",
            Description = "Revenue",
            OccurredOn = date
        });

        await HttpClient.PostAsJsonAsync("transactions", new
        {
            Amount = 300m,
            Type = "Debit",
            Description = "Expense",
            OccurredOn = date
        });

        await WaitForMessagesProcessedAsync();

        HttpResponseMessage response = await HttpClient.GetAsync($"daily-balances/{date:yyyy-MM-dd}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var balance = await response.Content.ReadFromJsonAsync<DailyBalanceResponse>();
        balance!.TotalCredits.Should().Be(1000m);
        balance.TotalDebits.Should().Be(300m);
        balance.NetBalance.Should().Be(700m);
    }
}
