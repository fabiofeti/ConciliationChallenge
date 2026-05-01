using System.Data.Common;
using CashFlow.Common.Application.Data;
using CashFlow.Common.Application.Messaging;
using CashFlow.Common.Domain;
using CashFlow.Modules.Consolidation.Domain.DailyBalances;
using Dapper;

namespace CashFlow.Modules.Consolidation.Application.DailyBalances.GetDailyBalance;

internal sealed class GetDailyBalanceQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetDailyBalanceQuery, DailyBalanceResponse>
{
    public async Task<Result<DailyBalanceResponse>> Handle(
        GetDailyBalanceQuery query,
        CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        const string sql =
            """
            SELECT
                date AS Date,
                total_debits AS TotalDebits,
                total_credits AS TotalCredits,
                total_credits - total_debits AS NetBalance
            FROM consolidation.daily_balances
            WHERE date = @Date
            """;

        DailyBalanceResponse? response = await connection.QuerySingleOrDefaultAsync<DailyBalanceResponse>(
            sql,
            new { query.Date });

        if (response is null)
        {
            return Result.Failure<DailyBalanceResponse>(DailyBalanceErrors.NotFound);
        }

        return response;
    }
}
