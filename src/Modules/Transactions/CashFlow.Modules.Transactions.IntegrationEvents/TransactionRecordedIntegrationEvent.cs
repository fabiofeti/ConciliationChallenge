using CashFlow.Common.Application.EventBus;

namespace CashFlow.Modules.Transactions.IntegrationEvents;

public sealed class TransactionRecordedIntegrationEvent : IntegrationEvent
{
    public TransactionRecordedIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        Guid transactionId,
        decimal amount,
        string type,
        string description,
        DateOnly occurredOn)
        : base(id, occurredOnUtc)
    {
        TransactionId = transactionId;
        Amount = amount;
        Type = type;
        Description = description;
        OccurredOn = occurredOn;
    }

    public Guid TransactionId { get; init; }

    public decimal Amount { get; init; }

    public string Type { get; init; }

    public string Description { get; init; }

    public DateOnly OccurredOn { get; init; }
}
