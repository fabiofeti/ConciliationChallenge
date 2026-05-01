using System.Data;
using System.Data.Common;
using CashFlow.Common.Application.Clock;
using CashFlow.Common.Application.Data;
using CashFlow.Common.Application.EventBus;
using CashFlow.Common.Infrastructure.Inbox;
using CashFlow.Common.Infrastructure.Serialization;
using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace CashFlow.Modules.Consolidation.Infrastructure.Inbox;

internal sealed class ProcessInboxBackgroundService(
    IServiceScopeFactory serviceScopeFactory,
    IConfiguration configuration,
    ILogger<ProcessInboxBackgroundService> logger) : BackgroundService
{
    private const string ModuleName = "Consolidation";
    private const int BatchSize = 1000;
    private TimeSpan Interval =>
        TimeSpan.FromSeconds(configuration.GetValue<int>("Consolidation:Inbox:IntervalSeconds", 10));

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessInboxMessagesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "{Module} - Unhandled exception in inbox processing loop", ModuleName);
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task ProcessInboxMessagesAsync(CancellationToken ct)
    {
        logger.LogDebug("{Module} - Beginning to process inbox messages", ModuleName);

        using IServiceScope scope = serviceScopeFactory.CreateScope();

        IDbConnectionFactory dbConnectionFactory =
            scope.ServiceProvider.GetRequiredService<IDbConnectionFactory>();

        IDateTimeProvider dateTimeProvider =
            scope.ServiceProvider.GetRequiredService<IDateTimeProvider>();

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();
        await using DbTransaction transaction = await connection.BeginTransactionAsync(ct);

        IReadOnlyList<InboxMessageResponse> inboxMessages =
            await GetInboxMessagesAsync(connection, transaction);

        foreach (InboxMessageResponse inboxMessage in inboxMessages)
        {
            Exception? exception = null;

            try
            {
                IIntegrationEvent integrationEvent = JsonConvert.DeserializeObject<IIntegrationEvent>(
                    inboxMessage.Content,
                    SerializerSettings.Instance)!;

                IEnumerable<IIntegrationEventHandler> handlers = IntegrationEventHandlersFactory.GetHandlers(
                    integrationEvent.GetType(),
                    scope.ServiceProvider,
                    Presentation.AssemblyReference.Assembly);

                foreach (IIntegrationEventHandler handler in handlers)
                {
                    await handler.Handle(integrationEvent, ct);
                }
            }
            catch (Exception caughtException)
            {
                logger.LogError(
                    caughtException,
                    "{Module} - Exception while processing inbox message {MessageId}",
                    ModuleName,
                    inboxMessage.Id);

                exception = caughtException;
            }

            await UpdateInboxMessageAsync(connection, transaction, inboxMessage, dateTimeProvider.UtcNow, exception);
        }

        await transaction.CommitAsync(ct);

        logger.LogDebug("{Module} - Completed processing inbox messages", ModuleName);
    }

    private static async Task<IReadOnlyList<InboxMessageResponse>> GetInboxMessagesAsync(
        IDbConnection connection,
        IDbTransaction transaction)
    {
        string sql =
            $"""
             SELECT
                id AS {nameof(InboxMessageResponse.Id)},
                content AS {nameof(InboxMessageResponse.Content)}
             FROM consolidation.inbox_messages
             WHERE processed_on_utc IS NULL
             ORDER BY occurred_on_utc
             LIMIT {BatchSize}
             FOR UPDATE SKIP LOCKED
             """;

        IEnumerable<InboxMessageResponse> inboxMessages = await connection.QueryAsync<InboxMessageResponse>(
            sql,
            transaction: transaction);

        return inboxMessages.ToList();
    }

    private static async Task UpdateInboxMessageAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        InboxMessageResponse inboxMessage,
        DateTime processedOnUtc,
        Exception? exception)
    {
        const string sql =
            """
            UPDATE consolidation.inbox_messages
            SET processed_on_utc = @ProcessedOnUtc,
                error = @Error
            WHERE id = @Id
            """;

        await connection.ExecuteAsync(
            sql,
            new
            {
                inboxMessage.Id,
                ProcessedOnUtc = processedOnUtc,
                Error = exception?.ToString()
            },
            transaction: transaction);
    }

    internal sealed record InboxMessageResponse(Guid Id, string Content);
}
