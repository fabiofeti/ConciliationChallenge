using CashFlow.Modules.Consolidation.Infrastructure.Database;
using CashFlow.Modules.Transactions.Infrastructure.Database;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CashFlow.IntegrationTests.Abstractions;

[Collection(IntegrationTestCollection.Name)]
public abstract class BaseIntegrationTest : IAsyncLifetime
{
    private readonly IServiceScope _scope;

    protected readonly ISender Sender;
    protected readonly HttpClient HttpClient;
    protected readonly TransactionsDbContext TransactionsDbContext;
    protected readonly ConsolidationDbContext ConsolidationDbContext;

    protected BaseIntegrationTest(IntegrationTestWebAppFactory factory)
    {
        _scope = factory.Services.CreateScope();
        Sender = _scope.ServiceProvider.GetRequiredService<ISender>();
        HttpClient = factory.CreateClient();
        TransactionsDbContext = _scope.ServiceProvider.GetRequiredService<TransactionsDbContext>();
        ConsolidationDbContext = _scope.ServiceProvider.GetRequiredService<ConsolidationDbContext>();
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await CleanDatabaseAsync();
        _scope.Dispose();
    }

    protected async Task CleanDatabaseAsync()
    {
        await TransactionsDbContext.Database.ExecuteSqlRawAsync(
            "DELETE FROM transactions.outbox_messages; DELETE FROM transactions.transactions;");
        await ConsolidationDbContext.Database.ExecuteSqlRawAsync(
            "DELETE FROM consolidation.inbox_messages; DELETE FROM consolidation.daily_balances;");
    }

    protected async Task WaitForMessagesProcessedAsync(int delayMs = 3000)
    {
        await Task.Delay(delayMs);
    }
}
