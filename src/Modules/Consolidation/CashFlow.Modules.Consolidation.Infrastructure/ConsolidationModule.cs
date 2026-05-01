using CashFlow.Common.Application.EventBus;
using CashFlow.Common.Application.Messaging;
using CashFlow.Common.Infrastructure.Configuration;
using CashFlow.Common.Presentation.Endpoints;
using CashFlow.Modules.Consolidation.Application.DailyBalances;
using CashFlow.Modules.Consolidation.Domain.DailyBalances;
using CashFlow.Modules.Consolidation.Infrastructure.DailyBalances;
using CashFlow.Modules.Consolidation.Infrastructure.Database;
using CashFlow.Modules.Consolidation.Infrastructure.Inbox;
using CashFlow.Modules.Transactions.IntegrationEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CashFlow.Modules.Consolidation.Infrastructure;

public static class ConsolidationModule
{
    public static IServiceCollection AddConsolidationModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddIntegrationEventHandlers();

        services.AddInfrastructure(configuration);

        services.AddEndpoints(Presentation.AssemblyReference.Assembly);

        return services;
    }

    public static async Task MigrateAsync(IServiceProvider serviceProvider)
    {
        using IServiceScope scope = serviceProvider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ConsolidationDbContext>().Database.MigrateAsync();
    }

    private static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionStringOrThrow("CashFlowDb");

        services.AddDbContext<ConsolidationDbContext>((sp, options) =>
            options
                .UseNpgsql(
                    connectionString,
                    npgsqlOptions => npgsqlOptions
                        .MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Consolidation))
                .UseSnakeCaseNamingConvention());

        services.AddScoped<IDailyBalanceRepository, DailyBalanceRepository>();

        services.AddScoped<IConsolidationUnitOfWork>(sp => sp.GetRequiredService<ConsolidationDbContext>());

        services.AddScoped<IIntegrationEventHandler<TransactionRecordedIntegrationEvent>,
            IntegrationEventConsumer<TransactionRecordedIntegrationEvent>>();

        services.AddHostedService<ProcessInboxBackgroundService>();
    }

    private static void AddIntegrationEventHandlers(this IServiceCollection services)
    {
        Type[] integrationEventHandlers = Presentation.AssemblyReference.Assembly
            .GetTypes()
            .Where(t => t.IsAssignableTo(typeof(IIntegrationEventHandler)))
            .ToArray();

        foreach (Type integrationEventHandler in integrationEventHandlers)
        {
            services.TryAddScoped(integrationEventHandler);

            Type integrationEvent = integrationEventHandler
                .GetInterfaces()
                .Single(i => i.IsGenericType)
                .GetGenericArguments()
                .Single();

            Type closedIdempotentHandler =
                typeof(IdempotentIntegrationEventHandler<>).MakeGenericType(integrationEvent);

            services.Decorate(integrationEventHandler, closedIdempotentHandler);
        }
    }
}
