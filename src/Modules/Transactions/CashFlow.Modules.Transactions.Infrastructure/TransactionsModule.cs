using CashFlow.Common.Application.Messaging;
using CashFlow.Common.Infrastructure.Configuration;
using CashFlow.Common.Infrastructure.Outbox;
using CashFlow.Common.Presentation.Endpoints;
using CashFlow.Modules.Transactions.Application.Transactions;
using CashFlow.Modules.Transactions.Domain.Transactions;
using CashFlow.Modules.Transactions.Infrastructure.Database;
using CashFlow.Modules.Transactions.Infrastructure.Outbox;
using CashFlow.Modules.Transactions.Infrastructure.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CashFlow.Modules.Transactions.Infrastructure;

public static class TransactionsModule
{
    public static IServiceCollection AddTransactionsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDomainEventHandlers();

        services.AddInfrastructure(configuration);

        services.AddEndpoints(Presentation.AssemblyReference.Assembly);

        return services;
    }

    public static async Task MigrateAsync(IServiceProvider serviceProvider)
    {
        using IServiceScope scope = serviceProvider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<TransactionsDbContext>().Database.MigrateAsync();
    }

    private static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionStringOrThrow("CashFlowDb");

        services.AddDbContext<TransactionsDbContext>((sp, options) =>
            options
                .UseNpgsql(
                    connectionString,
                    npgsqlOptions => npgsqlOptions
                        .MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Transactions))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<InsertOutboxMessagesInterceptor>()));

        services.AddScoped<ITransactionRepository, TransactionRepository>();

        services.AddScoped<ITransactionUnitOfWork>(sp => sp.GetRequiredService<TransactionsDbContext>());

        services.AddHostedService<ProcessOutboxBackgroundService>();
    }

    private static void AddDomainEventHandlers(this IServiceCollection services)
    {
        Type[] domainEventHandlers = Application.AssemblyReference.Assembly
            .GetTypes()
            .Where(t => t.IsAssignableTo(typeof(IDomainEventHandler)))
            .ToArray();

        foreach (Type domainEventHandler in domainEventHandlers)
        {
            services.TryAddScoped(domainEventHandler);

            Type domainEvent = domainEventHandler
                .GetInterfaces()
                .Single(i => i.IsGenericType)
                .GetGenericArguments()
                .Single();

            Type closedIdempotentHandler = typeof(IdempotentDomainEventHandler<>).MakeGenericType(domainEvent);

            services.Decorate(domainEventHandler, closedIdempotentHandler);
        }
    }
}
