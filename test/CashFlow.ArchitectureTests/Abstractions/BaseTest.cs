using System.Reflection;
using CashFlow.Modules.Consolidation.Domain.DailyBalances;
using CashFlow.Modules.Consolidation.Infrastructure;
using CashFlow.Modules.Transactions.Domain.Transactions;
using CashFlow.Modules.Transactions.Infrastructure;

namespace CashFlow.ArchitectureTests.Abstractions;

public abstract class BaseTest
{
    // Transactions module assemblies
    protected static readonly Assembly TxDomainAssembly =
        typeof(Transaction).Assembly;

    protected static readonly Assembly TxApplicationAssembly =
        typeof(Modules.Transactions.Application.AssemblyReference).Assembly;

    protected static readonly Assembly TxInfrastructureAssembly =
        typeof(TransactionsModule).Assembly;

    protected static readonly Assembly TxPresentationAssembly =
        typeof(Modules.Transactions.Presentation.AssemblyReference).Assembly;

    // Consolidation module assemblies
    protected static readonly Assembly ConDomainAssembly =
        typeof(DailyBalance).Assembly;

    protected static readonly Assembly ConApplicationAssembly =
        typeof(Modules.Consolidation.Application.AssemblyReference).Assembly;

    protected static readonly Assembly ConInfrastructureAssembly =
        typeof(ConsolidationModule).Assembly;

    protected static readonly Assembly ConPresentationAssembly =
        typeof(Modules.Consolidation.Presentation.AssemblyReference).Assembly;
}
