using CashFlow.Common.Infrastructure.Inbox;
using CashFlow.Common.Infrastructure.Outbox;
using CashFlow.Modules.Consolidation.Domain.DailyBalances;
using CashFlow.Modules.Consolidation.Infrastructure.DailyBalances;
using Microsoft.EntityFrameworkCore;

namespace CashFlow.Modules.Consolidation.Infrastructure.Database;

public sealed class ConsolidationDbContext(DbContextOptions<ConsolidationDbContext> options)
    : DbContext(options), CashFlow.Modules.Consolidation.Application.DailyBalances.IConsolidationUnitOfWork
{
    internal DbSet<DailyBalance> DailyBalances { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Consolidation);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new DailyBalanceConfiguration());
    }
}
