using CashFlow.Common.Application.Clock;
using CashFlow.Common.Application.Data;
using CashFlow.Common.Application.EventBus;
using CashFlow.Common.Infrastructure.Authentication;
using CashFlow.Common.Infrastructure.Authorization;
using CashFlow.Common.Infrastructure.Clock;
using CashFlow.Common.Infrastructure.Data;
using CashFlow.Common.Infrastructure.EventBus;
using CashFlow.Common.Infrastructure.Outbox;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace CashFlow.Common.Infrastructure;

public static class InfrastructureConfiguration
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string databaseConnectionString)
    {
        services.AddAuthenticationInternal();

        services.AddAuthorizationInternal();

        services.TryAddSingleton<IDateTimeProvider, DateTimeProvider>();

        services.TryAddSingleton<IEventBus, InProcessEventBus>();

        services.TryAddSingleton<InsertOutboxMessagesInterceptor>();

        NpgsqlDataSource npgsqlDataSource = new NpgsqlDataSourceBuilder(databaseConnectionString).Build();
        services.TryAddSingleton(npgsqlDataSource);

        services.TryAddScoped<IDbConnectionFactory, DbConnectionFactory>();

        SqlMapper.AddTypeHandler(new GenericArrayHandler<string>());
        SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());

        return services;
    }
}
