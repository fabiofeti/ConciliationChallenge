using CashFlow.Common.Application.Messaging;

namespace CashFlow.Modules.Transactions.Application.Transactions.GetTransactions;

public sealed record GetTransactionsQuery(DateOnly Date) : IQuery<IReadOnlyList<TransactionResponse>>;
