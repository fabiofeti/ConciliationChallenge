using CashFlow.ArchitectureTests.Abstractions;
using CashFlow.Common.Application.EventBus;
using NetArchTest.Rules;

namespace CashFlow.ArchitectureTests.Transactions;

public class TransactionsPresentationTests : BaseTest
{
    [Fact]
    public void IntegrationEventHandlers_Should_BeSealed() =>
        Types.InAssembly(TxPresentationAssembly)
            .That().ImplementInterface(typeof(IIntegrationEventHandler<>))
                   .Or().Inherit(typeof(IntegrationEventHandler<>))
            .Should().BeSealed().GetResult().ShouldBeSuccessful();

    [Fact]
    public void IntegrationEventHandlers_Should_NotBePublic() =>
        Types.InAssembly(TxPresentationAssembly)
            .That().ImplementInterface(typeof(IIntegrationEventHandler<>))
                   .Or().Inherit(typeof(IntegrationEventHandler<>))
            .Should().NotBePublic().GetResult().ShouldBeSuccessful();

    [Fact]
    public void IntegrationEventHandlers_Should_HaveIntegrationEventHandlerSuffix() =>
        Types.InAssembly(TxPresentationAssembly)
            .That().ImplementInterface(typeof(IIntegrationEventHandler<>))
                   .Or().Inherit(typeof(IntegrationEventHandler<>))
            .Should().HaveNameEndingWith("IntegrationEventHandler")
            .GetResult().ShouldBeSuccessful();
}
