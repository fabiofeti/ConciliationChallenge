using System.Data.Common;
using CashFlow.Common.Application.Data;
using CashFlow.Common.Application.EventBus;
using CashFlow.Common.Infrastructure.Inbox;
using CashFlow.Common.Infrastructure.Serialization;
using Dapper;
using Newtonsoft.Json;

namespace CashFlow.Modules.Consolidation.Infrastructure.Inbox;

internal sealed class IntegrationEventConsumer<TIntegrationEvent>(IDbConnectionFactory dbConnectionFactory)
    : IntegrationEventHandler<TIntegrationEvent>
    where TIntegrationEvent : IntegrationEvent
{
    public override async Task Handle(TIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        var inboxMessage = new InboxMessage
        {
            Id = integrationEvent.Id,
            Type = integrationEvent.GetType().Name,
            Content = JsonConvert.SerializeObject(integrationEvent, SerializerSettings.Instance),
            OccurredOnUtc = integrationEvent.OccurredOnUtc
        };

        const string sql =
            """
            INSERT INTO consolidation.inbox_messages(id, type, content, occurred_on_utc)
            VALUES (@Id, @Type, @Content::jsonb, @OccurredOnUtc)
            ON CONFLICT DO NOTHING
            """;

        await connection.ExecuteAsync(sql, inboxMessage);
    }
}
