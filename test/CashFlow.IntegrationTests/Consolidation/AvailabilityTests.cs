using System.Net;
using System.Net.Http.Json;
using CashFlow.IntegrationTests.Abstractions;

namespace CashFlow.IntegrationTests.Consolidation;

/// <summary>
/// Verifies the NFR: the Transaction endpoint stays available regardless of Consolidation state.
/// </summary>
public class AvailabilityTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task RecordTransaction_Always_Returns201_Regardless_Of_ConsolidationState()
    {
        // POST 10 transactions without waiting for consolidation — must all succeed
        var tasks = Enumerable.Range(1, 10).Select(i =>
            HttpClient.PostAsJsonAsync("transactions", new
            {
                Amount = (decimal)(i * 10),
                Type = i % 2 == 0 ? "Credit" : "Debit",
                Description = $"Availability-test-{i}",
                OccurredOn = new DateOnly(2025, 4, 1)
            }));

        HttpResponseMessage[] responses = await Task.WhenAll(tasks);

        responses.Should().AllSatisfy(r =>
            r.StatusCode.Should().Be(HttpStatusCode.Created));
    }
}
