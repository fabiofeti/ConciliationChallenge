using CashFlow.Common.Domain;
using MediatR;

namespace CashFlow.Common.Application.Messaging;

public interface IQuery<TResponse> : IRequest<Result<TResponse>>;
