using Dapper;
using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;
using TaxCalculator.Infrastructure.Data;

namespace TaxCalculator.Infrastructure.Repositories;

public sealed class ExpenseRepository(ISqlConnectionFactory connections) : IExpenseRepository
{
    private static readonly Dictionary<string, string> SortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        [ExpenseSortFields.ExpenseDate] = "e.ExpenseDate",
        [ExpenseSortFields.Amount] = "e.Amount",
        [ExpenseSortFields.Category] = "ec.Name",
        [ExpenseSortFields.Supplier] = "e.Supplier"
    };

    private const string SelectColumns = """
        SELECT e.ExpenseId, e.UserId, e.ExpenseCategoryId, ec.Name AS CategoryName, ec.IsAllowable,
               e.ExpenseDate, e.Supplier, e.Description, e.Amount, e.BusinessUsePercent, e.AllowableAmount
        FROM dbo.Expenses e
        JOIN dbo.ExpenseCategories ec ON ec.ExpenseCategoryId = e.ExpenseCategoryId
        """;

    public async Task<PagedResult<Expense>> QueryAsync(int userId, ExpenseQuery query, CancellationToken ct = default)
    {
        var where = new SqlWhere()
            .Add("e.UserId = @UserId", "UserId", userId)
            .Add("e.DeletedAt IS NULL")
            .AddIf(query.From.HasValue, "e.ExpenseDate >= @From", "From", query.From)
            .AddIf(query.To.HasValue, "e.ExpenseDate <= @To", "To", query.To)
            .AddIf(query.CategoryId.HasValue, "e.ExpenseCategoryId = @CategoryId", "CategoryId", query.CategoryId);

        var orderBy = SortColumns.GetValueOrDefault(query.SortBy, SortColumns[ExpenseSortFields.ExpenseDate]);
        var direction = string.Equals(query.SortDirection, SortDirections.Ascending, StringComparison.OrdinalIgnoreCase) ? "ASC" : "DESC";
        where.Parameters.Add("Skip", (query.Page - 1) * query.PageSize);
        where.Parameters.Add("Take", query.PageSize);

        var sql = $"""
            SELECT COUNT(*) AS TotalCount, COALESCE(SUM(e.Amount), 0) AS TotalAmount
            FROM dbo.Expenses e
            {where};

            {SelectColumns}
            {where}
            ORDER BY {orderBy} {direction}, e.ExpenseId {direction}
            OFFSET @Skip ROWS FETCH NEXT @Take ROWS ONLY;
            """;

        await using var connection = await connections.OpenAsync(ct);
        await using var results = await connection.QueryMultipleAsync(new CommandDefinition(sql, where.Parameters, cancellationToken: ct));
        var totals = await results.ReadSingleAsync<Totals>();
        var rows = await results.ReadAsync<ExpenseRow>();

        return new PagedResult<Expense>(rows.Select(r => r.ToDomain()).ToList(), query.Page, query.PageSize, totals.TotalCount, totals.TotalAmount);
    }

    public async Task<Expense?> GetAsync(int userId, int expenseId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<ExpenseRow>(new CommandDefinition(
            $"{SelectColumns} WHERE e.ExpenseId = @ExpenseId AND e.UserId = @UserId AND e.DeletedAt IS NULL;",
            new { UserId = userId, ExpenseId = expenseId }, cancellationToken: ct));
        return row?.ToDomain();
    }

    public async Task<int> CreateAsync(int userId, ExpenseRequest request, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition("""
            INSERT dbo.Expenses (UserId, ExpenseCategoryId, ExpenseDate, Supplier, Description, Amount, BusinessUsePercent)
            OUTPUT INSERTED.ExpenseId
            VALUES (@UserId, @ExpenseCategoryId, @ExpenseDate, @Supplier, @Description, @Amount, @BusinessUsePercent);
            """,
            Parameters(userId, request), cancellationToken: ct));
    }

    public async Task<bool> UpdateAsync(int userId, int expenseId, ExpenseRequest request, CancellationToken ct = default)
    {
        var parameters = Parameters(userId, request);
        parameters.Add("ExpenseId", expenseId);

        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.Expenses
            SET ExpenseCategoryId = @ExpenseCategoryId, ExpenseDate = @ExpenseDate, Supplier = @Supplier,
                Description = @Description, Amount = @Amount, BusinessUsePercent = @BusinessUsePercent,
                UpdatedAt = SYSUTCDATETIME()
            WHERE ExpenseId = @ExpenseId AND UserId = @UserId AND DeletedAt IS NULL;
            """,
            parameters, cancellationToken: ct)) == 1;
    }

    public async Task<bool> DeleteAsync(int userId, int expenseId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.Expenses SET DeletedAt = SYSUTCDATETIME()
            WHERE ExpenseId = @ExpenseId AND UserId = @UserId AND DeletedAt IS NULL;
            """,
            new { UserId = userId, ExpenseId = expenseId }, cancellationToken: ct)) == 1;
    }

    public async Task<decimal> GetAllowableTotalAsync(int userId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteScalarAsync<decimal>(new CommandDefinition("""
            SELECT COALESCE(SUM(e.AllowableAmount), 0)
            FROM dbo.Expenses e
            JOIN dbo.ExpenseCategories ec ON ec.ExpenseCategoryId = e.ExpenseCategoryId
            WHERE e.UserId = @UserId AND e.DeletedAt IS NULL AND ec.IsAllowable = 1
              AND e.ExpenseDate >= @From AND e.ExpenseDate <= @To;
            """,
            new { UserId = userId, From = from, To = to }, cancellationToken: ct));
    }

    private static DynamicParameters Parameters(int userId, ExpenseRequest request)
    {
        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId);
        parameters.Add("ExpenseCategoryId", request.ExpenseCategoryId);
        parameters.Add("ExpenseDate", request.ExpenseDate);
        parameters.Add("Supplier", request.Supplier);
        parameters.Add("Description", request.Description);
        parameters.Add("Amount", request.Amount);
        parameters.Add("BusinessUsePercent", request.BusinessUsePercent);
        return parameters;
    }

    private sealed class Totals
    {
        public int TotalCount { get; init; }
        public decimal TotalAmount { get; init; }
    }

    private sealed class ExpenseRow
    {
        public int ExpenseId { get; init; }
        public int UserId { get; init; }
        public int ExpenseCategoryId { get; init; }
        public string CategoryName { get; init; } = "";
        public bool IsAllowable { get; init; }
        public DateOnly ExpenseDate { get; init; }
        public string? Supplier { get; init; }
        public string? Description { get; init; }
        public decimal Amount { get; init; }
        public decimal BusinessUsePercent { get; init; }
        public decimal AllowableAmount { get; init; }

        public Expense ToDomain() => new(ExpenseId, UserId, ExpenseCategoryId, CategoryName, IsAllowable, ExpenseDate,
            Supplier, Description, Amount, BusinessUsePercent, AllowableAmount);
    }
}
