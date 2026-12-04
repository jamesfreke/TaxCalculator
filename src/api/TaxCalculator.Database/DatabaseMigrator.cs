using DbUp;
using DbUp.Engine;
using DbUp.Engine.Output;

namespace TaxCalculator.Database;

/// <summary>
/// Applies the embedded SQL scripts in Scripts/ in name order. DbUp records each script it runs in
/// dbo.SchemaVersions, so a script never runs twice. Never edit a script once it has been deployed:
/// add a new numbered script instead.
/// </summary>
public static class DatabaseMigrator
{
    public static DatabaseUpgradeResult Upgrade(string connectionString, bool createIfMissing = true, IUpgradeLog? log = null)
    {
        if (createIfMissing)
        {
            EnsureDatabase.For.SqlDatabase(connectionString, log ?? new ConsoleUpgradeLog());
        }

        var upgrader = DeployChanges.To
            .SqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(typeof(DatabaseMigrator).Assembly)
            .WithTransactionPerScript()
            .LogTo(log ?? new ConsoleUpgradeLog())
            .Build();

        return upgrader.PerformUpgrade();
    }
}
