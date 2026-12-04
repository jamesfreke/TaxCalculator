using Dapper;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;
using TaxCalculator.Infrastructure.Data;

namespace TaxCalculator.Infrastructure.Repositories;

public sealed class ReferenceDataRepository(ISqlConnectionFactory connections) : IReferenceDataRepository
{
    private const string SelectTaxYear = "SELECT TaxYearId, Label, StartDate, EndDate FROM dbo.TaxYears";

    public async Task<IReadOnlyList<TaxYear>> GetTaxYearsAsync(CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        var rows = await connection.QueryAsync<TaxYearRow>(new CommandDefinition(
            $"{SelectTaxYear} ORDER BY StartDate DESC;", cancellationToken: ct));
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task<TaxYear?> GetTaxYearAsync(short taxYearId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<TaxYearRow>(new CommandDefinition(
            $"{SelectTaxYear} WHERE TaxYearId = @TaxYearId;", new { TaxYearId = taxYearId }, cancellationToken: ct));
        return row?.ToDomain();
    }

    public async Task<IReadOnlyList<ExpenseCategory>> GetExpenseCategoriesAsync(CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        var rows = await connection.QueryAsync<CategoryRow>(new CommandDefinition(
            "SELECT ExpenseCategoryId, Code, Name, Description, IsAllowable FROM dbo.ExpenseCategories ORDER BY SortOrder;",
            cancellationToken: ct));
        return rows.Select(r => new ExpenseCategory(r.ExpenseCategoryId, r.Code, r.Name, r.Description, r.IsAllowable)).ToList();
    }

    public async Task<bool> ExpenseCategoryExistsAsync(int expenseCategoryId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.ExpenseCategories WHERE ExpenseCategoryId = @Id) THEN 1 ELSE 0 END AS BIT);",
            new { Id = expenseCategoryId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<OtherIncomeTypeInfo>> GetOtherIncomeTypesAsync(CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        var rows = await connection.QueryAsync<IncomeTypeRow>(new CommandDefinition(
            "SELECT OtherIncomeTypeId, Name, AllowsTaxDeducted, AllowsStudentLoanDeducted FROM dbo.OtherIncomeTypes ORDER BY OtherIncomeTypeId;",
            cancellationToken: ct));
        return rows.Select(r => new OtherIncomeTypeInfo((OtherIncomeType)r.OtherIncomeTypeId, r.Name, r.AllowsTaxDeducted, r.AllowsStudentLoanDeducted)).ToList();
    }

    public async Task<IReadOnlyList<StudentLoanPlanInfo>> GetStudentLoanPlansAsync(CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        var rows = await connection.QueryAsync<PlanRow>(new CommandDefinition(
            "SELECT StudentLoanPlanId, Name, IsPostgraduate FROM dbo.StudentLoanPlans ORDER BY StudentLoanPlanId;",
            cancellationToken: ct));
        return rows.Select(r => new StudentLoanPlanInfo((StudentLoanPlan)r.StudentLoanPlanId, r.Name, r.IsPostgraduate)).ToList();
    }

    private sealed class TaxYearRow
    {
        public short TaxYearId { get; init; }
        public string Label { get; init; } = "";
        public DateOnly StartDate { get; init; }
        public DateOnly EndDate { get; init; }

        public TaxYear ToDomain() => new(TaxYearId, Label, StartDate, EndDate);
    }

    private sealed class CategoryRow
    {
        public int ExpenseCategoryId { get; init; }
        public string Code { get; init; } = "";
        public string Name { get; init; } = "";
        public string? Description { get; init; }
        public bool IsAllowable { get; init; }
    }

    private sealed class IncomeTypeRow
    {
        public byte OtherIncomeTypeId { get; init; }
        public string Name { get; init; } = "";
        public bool AllowsTaxDeducted { get; init; }
        public bool AllowsStudentLoanDeducted { get; init; }
    }

    private sealed class PlanRow
    {
        public byte StudentLoanPlanId { get; init; }
        public string Name { get; init; } = "";
        public bool IsPostgraduate { get; init; }
    }
}
