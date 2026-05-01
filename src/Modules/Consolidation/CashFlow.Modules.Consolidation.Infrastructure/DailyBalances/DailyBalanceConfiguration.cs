using CashFlow.Modules.Consolidation.Domain.DailyBalances;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CashFlow.Modules.Consolidation.Infrastructure.DailyBalances;

internal sealed class DailyBalanceConfiguration : IEntityTypeConfiguration<DailyBalance>
{
    public void Configure(EntityTypeBuilder<DailyBalance> builder)
    {
        builder.ToTable("daily_balances");

        builder.HasKey(d => d.Date);

        builder.Property(d => d.Date).IsRequired();

        builder.Property(d => d.TotalDebits).HasColumnType("numeric(18,2)").IsRequired();

        builder.Property(d => d.TotalCredits).HasColumnType("numeric(18,2)").IsRequired();

        builder.Ignore(d => d.NetBalance);
    }
}
