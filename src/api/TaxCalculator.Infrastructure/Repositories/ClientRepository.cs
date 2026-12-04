using Dapper;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;
using TaxCalculator.Infrastructure.Data;

namespace TaxCalculator.Infrastructure.Repositories;

public sealed class ClientRepository(ISqlConnectionFactory connections) : IClientRepository
{
    private const string SelectClient = """
        SELECT ClientId, UserId, Name, Email
        FROM dbo.Clients
        WHERE UserId = @UserId AND DeletedAt IS NULL
        """;

    public async Task<IReadOnlyList<Client>> ListAsync(int userId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        var rows = await connection.QueryAsync<ClientRow>(new CommandDefinition(
            $"{SelectClient} ORDER BY Name;", new { UserId = userId }, cancellationToken: ct));
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task<Client?> GetAsync(int userId, int clientId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<ClientRow>(new CommandDefinition(
            $"{SelectClient} AND ClientId = @ClientId;", new { UserId = userId, ClientId = clientId }, cancellationToken: ct));
        return row?.ToDomain();
    }

    public async Task<bool> NameExistsAsync(int userId, string name, int? excludeClientId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition("""
            SELECT CAST(CASE WHEN EXISTS (
                SELECT 1 FROM dbo.Clients
                WHERE UserId = @UserId AND Name = @Name AND DeletedAt IS NULL
                  AND (@ExcludeClientId IS NULL OR ClientId <> @ExcludeClientId)
            ) THEN 1 ELSE 0 END AS BIT);
            """,
            new { UserId = userId, Name = name, ExcludeClientId = excludeClientId }, cancellationToken: ct));
    }

    public async Task<int> CreateAsync(int userId, ClientRequest request, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition("""
            INSERT dbo.Clients (UserId, Name, Email)
            OUTPUT INSERTED.ClientId
            VALUES (@UserId, @Name, @Email);
            """,
            new { UserId = userId, request.Name, request.Email }, cancellationToken: ct));
    }

    public async Task<bool> UpdateAsync(int userId, int clientId, ClientRequest request, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.Clients
            SET Name = @Name, Email = @Email, UpdatedAt = SYSUTCDATETIME()
            WHERE ClientId = @ClientId AND UserId = @UserId AND DeletedAt IS NULL;
            """,
            new { UserId = userId, ClientId = clientId, request.Name, request.Email }, cancellationToken: ct)) == 1;
    }

    public async Task<bool> DeleteAsync(int userId, int clientId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.Clients SET DeletedAt = SYSUTCDATETIME()
            WHERE ClientId = @ClientId AND UserId = @UserId AND DeletedAt IS NULL;
            """,
            new { UserId = userId, ClientId = clientId }, cancellationToken: ct)) == 1;
    }

    private sealed class ClientRow
    {
        public int ClientId { get; init; }
        public int UserId { get; init; }
        public string Name { get; init; } = "";
        public string? Email { get; init; }

        public Client ToDomain() => new(ClientId, UserId, Name, Email);
    }
}
