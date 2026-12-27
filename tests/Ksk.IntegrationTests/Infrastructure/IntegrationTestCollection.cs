namespace Ksk.IntegrationTests.Infrastructure;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class IntegrationTestCollection : ICollectionFixture<PostgreSqlWebAppFixture>
{
    public const string Name = "KskPostgreSqlIntegration";
}
