using CashFlow.Common.Domain;

namespace CashFlow.Modules.Transactions.Domain.Transactions;

public static class TransactionErrors
{
    public static readonly Error InvalidAmount = Error.Problem(
        "Transaction.InvalidAmount",
        "Amount must be greater than zero.");

    public static readonly Error NotFound = Error.NotFound(
        "Transaction.NotFound",
        "Transaction was not found.");
}
