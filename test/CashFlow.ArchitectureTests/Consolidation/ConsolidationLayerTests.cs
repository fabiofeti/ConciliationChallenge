using CashFlow.ArchitectureTests.Abstractions;
using NetArchTest.Rules;

namespace CashFlow.ArchitectureTests.Consolidation;

public class ConsolidationLayerTests : BaseTest
{
    [Fact]
    public void Domain_ShouldNotDependOn_Application() =>
        Types.InAssembly(ConDomainAssembly)
            .Should().NotHaveDependencyOn(ConApplicationAssembly.GetName().Name)
            .GetResult().ShouldBeSuccessful();

    [Fact]
    public void Domain_ShouldNotDependOn_Infrastructure() =>
        Types.InAssembly(ConDomainAssembly)
            .Should().NotHaveDependencyOn(ConInfrastructureAssembly.GetName().Name)
            .GetResult().ShouldBeSuccessful();

    [Fact]
    public void Application_ShouldNotDependOn_Infrastructure() =>
        Types.InAssembly(ConApplicationAssembly)
            .Should().NotHaveDependencyOn(ConInfrastructureAssembly.GetName().Name)
            .GetResult().ShouldBeSuccessful();

    [Fact]
    public void Application_ShouldNotDependOn_Presentation() =>
        Types.InAssembly(ConApplicationAssembly)
            .Should().NotHaveDependencyOn(ConPresentationAssembly.GetName().Name)
            .GetResult().ShouldBeSuccessful();

    [Fact]
    public void Presentation_ShouldNotDependOn_Infrastructure() =>
        Types.InAssembly(ConPresentationAssembly)
            .Should().NotHaveDependencyOn(ConInfrastructureAssembly.GetName().Name)
            .GetResult().ShouldBeSuccessful();
}
