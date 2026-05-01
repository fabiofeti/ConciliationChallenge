using System.Text.Json.Serialization;
using CashFlow.Common.Application;
using CashFlow.Common.Infrastructure;
using CashFlow.Common.Infrastructure.Configuration;
using CashFlow.Common.Presentation.Endpoints;
using CashFlow.Modules.Consolidation.Infrastructure;
using CashFlow.Modules.Transactions.Infrastructure;
using Scalar.AspNetCore;
using Serilog;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, loggerConfig) =>
    loggerConfig.ReadFrom.Configuration(context.Configuration));

builder.Services.AddOpenApi();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

string connectionString = builder.Configuration.GetConnectionStringOrThrow("CashFlowDb");

builder.Services.AddInfrastructure(connectionString);

builder.Services.AddTransactionsModule(builder.Configuration);

builder.Services.AddConsolidationModule(builder.Configuration);

builder.Services.AddApplication([
    CashFlow.Modules.Transactions.Application.AssemblyReference.Assembly,
    CashFlow.Modules.Consolidation.Application.AssemblyReference.Assembly
]);

builder.Services.AddEndpoints([]);

WebApplication app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapEndpoints();

await TransactionsModule.MigrateAsync(app.Services);
await ConsolidationModule.MigrateAsync(app.Services);

app.Run();

public partial class Program;
