using Dapper;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;
using TaxCalculator.Infrastructure.Data;

namespace TaxCalculator.Infrastructure.Repositories;

public sealed class PensionContributionRepository(ISqlConnectionFactory connections) : IPensionContributionRepository
{
    private const string SelectColumns = """
        SELECT PensionContributionId, UserId, TaxYearId, ProviderName, NetAmountPaid
        FROM dbo.PensionContributions
        """;

    public async Task<IReadOnlyList<PensionContribution>> ListAsync(int userId, short taxYearId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        var rows = await connection.QueryAsync<PensionRow>(new CommandDefinition(
            $"{SelectColumns} WHERE UserId = @UserId AND TaxYearId = @TaxYearId AND DeletedAt IS NULL ORDER BY PensionContributionId;",
            new { UserId = userId, TaxYearId = taxYearId }, cancellationToken: ct));
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task<PensionContribution?> GetAsync(int userId, int pensionContributionId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<PensionRow>(new CommandDefinition(
            $"{SelectColumns} WHERE PensionContributionId = @PensionContributionId AND UserId = @UserId AND DeletedAt IS NULL;",
            new { UserId = userId, PensionContributionId = pensionContributionId }, cancellationToken: ct));
        return row?.ToDomain();
    }

    public async Task<int> CreateAsync(int userId, PensionContributionRequest request, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition("""
            INSERT dbo.PensionContributions (UserId, TaxYearId, ProviderName, NetAmountPaid)
            OUTPUT INSERTED.PensionContributionId
            VALUES (@UserId, @TaxYearId, @ProviderName, @NetAmountPaid);
            """,
            new { UserId = userId, request.TaxYearId, request.ProviderName, request.NetAmountPaid }, cancellationToken: ct));
    }

    public async Task<bool> UpdateAsync(int userId, int pensionContributionId, PensionContributionRequest request, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.PensionContributions
            SET TaxYearId = @TaxYearId, ProviderName = @ProviderName, NetAmountPaid = @NetAmountPaid, UpdatedAt = SYSUTCDATETIME()
            WHERE PensionContributionId = @PensionContributionId AND UserId = @UserId AND DeletedAt IS NULL;
            """,
            new { UserId = userId, PensionContributionId = pensionContributionId, request.TaxYearId, request.ProviderName, request.NetAmountPaid },
            cancellationToken: ct)) == 1;
    }

    public async Task<bool> DeleteAsync(int userId, int pensionContributionId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.PensionContributions SET DeletedAt = SYSUTCDATETIME()
            WHERE PensionContributionId = @PensionContributionId AND UserId = @UserId AND DeletedAt IS NULL;
            """,
            new { UserId = userId, PensionContributionId = pensionContributionId }, cancellationToken: ct)) == 1;
    }

    private sealed class PensionRow
    {
        public int PensionContributionId { get; init; }
        public int UserId { get; init; }
        public short TaxYearId { get; init; }
        public string? ProviderName { get; init; }
        public decimal NetAmountPaid { get; init; }

        public PensionContribution ToDomain() => new(PensionContributionId, UserId, TaxYearId, ProviderName, NetAmountPaid);
    }
}
