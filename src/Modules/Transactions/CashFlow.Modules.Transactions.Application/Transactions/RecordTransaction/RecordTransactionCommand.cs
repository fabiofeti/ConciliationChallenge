using CashFlow.Common.Application.Messaging;
using CashFlow.Modules.Transactions.Domain.Transactions;

namespace CashFlow.Modules.Transactions.Application.Transactions.RecordTransaction;

public sealed record RecordTransactionCommand(
    decimal Amount,
    TransactionType Type,
    string Description,
    DateOnly OccurredOn) : ICommand<Guid>;
