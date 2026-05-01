namespace CashFlow.IntegrationTests.Abstractions;

[CollectionDefinition(Name)]
public sealed class IntegrationTestCollection : ICollectionFixture<IntegrationTestWebAppFactory>
{
    public const string Name = "IntegrationTests";
}
