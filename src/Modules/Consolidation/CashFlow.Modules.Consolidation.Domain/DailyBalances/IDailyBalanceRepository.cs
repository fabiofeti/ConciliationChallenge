namespace CashFlow.Modules.Consolidation.Domain.DailyBalances;

public interface IDailyBalanceRepository
{
    Task<DailyBalance?> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default);

    Task AddAsync(DailyBalance dailyBalance, CancellationToken cancellationToken = default);
}
