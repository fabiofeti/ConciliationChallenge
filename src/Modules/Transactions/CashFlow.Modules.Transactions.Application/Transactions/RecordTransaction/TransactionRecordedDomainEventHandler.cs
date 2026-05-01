using CashFlow.Common.Application.EventBus;
using CashFlow.Common.Application.Messaging;
using CashFlow.Modules.Transactions.Domain.Transactions;
using CashFlow.Modules.Transactions.IntegrationEvents;

namespace CashFlow.Modules.Transactions.Application.Transactions.RecordTransaction;

internal sealed class TransactionRecordedDomainEventHandler(IEventBus eventBus)
    : DomainEventHandler<TransactionRecordedDomainEvent>
{
    public override async Task Handle(
        TransactionRecordedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        await eventBus.PublishAsync(
            new TransactionRecordedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.TransactionId,
                domainEvent.Amount,
                domainEvent.Type.ToString(),
                domainEvent.Description,
                domainEvent.OccurredOn),
            cancellationToken);
    }
}
