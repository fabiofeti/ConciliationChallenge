using CashFlow.Common.Application.Messaging;

namespace CashFlow.Modules.Consolidation.Application.DailyBalances.GetDailyBalance;

public sealed record GetDailyBalanceQuery(DateOnly Date) : IQuery<DailyBalanceResponse>;
