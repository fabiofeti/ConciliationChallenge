using CashFlow.Common.Application.EventBus;
using CashFlow.Modules.Consolidation.Application.DailyBalances.ApplyTransaction;
using CashFlow.Modules.Transactions.IntegrationEvents;
using MediatR;

namespace CashFlow.Modules.Consolidation.Presentation.Transactions;

internal sealed class TransactionRecordedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<TransactionRecordedIntegrationEvent>
{
    public override async Task Handle(
        TransactionRecordedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        await sender.Send(
            new ApplyTransactionCommand(
                integrationEvent.OccurredOn,
                integrationEvent.Amount,
                integrationEvent.Type),
            cancellationToken);
    }
}
