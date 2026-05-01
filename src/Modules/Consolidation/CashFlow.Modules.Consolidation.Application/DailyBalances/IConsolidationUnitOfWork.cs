namespace CashFlow.Modules.Consolidation.Application.DailyBalances;

public interface IConsolidationUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
