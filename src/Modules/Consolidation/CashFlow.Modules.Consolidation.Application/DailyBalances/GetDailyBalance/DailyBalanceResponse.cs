namespace CashFlow.Modules.Consolidation.Application.DailyBalances.GetDailyBalance;

public sealed record DailyBalanceResponse(
    DateOnly Date,
    decimal TotalDebits,
    decimal TotalCredits,
    decimal NetBalance);
