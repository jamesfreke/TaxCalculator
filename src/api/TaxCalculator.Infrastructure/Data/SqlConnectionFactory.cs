using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace TaxCalculator.Infrastructure.Data;

public sealed class DatabaseOptions
{
    public const string ConnectionStringName = "TaxCalculator";

    public required string ConnectionString { get; set; }
}

public interface ISqlConnectionFactory
{
    Task<SqlConnection> OpenAsync(CancellationToken ct = default);
}

public sealed class SqlConnectionFactory(IOptions<DatabaseOptions> options) : ISqlConnectionFactory
{
    public async Task<SqlConnection> OpenAsync(CancellationToken ct = default)
    {
        var connection = new SqlConnection(options.Value.ConnectionString);
        await connection.OpenAsync(ct);
        return connection;
    }
}
