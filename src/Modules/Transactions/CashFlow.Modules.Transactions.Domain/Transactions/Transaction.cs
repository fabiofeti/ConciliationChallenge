using CashFlow.Common.Domain;

namespace CashFlow.Modules.Transactions.Domain.Transactions;

public sealed class Transaction : Entity
{
    private Transaction() { }

    public Guid Id { get; private set; }

    public decimal Amount { get; private set; }

    public TransactionType Type { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public DateOnly OccurredOn { get; private set; }

    public static Result<Transaction> Create(
        decimal amount,
        TransactionType type,
        string description,
        DateOnly occurredOn)
    {
        if (amount <= 0)
        {
            return Result.Failure<Transaction>(TransactionErrors.InvalidAmount);
        }

        var transaction = new Transaction
        {
            Id = Guid.NewGuid(),
            Amount = amount,
            Type = type,
            Description = description,
            OccurredOn = occurredOn
        };

        transaction.Raise(new TransactionRecordedDomainEvent(
            transaction.Id,
            transaction.Amount,
            transaction.Type,
            transaction.Description,
            transaction.OccurredOn));

        return transaction;
    }
}
