namespace EasyScale.IntegrationTests.Fixtures;

[CollectionDefinition(Name)]
public sealed class IntegrationTestGroup : ICollectionFixture<IntegrationTestFixture>
{
    public const string Name = "integration";
}
