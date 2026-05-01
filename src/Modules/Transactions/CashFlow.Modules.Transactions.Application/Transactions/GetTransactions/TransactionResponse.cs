namespace CashFlow.Modules.Transactions.Application.Transactions.GetTransactions;

public sealed record TransactionResponse(
    Guid Id,
    decimal Amount,
    string Type,
    string Description,
    DateOnly OccurredOn);
