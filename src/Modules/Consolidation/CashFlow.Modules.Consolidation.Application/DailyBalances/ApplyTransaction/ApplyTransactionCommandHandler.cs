using System.Data.Common;
using CashFlow.Common.Application.Data;
using CashFlow.Common.Application.Messaging;
using CashFlow.Common.Domain;
using Dapper;

namespace CashFlow.Modules.Consolidation.Application.DailyBalances.ApplyTransaction;

internal sealed class ApplyTransactionCommandHandler(IDbConnectionFactory dbConnectionFactory)
    : ICommandHandler<ApplyTransactionCommand>
{
    public async Task<Result> Handle(ApplyTransactionCommand command, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        // Atomic upsert — safe under concurrent writes for the same date.
        string sql = string.Equals(command.Type, "Debit", StringComparison.OrdinalIgnoreCase)
            ? """
              INSERT INTO consolidation.daily_balances (date, total_debits, total_credits)
              VALUES (@Date, @Amount, 0)
              ON CONFLICT (date) DO UPDATE
                  SET total_debits = consolidation.daily_balances.total_debits + EXCLUDED.total_debits
              """
            : """
              INSERT INTO consolidation.daily_balances (date, total_debits, total_credits)
              VALUES (@Date, 0, @Amount)
              ON CONFLICT (date) DO UPDATE
                  SET total_credits = consolidation.daily_balances.total_credits + EXCLUDED.total_credits
              """;

        await connection.ExecuteAsync(sql, new { command.Date, command.Amount });

        return Result.Success();
    }
}
