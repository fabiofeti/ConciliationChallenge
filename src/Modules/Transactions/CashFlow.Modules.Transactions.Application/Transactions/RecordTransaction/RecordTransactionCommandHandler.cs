using CashFlow.Common.Application.Messaging;
using CashFlow.Common.Domain;
using CashFlow.Modules.Transactions.Domain.Transactions;

namespace CashFlow.Modules.Transactions.Application.Transactions.RecordTransaction;

internal sealed class RecordTransactionCommandHandler(
    ITransactionRepository transactionRepository,
    ITransactionUnitOfWork unitOfWork)
    : ICommandHandler<RecordTransactionCommand, Guid>
{
    public async Task<Result<Guid>> Handle(RecordTransactionCommand command, CancellationToken cancellationToken)
    {
        Result<Transaction> result = Transaction.Create(
            command.Amount,
            command.Type,
            command.Description,
            command.OccurredOn);

        if (result.IsFailure)
        {
            return Result.Failure<Guid>(result.Error);
        }

        Transaction transaction = result.Value;

        await transactionRepository.AddAsync(transaction, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return transaction.Id;
    }
}
