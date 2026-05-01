using CashFlow.Common.Domain;
using CashFlow.Common.Presentation.Endpoints;
using CashFlow.Common.Presentation.Results;
using CashFlow.Modules.Consolidation.Application.DailyBalances.GetDailyBalance;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CashFlow.Modules.Consolidation.Presentation.DailyBalances;

internal sealed class GetDailyBalance : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("daily-balances/{date}", async (DateOnly date, ISender sender) =>
        {
            Result<DailyBalanceResponse> result = await sender.Send(new GetDailyBalanceQuery(date));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.ReadDailyBalances)
        .WithTags(Tags.DailyBalances);
    }
}
