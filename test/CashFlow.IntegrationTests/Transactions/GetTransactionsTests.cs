using System.Net;
using System.Net.Http.Json;
using CashFlow.IntegrationTests.Abstractions;
using CashFlow.Modules.Transactions.Application.Transactions.GetTransactions;

namespace CashFlow.IntegrationTests.Transactions;

public class GetTransactionsTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetTransactions_WhenNoneExist_ReturnsEmptyList()
    {
        string date = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");

        HttpResponseMessage response = await HttpClient.GetAsync($"transactions?date={date}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<List<TransactionResponse>>();
        body.Should().BeEmpty();
    }

    [Fact]
    public async Task GetTransactions_AfterRecording_ReturnsTransactions()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);

        await HttpClient.PostAsJsonAsync("transactions", new
        {
            Amount = 150m,
            Type = "Credit",
            Description = "Sale",
            OccurredOn = today
        });

        string date = today.ToString("yyyy-MM-dd");
        HttpResponseMessage response = await HttpClient.GetAsync($"transactions?date={date}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<List<TransactionResponse>>();
        body.Should().HaveCountGreaterThanOrEqualTo(1);
    }
}
