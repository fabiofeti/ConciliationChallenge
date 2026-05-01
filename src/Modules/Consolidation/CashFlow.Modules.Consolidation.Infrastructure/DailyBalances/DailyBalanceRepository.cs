using CashFlow.Modules.Consolidation.Domain.DailyBalances;
using CashFlow.Modules.Consolidation.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace CashFlow.Modules.Consolidation.Infrastructure.DailyBalances;

internal sealed class DailyBalanceRepository(ConsolidationDbContext dbContext) : IDailyBalanceRepository
{
    public async Task<DailyBalance?> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        return await dbContext.DailyBalances
            .FirstOrDefaultAsync(d => d.Date == date, cancellationToken);
    }

    public async Task AddAsync(DailyBalance dailyBalance, CancellationToken cancellationToken = default)
    {
        await dbContext.DailyBalances.AddAsync(dailyBalance, cancellationToken);
    }
}
