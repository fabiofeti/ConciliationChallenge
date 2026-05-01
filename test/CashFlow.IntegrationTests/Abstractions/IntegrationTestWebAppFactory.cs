using CashFlow.Common.Infrastructure.Outbox;
using CashFlow.Modules.Consolidation.Infrastructure.Database;
using CashFlow.Modules.Transactions.Infrastructure.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Testcontainers.PostgreSql;

namespace CashFlow.IntegrationTests.Abstractions;

public class IntegrationTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _dbContainer = new PostgreSqlBuilder()
        .WithImage("postgres:16")
        .WithDatabase("cashflow_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        await _dbContainer.StopAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Transactions:Outbox:IntervalSeconds"] = "1",
                ["Consolidation:Inbox:IntervalSeconds"] = "1",
            });
        });

        builder.ConfigureTestServices(services =>
        {
            string testConnectionString = _dbContainer.GetConnectionString()
                + ";Maximum Pool Size=50";

            // Replace NpgsqlDataSource used by IDbConnectionFactory (Dapper / background services)
            services.RemoveAll<NpgsqlDataSource>();
            services.AddSingleton(new NpgsqlDataSourceBuilder(testConnectionString).Build());

            // Replace TransactionsDbContext with test container connection
            services.RemoveAll<DbContextOptions<TransactionsDbContext>>();
            services.AddDbContext<TransactionsDbContext>((sp, options) =>
                options
                    .UseNpgsql(testConnectionString, o =>
                        o.MigrationsHistoryTable(HistoryRepository.DefaultTableName, "transactions"))
                    .UseSnakeCaseNamingConvention()
                    .AddInterceptors(sp.GetRequiredService<InsertOutboxMessagesInterceptor>()));

            // Replace ConsolidationDbContext with test container connection
            services.RemoveAll<DbContextOptions<ConsolidationDbContext>>();
            services.AddDbContext<ConsolidationDbContext>((sp, options) =>
                options
                    .UseNpgsql(testConnectionString, o =>
                        o.MigrationsHistoryTable(HistoryRepository.DefaultTableName, "consolidation"))
                    .UseSnakeCaseNamingConvention());

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
            })
            .AddScheme<TestAuthHandlerOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
        });
    }
}
