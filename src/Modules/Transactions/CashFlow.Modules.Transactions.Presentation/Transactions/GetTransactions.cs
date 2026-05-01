using CashFlow.Common.Domain;
using CashFlow.Common.Presentation.Endpoints;
using CashFlow.Common.Presentation.Results;
using CashFlow.Modules.Transactions.Application.Transactions.GetTransactions;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CashFlow.Modules.Transactions.Presentation.Transactions;

internal sealed class GetTransactions : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("transactions", async (DateOnly date, ISender sender) =>
        {
            Result<IReadOnlyList<TransactionResponse>> result =
                await sender.Send(new GetTransactionsQuery(date));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.ReadTransactions)
        .WithTags(Tags.Transactions);
    }
}
