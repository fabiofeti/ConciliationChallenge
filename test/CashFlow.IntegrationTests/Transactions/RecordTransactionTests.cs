using System.Net;
using System.Net.Http.Json;
using CashFlow.IntegrationTests.Abstractions;

namespace CashFlow.IntegrationTests.Transactions;

public class RecordTransactionTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task RecordTransaction_WithValidDebit_Returns201()
    {
        var request = new
        {
            Amount = 250.00m,
            Type = "Debit",
            Description = "Supplier payment",
            OccurredOn = DateOnly.FromDateTime(DateTime.UtcNow)
        };

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync("transactions", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task RecordTransaction_WithValidCredit_Returns201()
    {
        var request = new
        {
            Amount = 100.00m,
            Type = "Credit",
            Description = "Sale",
            OccurredOn = DateOnly.FromDateTime(DateTime.UtcNow)
        };

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync("transactions", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task RecordTransaction_WithNegativeAmount_Returns400()
    {
        var request = new
        {
            Amount = -50.00m,
            Type = "Credit",
            Description = "Invalid",
            OccurredOn = DateOnly.FromDateTime(DateTime.UtcNow)
        };

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync("transactions", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RecordTransaction_WithZeroAmount_Returns400()
    {
        var request = new
        {
            Amount = 0m,
            Type = "Debit",
            Description = "Zero",
            OccurredOn = DateOnly.FromDateTime(DateTime.UtcNow)
        };

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync("transactions", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RecordTransaction_WithEmptyDescription_Returns400()
    {
        var request = new
        {
            Amount = 100m,
            Type = "Credit",
            Description = "",
            OccurredOn = DateOnly.FromDateTime(DateTime.UtcNow)
        };

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync("transactions", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
