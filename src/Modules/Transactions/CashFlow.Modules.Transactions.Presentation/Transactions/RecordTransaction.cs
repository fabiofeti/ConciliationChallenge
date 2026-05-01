using CashFlow.Common.Domain;
using CashFlow.Common.Presentation.Endpoints;
using CashFlow.Common.Presentation.Results;
using CashFlow.Modules.Transactions.Application.Transactions.RecordTransaction;
using CashFlow.Modules.Transactions.Domain.Transactions;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CashFlow.Modules.Transactions.Presentation.Transactions;

internal sealed class RecordTransaction : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("transactions", async (Request request, ISender sender) =>
        {
            Result<Guid> result = await sender.Send(new RecordTransactionCommand(
                request.Amount,
                request.Type,
                request.Description,
                request.OccurredOn));

            return result.Match(id => Results.Created($"/transactions/{id}", id), ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.RecordTransaction)
        .WithTags(Tags.Transactions);
    }

    internal sealed record Request(
        decimal Amount,
        TransactionType Type,
        string Description,
        DateOnly OccurredOn);
}
