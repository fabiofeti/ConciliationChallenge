using CashFlow.Common.Domain;

namespace CashFlow.Modules.Consolidation.Domain.DailyBalances;

public sealed class DailyBalance : Entity
{
    private DailyBalance() { }

    public DateOnly Date { get; private set; }

    public decimal TotalDebits { get; private set; }

    public decimal TotalCredits { get; private set; }

    public decimal NetBalance => TotalCredits - TotalDebits;

    public static DailyBalance Create(DateOnly date) =>
        new() { Date = date, TotalDebits = 0, TotalCredits = 0 };

    public void Apply(string type, decimal amount)
    {
        if (string.Equals(type, "Debit", StringComparison.OrdinalIgnoreCase))
        {
            TotalDebits += amount;
        }
        else
        {
            TotalCredits += amount;
        }
    }
}
