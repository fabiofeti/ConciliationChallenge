using CashFlow.Common.Application.Messaging;

namespace CashFlow.Modules.Consolidation.Application.DailyBalances.ApplyTransaction;

public sealed record ApplyTransactionCommand(
    DateOnly Date,
    decimal Amount,
    string Type) : ICommand;
