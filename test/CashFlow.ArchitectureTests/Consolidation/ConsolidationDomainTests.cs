using System.Reflection;
using CashFlow.ArchitectureTests.Abstractions;
using CashFlow.Common.Domain;
using FluentAssertions;
using NetArchTest.Rules;

namespace CashFlow.ArchitectureTests.Consolidation;

public class ConsolidationDomainTests : BaseTest
{
    [Fact]
    public void DomainEvents_Should_BeSealed()
    {
        Types.InAssembly(ConDomainAssembly)
            .That().ImplementInterface(typeof(IDomainEvent))
            .Or().Inherit(typeof(DomainEvent))
            .Should().BeSealed()
            .GetResult().ShouldBeSuccessful();
    }

    [Fact]
    public void DomainEvents_Should_HaveDomainEventSuffix()
    {
        Types.InAssembly(ConDomainAssembly)
            .That().ImplementInterface(typeof(IDomainEvent))
            .Or().Inherit(typeof(DomainEvent))
            .Should().HaveNameEndingWith("DomainEvent")
            .GetResult().ShouldBeSuccessful();
    }

    [Fact]
    public void Entities_Should_HavePrivateParameterlessConstructor()
    {
        IEnumerable<Type> entityTypes = Types.InAssembly(ConDomainAssembly)
            .That().Inherit(typeof(Entity))
            .GetTypes();

        var failing = new List<Type>();
        foreach (Type t in entityTypes)
        {
            ConstructorInfo[] ctors = t.GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance);
            if (!ctors.Any(c => c.IsPrivate && c.GetParameters().Length == 0))
                failing.Add(t);
        }

        failing.Should().BeEmpty();
    }

    [Fact]
    public void Entities_Should_OnlyHavePrivateConstructors()
    {
        IEnumerable<Type> entityTypes = Types.InAssembly(ConDomainAssembly)
            .That().Inherit(typeof(Entity))
            .GetTypes();

        var failing = new List<Type>();
        foreach (Type t in entityTypes)
        {
            if (t.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length > 0)
                failing.Add(t);
        }

        failing.Should().BeEmpty();
    }
}
