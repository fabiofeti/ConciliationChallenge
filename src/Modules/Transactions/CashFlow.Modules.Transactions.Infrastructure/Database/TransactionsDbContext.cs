using CashFlow.Common.Infrastructure.Inbox;
using CashFlow.Common.Infrastructure.Outbox;
using CashFlow.Modules.Transactions.Domain.Transactions;
using CashFlow.Modules.Transactions.Infrastructure.Transactions;
using Microsoft.EntityFrameworkCore;

namespace CashFlow.Modules.Transactions.Infrastructure.Database;

public sealed class TransactionsDbContext(DbContextOptions<TransactionsDbContext> options)
    : DbContext(options), CashFlow.Modules.Transactions.Application.Transactions.ITransactionUnitOfWork
{
    internal DbSet<Transaction> Transactions { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Transactions);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new TransactionConfiguration());
    }
}
