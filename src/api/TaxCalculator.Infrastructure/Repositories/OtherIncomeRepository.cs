using Dapper;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;
using TaxCalculator.Infrastructure.Data;

namespace TaxCalculator.Infrastructure.Repositories;

public sealed class OtherIncomeRepository(ISqlConnectionFactory connections) : IOtherIncomeRepository
{
    private const string SelectColumns = """
        SELECT OtherIncomeId, UserId, TaxYearId, OtherIncomeTypeId, Description, GrossAmount, TaxDeducted, StudentLoanDeducted
        FROM dbo.OtherIncome
        """;

    public async Task<IReadOnlyList<OtherIncome>> ListAsync(int userId, short taxYearId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        var rows = await connection.QueryAsync<OtherIncomeRow>(new CommandDefinition(
            $"{SelectColumns} WHERE UserId = @UserId AND TaxYearId = @TaxYearId AND DeletedAt IS NULL ORDER BY OtherIncomeTypeId, OtherIncomeId;",
            new { UserId = userId, TaxYearId = taxYearId }, cancellationToken: ct));
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task<OtherIncome?> GetAsync(int userId, int otherIncomeId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<OtherIncomeRow>(new CommandDefinition(
            $"{SelectColumns} WHERE OtherIncomeId = @OtherIncomeId AND UserId = @UserId AND DeletedAt IS NULL;",
            new { UserId = userId, OtherIncomeId = otherIncomeId }, cancellationToken: ct));
        return row?.ToDomain();
    }

    public async Task<int> CreateAsync(int userId, OtherIncomeRequest request, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition("""
            INSERT dbo.OtherIncome (UserId, TaxYearId, OtherIncomeTypeId, Description, GrossAmount, TaxDeducted, StudentLoanDeducted)
            OUTPUT INSERTED.OtherIncomeId
            VALUES (@UserId, @TaxYearId, @OtherIncomeTypeId, @Description, @GrossAmount, @TaxDeducted, @StudentLoanDeducted);
            """,
            Parameters(userId, request), cancellationToken: ct));
    }

    public async Task<bool> UpdateAsync(int userId, int otherIncomeId, OtherIncomeRequest request, CancellationToken ct = default)
    {
        var parameters = Parameters(userId, request);
        parameters.Add("OtherIncomeId", otherIncomeId);

        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.OtherIncome
            SET TaxYearId = @TaxYearId, OtherIncomeTypeId = @OtherIncomeTypeId, Description = @Description,
                GrossAmount = @GrossAmount, TaxDeducted = @TaxDeducted, StudentLoanDeducted = @StudentLoanDeducted,
                UpdatedAt = SYSUTCDATETIME()
            WHERE OtherIncomeId = @OtherIncomeId AND UserId = @UserId AND DeletedAt IS NULL;
            """,
            parameters, cancellationToken: ct)) == 1;
    }

    public async Task<bool> DeleteAsync(int userId, int otherIncomeId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.OtherIncome SET DeletedAt = SYSUTCDATETIME()
            WHERE OtherIncomeId = @OtherIncomeId AND UserId = @UserId AND DeletedAt IS NULL;
            """,
            new { UserId = userId, OtherIncomeId = otherIncomeId }, cancellationToken: ct)) == 1;
    }

    private static DynamicParameters Parameters(int userId, OtherIncomeRequest request)
    {
        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId);
        parameters.Add("TaxYearId", request.TaxYearId);
        parameters.Add("OtherIncomeTypeId", (byte)request.Type);
        parameters.Add("Description", request.Description);
        parameters.Add("GrossAmount", request.GrossAmount);
        parameters.Add("TaxDeducted", request.TaxDeducted);
        parameters.Add("StudentLoanDeducted", request.StudentLoanDeducted);
        return parameters;
    }

    private sealed class OtherIncomeRow
    {
        public int OtherIncomeId { get; init; }
        public int UserId { get; init; }
        public short TaxYearId { get; init; }
        public byte OtherIncomeTypeId { get; init; }
        public string? Description { get; init; }
        public decimal GrossAmount { get; init; }
        public decimal TaxDeducted { get; init; }
        public decimal StudentLoanDeducted { get; init; }

        public OtherIncome ToDomain() => new(OtherIncomeId, UserId, TaxYearId, (OtherIncomeType)OtherIncomeTypeId,
            Description, GrossAmount, TaxDeducted, StudentLoanDeducted);
    }
}
