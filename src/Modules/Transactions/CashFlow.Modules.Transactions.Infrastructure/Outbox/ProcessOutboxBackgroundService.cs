using System.Data;
using System.Data.Common;
using CashFlow.Common.Application.Clock;
using CashFlow.Common.Application.Data;
using CashFlow.Common.Application.Messaging;
using CashFlow.Common.Domain;
using CashFlow.Common.Infrastructure.Outbox;
using CashFlow.Common.Infrastructure.Serialization;
using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace CashFlow.Modules.Transactions.Infrastructure.Outbox;

internal sealed class ProcessOutboxBackgroundService(
    IServiceScopeFactory serviceScopeFactory,
    IConfiguration configuration,
    ILogger<ProcessOutboxBackgroundService> logger) : BackgroundService
{
    private const string ModuleName = "Transactions";
    private const int BatchSize = 1000;
    private TimeSpan Interval =>
        TimeSpan.FromSeconds(configuration.GetValue<int>("Transactions:Outbox:IntervalSeconds", 10));

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOutboxMessagesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "{Module} - Unhandled exception in outbox processing loop", ModuleName);
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task ProcessOutboxMessagesAsync(CancellationToken ct)
    {
        logger.LogDebug("{Module} - Beginning to process outbox messages", ModuleName);

        using IServiceScope scope = serviceScopeFactory.CreateScope();

        IDbConnectionFactory dbConnectionFactory =
            scope.ServiceProvider.GetRequiredService<IDbConnectionFactory>();

        IDateTimeProvider dateTimeProvider =
            scope.ServiceProvider.GetRequiredService<IDateTimeProvider>();

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();
        await using DbTransaction transaction = await connection.BeginTransactionAsync(ct);

        IReadOnlyList<OutboxMessageResponse> outboxMessages =
            await GetOutboxMessagesAsync(connection, transaction);

        foreach (OutboxMessageResponse outboxMessage in outboxMessages)
        {
            Exception? exception = null;

            try
            {
                IDomainEvent domainEvent = JsonConvert.DeserializeObject<IDomainEvent>(
                    outboxMessage.Content,
                    SerializerSettings.Instance)!;

                IEnumerable<IDomainEventHandler> handlers = DomainEventHandlersFactory.GetHandlers(
                    domainEvent.GetType(),
                    scope.ServiceProvider,
                    Application.AssemblyReference.Assembly);

                foreach (IDomainEventHandler handler in handlers)
                {
                    await handler.Handle(domainEvent, ct);
                }
            }
            catch (Exception caughtException)
            {
                logger.LogError(
                    caughtException,
                    "{Module} - Exception while processing outbox message {MessageId}",
                    ModuleName,
                    outboxMessage.Id);

                exception = caughtException;
            }

            await UpdateOutboxMessageAsync(connection, transaction, outboxMessage, dateTimeProvider.UtcNow, exception);
        }

        await transaction.CommitAsync(ct);

        logger.LogDebug("{Module} - Completed processing outbox messages", ModuleName);
    }

    private static async Task<IReadOnlyList<OutboxMessageResponse>> GetOutboxMessagesAsync(
        IDbConnection connection,
        IDbTransaction transaction)
    {
        string sql =
            $"""
             SELECT
                id AS {nameof(OutboxMessageResponse.Id)},
                content AS {nameof(OutboxMessageResponse.Content)}
             FROM transactions.outbox_messages
             WHERE processed_on_utc IS NULL
             ORDER BY occurred_on_utc
             LIMIT {BatchSize}
             FOR UPDATE SKIP LOCKED
             """;

        IEnumerable<OutboxMessageResponse> outboxMessages = await connection.QueryAsync<OutboxMessageResponse>(
            sql,
            transaction: transaction);

        return outboxMessages.ToList();
    }

    private static async Task UpdateOutboxMessageAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        OutboxMessageResponse outboxMessage,
        DateTime processedOnUtc,
        Exception? exception)
    {
        const string sql =
            """
            UPDATE transactions.outbox_messages
            SET processed_on_utc = @ProcessedOnUtc,
                error = @Error
            WHERE id = @Id
            """;

        await connection.ExecuteAsync(
            sql,
            new
            {
                outboxMessage.Id,
                ProcessedOnUtc = processedOnUtc,
                Error = exception?.ToString()
            },
            transaction: transaction);
    }

    internal sealed record OutboxMessageResponse(Guid Id, string Content);
}
