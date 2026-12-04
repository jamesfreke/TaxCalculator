using DbUp.Engine.Output;
using Microsoft.Data.SqlClient;
using TaxCalculator.Database;

namespace TaxCalculator.IntegrationTests.Infrastructure;

/// <summary>
/// Creates a uniquely named LocalDB database, migrates it with the real DbUp scripts and drops it afterwards.
/// Override the server with the TAXCALCULATOR_TEST_SERVER environment variable (e.g. in CI).
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    private readonly string _server = Environment.GetEnvironmentVariable("TAXCALCULATOR_TEST_SERVER") ?? @"(localdb)\MSSQLLocalDB";
    private readonly string _databaseName = $"TaxCalculator_Tests_{Guid.NewGuid():N}";

    public string ConnectionString => Build(_databaseName);

    public Task InitializeAsync()
    {
        var result = DatabaseMigrator.Upgrade(ConnectionString, createIfMissing: true, log: new NoOpUpgradeLog());
        if (!result.Successful)
        {
            throw new InvalidOperationException("Test database migration failed.", result.Error);
        }
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        SqlConnection.ClearAllPools();
        await using var connection = new SqlConnection(Build("master"));
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_databaseName}];";
        await command.ExecuteNonQueryAsync();
    }

    private string Build(string database) => new SqlConnectionStringBuilder
    {
        DataSource = _server,
        InitialCatalog = database,
        IntegratedSecurity = true,
        TrustServerCertificate = true
    }.ConnectionString;
}

[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
    public const string Name = "Database";
}
