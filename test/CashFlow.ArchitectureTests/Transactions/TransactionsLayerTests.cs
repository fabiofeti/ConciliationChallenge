using CashFlow.ArchitectureTests.Abstractions;
using NetArchTest.Rules;

namespace CashFlow.ArchitectureTests.Transactions;

public class TransactionsLayerTests : BaseTest
{
    [Fact]
    public void Domain_ShouldNotDependOn_Application() =>
        Types.InAssembly(TxDomainAssembly)
            .Should().NotHaveDependencyOn(TxApplicationAssembly.GetName().Name)
            .GetResult().ShouldBeSuccessful();

    [Fact]
    public void Domain_ShouldNotDependOn_Infrastructure() =>
        Types.InAssembly(TxDomainAssembly)
            .Should().NotHaveDependencyOn(TxInfrastructureAssembly.GetName().Name)
            .GetResult().ShouldBeSuccessful();

    [Fact]
    public void Application_ShouldNotDependOn_Infrastructure() =>
        Types.InAssembly(TxApplicationAssembly)
            .Should().NotHaveDependencyOn(TxInfrastructureAssembly.GetName().Name)
            .GetResult().ShouldBeSuccessful();

    [Fact]
    public void Application_ShouldNotDependOn_Presentation() =>
        Types.InAssembly(TxApplicationAssembly)
            .Should().NotHaveDependencyOn(TxPresentationAssembly.GetName().Name)
            .GetResult().ShouldBeSuccessful();

    [Fact]
    public void Presentation_ShouldNotDependOn_Infrastructure() =>
        Types.InAssembly(TxPresentationAssembly)
            .Should().NotHaveDependencyOn(TxInfrastructureAssembly.GetName().Name)
            .GetResult().ShouldBeSuccessful();
}
