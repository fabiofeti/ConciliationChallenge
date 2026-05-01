using System.Net;
using System.Net.Http.Json;
using CashFlow.IntegrationTests.Abstractions;
using CashFlow.Modules.Consolidation.Application.DailyBalances.GetDailyBalance;

namespace CashFlow.IntegrationTests.Consolidation;

/// <summary>
/// Validates the consolidation pipeline under load:
///  1. 500 transactions across multiple dates → all balances reconcile.
///  2. 50 concurrent POSTs for the same date → upsert is race-condition-free.
/// </summary>
public class DataSeedTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task MassiveSeed_500Transactions_AllDatesReconcile()
    {
        // Build deterministic seed data: 5 dates × 100 transactions each (50 credit, 50 debit)
        const int datesCount = 5;
        const int txPerDate = 100;
        var startDate = new DateOnly(2025, 5, 1);

        var expectedByDate = new Dictionary<DateOnly, (decimal Credits, decimal Debits)>();

        for (int d = 0; d < datesCount; d++)
        {
            DateOnly date = startDate.AddDays(d);
            decimal credits = 0m, debits = 0m;

            for (int i = 1; i <= txPerDate; i++)
            {
                bool isCredit = i % 2 == 0;
                decimal amount = i * 10m;
                if (isCredit) credits += amount; else debits += amount;
            }

            expectedByDate[date] = (credits, debits);
        }

        // Fire all 500 POST requests
        var postTasks = new List<Task<HttpResponseMessage>>();
        for (int d = 0; d < datesCount; d++)
        {
            DateOnly date = startDate.AddDays(d);
            for (int i = 1; i <= txPerDate; i++)
            {
                bool isCredit = i % 2 == 0;
                postTasks.Add(HttpClient.PostAsJsonAsync("transactions", new
                {
                    Amount = (decimal)(i * 10),
                    Type = isCredit ? "Credit" : "Debit",
                    Description = $"Seed d={d} i={i}",
                    OccurredOn = date
                }));
            }
        }

        HttpResponseMessage[] postResults = await Task.WhenAll(postTasks);
        postResults.Should().AllSatisfy(r =>
            r.StatusCode.Should().Be(HttpStatusCode.Created),
            "all 500 transaction POSTs must succeed");

        // Wait for outbox → inbox pipeline to process all messages
        await WaitForMessagesProcessedAsync(5000);

        // Assert each date's balance
        foreach (var (date, (expectedCredits, expectedDebits)) in expectedByDate)
        {
            HttpResponseMessage response = await HttpClient.GetAsync($"daily-balances/{date:yyyy-MM-dd}");
            response.StatusCode.Should().Be(HttpStatusCode.OK, $"balance for {date} should exist");

            var balance = await response.Content.ReadFromJsonAsync<DailyBalanceResponse>();
            balance!.TotalCredits.Should().Be(expectedCredits, $"credits for {date}");
            balance.TotalDebits.Should().Be(expectedDebits, $"debits for {date}");
            balance.NetBalance.Should().Be(expectedCredits - expectedDebits, $"net for {date}");
        }
    }

    [Fact]
    public async Task ConcurrentWrites_50SimultaneousPosts_NoBalanceLost()
    {
        const int concurrentCount = 50;
        const decimal amountEach = 100m;
        var date = new DateOnly(2025, 6, 15);

        // 50 simultaneous credits of 100 each → expected total credits = 5000
        var tasks = Enumerable.Range(1, concurrentCount).Select(i =>
            HttpClient.PostAsJsonAsync("transactions", new
            {
                Amount = amountEach,
                Type = "Credit",
                Description = $"Concurrent-{i}",
                OccurredOn = date
            })).ToArray();

        HttpResponseMessage[] responses = await Task.WhenAll(tasks);

        responses.Should().AllSatisfy(r =>
            r.StatusCode.Should().Be(HttpStatusCode.Created),
            "all 50 concurrent POSTs must succeed");

        await WaitForMessagesProcessedAsync(5000);

        HttpResponseMessage balanceResponse = await HttpClient.GetAsync($"daily-balances/{date:yyyy-MM-dd}");
        balanceResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var balance = await balanceResponse.Content.ReadFromJsonAsync<DailyBalanceResponse>();
        balance!.TotalCredits.Should().Be(concurrentCount * amountEach,
            "no concurrent credit should be lost in the upsert");
    }
}
