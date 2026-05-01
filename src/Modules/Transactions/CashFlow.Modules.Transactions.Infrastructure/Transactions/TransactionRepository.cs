using CashFlow.Modules.Transactions.Domain.Transactions;
using CashFlow.Modules.Transactions.Infrastructure.Database;

namespace CashFlow.Modules.Transactions.Infrastructure.Transactions;

internal sealed class TransactionRepository(TransactionsDbContext dbContext) : ITransactionRepository
{
    public async Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default)
    {
        await dbContext.Transactions.AddAsync(transaction, cancellationToken);
    }
}
