using Dapper;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;
using TaxCalculator.Infrastructure.Data;

namespace TaxCalculator.Infrastructure.Repositories;

public sealed class RefreshTokenRepository(ISqlConnectionFactory connections) : IRefreshTokenRepository
{
    public async Task CreateAsync(int userId, byte[] tokenHash, DateTime expiresAt, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(
            "INSERT dbo.RefreshTokens (UserId, TokenHash, ExpiresAt) VALUES (@UserId, @TokenHash, @ExpiresAt);",
            new { UserId = userId, TokenHash = tokenHash, ExpiresAt = expiresAt }, cancellationToken: ct));
    }

    public async Task<RefreshToken?> GetByHashAsync(byte[] tokenHash, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<TokenRow>(new CommandDefinition(
            "SELECT RefreshTokenId, UserId, ExpiresAt, RevokedAt FROM dbo.RefreshTokens WHERE TokenHash = @TokenHash;",
            new { TokenHash = tokenHash }, cancellationToken: ct));

        return row is null
            ? null
            : new RefreshToken(row.RefreshTokenId, row.UserId,
                DateTime.SpecifyKind(row.ExpiresAt, DateTimeKind.Utc),
                row.RevokedAt is { } revoked ? DateTime.SpecifyKind(revoked, DateTimeKind.Utc) : null);
    }

    public async Task RevokeAsync(int refreshTokenId, DateTime revokedAt, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE dbo.RefreshTokens SET RevokedAt = @RevokedAt WHERE RefreshTokenId = @RefreshTokenId AND RevokedAt IS NULL;",
            new { RefreshTokenId = refreshTokenId, RevokedAt = revokedAt }, cancellationToken: ct));
    }

    public async Task RevokeAllForUserAsync(int userId, DateTime revokedAt, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE dbo.RefreshTokens SET RevokedAt = @RevokedAt WHERE UserId = @UserId AND RevokedAt IS NULL;",
            new { UserId = userId, RevokedAt = revokedAt }, cancellationToken: ct));
    }

    private sealed class TokenRow
    {
        public int RefreshTokenId { get; init; }
        public int UserId { get; init; }
        public DateTime ExpiresAt { get; init; }
        public DateTime? RevokedAt { get; init; }
    }
}
