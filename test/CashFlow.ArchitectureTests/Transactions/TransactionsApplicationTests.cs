using CashFlow.ArchitectureTests.Abstractions;
using CashFlow.Common.Application.Messaging;
using FluentValidation;
using NetArchTest.Rules;

namespace CashFlow.ArchitectureTests.Transactions;

public class TransactionsApplicationTests : BaseTest
{
    [Fact]
    public void Commands_Should_BeSealed() =>
        Types.InAssembly(TxApplicationAssembly)
            .That().ImplementInterface(typeof(ICommand)).Or().ImplementInterface(typeof(ICommand<>))
            .Should().BeSealed().GetResult().ShouldBeSuccessful();

    [Fact]
    public void Commands_Should_HaveCommandSuffix() =>
        Types.InAssembly(TxApplicationAssembly)
            .That().ImplementInterface(typeof(ICommand)).Or().ImplementInterface(typeof(ICommand<>))
            .Should().HaveNameEndingWith("Command").GetResult().ShouldBeSuccessful();

    [Fact]
    public void CommandHandlers_Should_BeSealed() =>
        Types.InAssembly(TxApplicationAssembly)
            .That().ImplementInterface(typeof(ICommandHandler<>)).Or().ImplementInterface(typeof(ICommandHandler<,>))
            .Should().BeSealed().GetResult().ShouldBeSuccessful();

    [Fact]
    public void CommandHandlers_Should_NotBePublic() =>
        Types.InAssembly(TxApplicationAssembly)
            .That().ImplementInterface(typeof(ICommandHandler<>)).Or().ImplementInterface(typeof(ICommandHandler<,>))
            .Should().NotBePublic().GetResult().ShouldBeSuccessful();

    [Fact]
    public void Queries_Should_BeSealed() =>
        Types.InAssembly(TxApplicationAssembly)
            .That().ImplementInterface(typeof(IQuery<>))
            .Should().BeSealed().GetResult().ShouldBeSuccessful();

    [Fact]
    public void QueryHandlers_Should_BeSealed() =>
        Types.InAssembly(TxApplicationAssembly)
            .That().ImplementInterface(typeof(IQueryHandler<,>))
            .Should().BeSealed().GetResult().ShouldBeSuccessful();

    [Fact]
    public void QueryHandlers_Should_NotBePublic() =>
        Types.InAssembly(TxApplicationAssembly)
            .That().ImplementInterface(typeof(IQueryHandler<,>))
            .Should().NotBePublic().GetResult().ShouldBeSuccessful();

    [Fact]
    public void Validators_Should_BeSealed() =>
        Types.InAssembly(TxApplicationAssembly)
            .That().Inherit(typeof(AbstractValidator<>))
            .Should().BeSealed().GetResult().ShouldBeSuccessful();

    [Fact]
    public void Validators_Should_NotBePublic() =>
        Types.InAssembly(TxApplicationAssembly)
            .That().Inherit(typeof(AbstractValidator<>))
            .Should().NotBePublic().GetResult().ShouldBeSuccessful();

    [Fact]
    public void DomainEventHandlers_Should_BeSealed() =>
        Types.InAssembly(TxApplicationAssembly)
            .That().ImplementInterface(typeof(IDomainEventHandler<>)).Or().Inherit(typeof(DomainEventHandler<>))
            .Should().BeSealed().GetResult().ShouldBeSuccessful();

    [Fact]
    public void DomainEventHandlers_Should_NotBePublic() =>
        Types.InAssembly(TxApplicationAssembly)
            .That().ImplementInterface(typeof(IDomainEventHandler<>)).Or().Inherit(typeof(DomainEventHandler<>))
            .Should().NotBePublic().GetResult().ShouldBeSuccessful();
}
