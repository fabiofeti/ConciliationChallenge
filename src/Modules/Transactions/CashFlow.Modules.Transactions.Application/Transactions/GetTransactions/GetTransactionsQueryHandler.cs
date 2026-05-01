using System.Data.Common;
using CashFlow.Common.Application.Data;
using CashFlow.Common.Application.Messaging;
using CashFlow.Common.Domain;
using Dapper;

namespace CashFlow.Modules.Transactions.Application.Transactions.GetTransactions;

internal sealed class GetTransactionsQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetTransactionsQuery, IReadOnlyList<TransactionResponse>>
{
    public async Task<Result<IReadOnlyList<TransactionResponse>>> Handle(
        GetTransactionsQuery query,
        CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        const string sql =
            """
            SELECT
                id AS Id,
                amount AS Amount,
                type AS Type,
                description AS Description,
                occurred_on AS OccurredOn
            FROM transactions.transactions
            WHERE occurred_on = @Date
            ORDER BY occurred_on
            """;

        IEnumerable<TransactionResponse> transactions = await connection.QueryAsync<TransactionResponse>(
            sql,
            new { query.Date });

        return transactions.ToList();
    }
}
