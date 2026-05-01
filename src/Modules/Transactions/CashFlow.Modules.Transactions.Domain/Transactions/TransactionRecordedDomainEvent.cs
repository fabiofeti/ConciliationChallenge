using CashFlow.Common.Domain;

namespace CashFlow.Modules.Transactions.Domain.Transactions;

public sealed class TransactionRecordedDomainEvent : DomainEvent
{
    public TransactionRecordedDomainEvent(
        Guid transactionId,
        decimal amount,
        TransactionType type,
        string description,
        DateOnly occurredOn)
    {
        TransactionId = transactionId;
        Amount = amount;
        Type = type;
        Description = description;
        OccurredOn = occurredOn;
    }

    public Guid TransactionId { get; init; }

    public decimal Amount { get; init; }

    public TransactionType Type { get; init; }

    public string Description { get; init; }

    public DateOnly OccurredOn { get; init; }
}
