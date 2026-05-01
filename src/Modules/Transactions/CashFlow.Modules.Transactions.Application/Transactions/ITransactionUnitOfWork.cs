namespace CashFlow.Modules.Transactions.Application.Transactions;

public interface ITransactionUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
