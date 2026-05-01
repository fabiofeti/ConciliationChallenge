using CashFlow.Common.Domain;

namespace CashFlow.Modules.Consolidation.Domain.DailyBalances;

public static class DailyBalanceErrors
{
    public static readonly Error NotFound = Error.NotFound(
        "DailyBalance.NotFound",
        "No consolidated balance found for the given date.");
}
