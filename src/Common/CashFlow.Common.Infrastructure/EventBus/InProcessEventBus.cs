using CashFlow.Common.Application.EventBus;
using Microsoft.Extensions.DependencyInjection;

namespace CashFlow.Common.Infrastructure.EventBus;

internal sealed class InProcessEventBus(IServiceScopeFactory serviceScopeFactory) : IEventBus
{
    public async Task PublishAsync<T>(T integrationEvent, CancellationToken cancellationToken = default)
        where T : IIntegrationEvent
    {
        using IServiceScope scope = serviceScopeFactory.CreateScope();

        IEnumerable<IIntegrationEventHandler<T>> handlers =
            scope.ServiceProvider.GetServices<IIntegrationEventHandler<T>>();

        foreach (IIntegrationEventHandler<T> handler in handlers)
        {
            await handler.Handle(integrationEvent, cancellationToken);
        }
    }
}
