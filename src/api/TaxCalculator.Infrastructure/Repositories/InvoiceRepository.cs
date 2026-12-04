using Dapper;
using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;
using TaxCalculator.Infrastructure.Data;

namespace TaxCalculator.Infrastructure.Repositories;

public sealed class InvoiceRepository(ISqlConnectionFactory connections) : IInvoiceRepository
{
    // ORDER BY cannot be parameterised, so the sort key is looked up here and never taken from the request.
    private static readonly Dictionary<string, string> SortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        [InvoiceSortFields.InvoiceDate] = "i.InvoiceDate",
        [InvoiceSortFields.PaidDate] = "i.PaidDate",
        [InvoiceSortFields.Amount] = "i.Amount",
        [InvoiceSortFields.InvoiceNumber] = "i.InvoiceNumber",
        [InvoiceSortFields.Client] = "c.Name"
    };

    private const string SelectColumns = """
        SELECT i.InvoiceId, i.UserId, i.ClientId, c.Name AS ClientName, i.InvoiceNumber, i.Description,
               i.InvoiceDate, i.DueDate, i.PaidDate, i.Amount, i.VatAmount
        FROM dbo.Invoices i
        LEFT JOIN dbo.Clients c ON c.ClientId = i.ClientId
        """;

    public async Task<PagedResult<Invoice>> QueryAsync(int userId, InvoiceQuery query, CancellationToken ct = default)
    {
        var where = new SqlWhere()
            .Add("i.UserId = @UserId", "UserId", userId)
            .Add("i.DeletedAt IS NULL")
            .AddIf(query.From.HasValue, "i.InvoiceDate >= @From", "From", query.From)
            .AddIf(query.To.HasValue, "i.InvoiceDate <= @To", "To", query.To)
            .AddIf(query.ClientId.HasValue, "i.ClientId = @ClientId", "ClientId", query.ClientId);
        if (query.IsPaid is { } isPaid)
        {
            where.Add(isPaid ? "i.PaidDate IS NOT NULL" : "i.PaidDate IS NULL");
        }

        var orderBy = SortColumns.GetValueOrDefault(query.SortBy, SortColumns[InvoiceSortFields.InvoiceDate]);
        var direction = string.Equals(query.SortDirection, SortDirections.Ascending, StringComparison.OrdinalIgnoreCase) ? "ASC" : "DESC";
        where.Parameters.Add("Skip", (query.Page - 1) * query.PageSize);
        where.Parameters.Add("Take", query.PageSize);

        var sql = $"""
            SELECT COUNT(*) AS TotalCount, COALESCE(SUM(i.Amount), 0) AS TotalAmount
            FROM dbo.Invoices i
            {where};

            {SelectColumns}
            {where}
            ORDER BY {orderBy} {direction}, i.InvoiceId {direction}
            OFFSET @Skip ROWS FETCH NEXT @Take ROWS ONLY;
            """;

        await using var connection = await connections.OpenAsync(ct);
        await using var results = await connection.QueryMultipleAsync(new CommandDefinition(sql, where.Parameters, cancellationToken: ct));
        var totals = await results.ReadSingleAsync<Totals>();
        var rows = await results.ReadAsync<InvoiceRow>();

        return new PagedResult<Invoice>(rows.Select(r => r.ToDomain()).ToList(), query.Page, query.PageSize, totals.TotalCount, totals.TotalAmount);
    }

    public async Task<Invoice?> GetAsync(int userId, int invoiceId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<InvoiceRow>(new CommandDefinition(
            $"{SelectColumns} WHERE i.InvoiceId = @InvoiceId AND i.UserId = @UserId AND i.DeletedAt IS NULL;",
            new { UserId = userId, InvoiceId = invoiceId }, cancellationToken: ct));
        return row?.ToDomain();
    }

    public async Task<bool> NumberExistsAsync(int userId, string invoiceNumber, int? excludeInvoiceId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition("""
            SELECT CAST(CASE WHEN EXISTS (
                SELECT 1 FROM dbo.Invoices
                WHERE UserId = @UserId AND InvoiceNumber = @InvoiceNumber AND DeletedAt IS NULL
                  AND (@ExcludeInvoiceId IS NULL OR InvoiceId <> @ExcludeInvoiceId)
            ) THEN 1 ELSE 0 END AS BIT);
            """,
            new { UserId = userId, InvoiceNumber = invoiceNumber, ExcludeInvoiceId = excludeInvoiceId }, cancellationToken: ct));
    }

    public async Task<int> CreateAsync(int userId, InvoiceRequest request, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition("""
            INSERT dbo.Invoices (UserId, ClientId, InvoiceNumber, Description, InvoiceDate, DueDate, PaidDate, Amount, VatAmount)
            OUTPUT INSERTED.InvoiceId
            VALUES (@UserId, @ClientId, @InvoiceNumber, @Description, @InvoiceDate, @DueDate, @PaidDate, @Amount, @VatAmount);
            """,
            Parameters(userId, request), cancellationToken: ct));
    }

    public async Task<bool> UpdateAsync(int userId, int invoiceId, InvoiceRequest request, CancellationToken ct = default)
    {
        var parameters = Parameters(userId, request);
        parameters.Add("InvoiceId", invoiceId);

        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.Invoices
            SET ClientId = @ClientId, InvoiceNumber = @InvoiceNumber, Description = @Description,
                InvoiceDate = @InvoiceDate, DueDate = @DueDate, PaidDate = @PaidDate,
                Amount = @Amount, VatAmount = @VatAmount, UpdatedAt = SYSUTCDATETIME()
            WHERE InvoiceId = @InvoiceId AND UserId = @UserId AND DeletedAt IS NULL;
            """,
            parameters, cancellationToken: ct)) == 1;
    }

    public async Task<bool> DeleteAsync(int userId, int invoiceId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.Invoices SET DeletedAt = SYSUTCDATETIME()
            WHERE InvoiceId = @InvoiceId AND UserId = @UserId AND DeletedAt IS NULL;
            """,
            new { UserId = userId, InvoiceId = invoiceId }, cancellationToken: ct)) == 1;
    }

    public async Task<decimal> GetPaidTotalAsync(int userId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteScalarAsync<decimal>(new CommandDefinition("""
            SELECT COALESCE(SUM(Amount), 0)
            FROM dbo.Invoices
            WHERE UserId = @UserId AND DeletedAt IS NULL AND PaidDate >= @From AND PaidDate <= @To;
            """,
            new { UserId = userId, From = from, To = to }, cancellationToken: ct));
    }

    private static DynamicParameters Parameters(int userId, InvoiceRequest request)
    {
        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId);
        parameters.Add("ClientId", request.ClientId);
        parameters.Add("InvoiceNumber", request.InvoiceNumber);
        parameters.Add("Description", request.Description);
        parameters.Add("InvoiceDate", request.InvoiceDate);
        parameters.Add("DueDate", request.DueDate);
        parameters.Add("PaidDate", request.PaidDate);
        parameters.Add("Amount", request.Amount);
        parameters.Add("VatAmount", request.VatAmount);
        return parameters;
    }

    private sealed class Totals
    {
        public int TotalCount { get; init; }
        public decimal TotalAmount { get; init; }
    }

    private sealed class InvoiceRow
    {
        public int InvoiceId { get; init; }
        public int UserId { get; init; }
        public int? ClientId { get; init; }
        public string? ClientName { get; init; }
        public string InvoiceNumber { get; init; } = "";
        public string? Description { get; init; }
        public DateOnly InvoiceDate { get; init; }
        public DateOnly? DueDate { get; init; }
        public DateOnly? PaidDate { get; init; }
        public decimal Amount { get; init; }
        public decimal VatAmount { get; init; }

        public Invoice ToDomain() => new(InvoiceId, UserId, ClientId, ClientName, InvoiceNumber, Description,
            InvoiceDate, DueDate, PaidDate, Amount, VatAmount);
    }
}
