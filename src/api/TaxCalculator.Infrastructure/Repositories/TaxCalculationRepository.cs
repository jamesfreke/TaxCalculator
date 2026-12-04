using System.Text.Json;
using Dapper;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Repositories;
using TaxCalculator.Core.Tax;
using TaxCalculator.Infrastructure.Data;

namespace TaxCalculator.Infrastructure.Repositories;

public sealed class TaxCalculationRepository(ISqlConnectionFactory connections) : ITaxCalculationRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<int> SaveAsync(int userId, TaxCalculationResponse calculation, DateTime calculatedAt, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);

        var id = await connection.ExecuteScalarAsync<int>(new CommandDefinition("""
            INSERT dbo.TaxCalculations (
                UserId, TaxYearId, TaxRegion, UsedTradingAllowance, TradingIncome, AllowableExpenses, TradingProfit,
                OtherNonSavingsIncome, PropertyIncome, SavingsIncome, DividendIncome, TotalIncome,
                PensionContributionsGross, PersonalAllowance, TaxableIncome, IncomeTax, Class4NI, Class2NIVoluntary,
                StudentLoanRepayment, TotalLiability, TaxDeductedAtSource, StudentLoanDeductedAtSource,
                AmountDue, PaymentOnAccount, Warnings, CalculatedAt)
            OUTPUT INSERTED.TaxCalculationId
            VALUES (
                @UserId, @TaxYearId, @TaxRegion, @UsedTradingAllowance, @TradingIncome, @AllowableExpenses, @TradingProfit,
                @OtherNonSavingsIncome, @PropertyIncome, @SavingsIncome, @DividendIncome, @TotalIncome,
                @PensionContributionsGross, @PersonalAllowance, @TaxableIncome, @IncomeTax, @Class4NI, @Class2NIVoluntary,
                @StudentLoanRepayment, @TotalLiability, @TaxDeductedAtSource, @StudentLoanDeductedAtSource,
                @AmountDue, @PaymentOnAccount, @Warnings, @CalculatedAt);
            """,
            new
            {
                UserId = userId,
                calculation.TaxYearId,
                TaxRegion = DbCodes.From(calculation.Region),
                calculation.UsedTradingAllowance,
                calculation.TradingIncome,
                calculation.AllowableExpenses,
                calculation.TradingProfit,
                calculation.OtherNonSavingsIncome,
                calculation.PropertyIncome,
                calculation.SavingsIncome,
                calculation.DividendIncome,
                calculation.TotalIncome,
                calculation.PensionContributionsGross,
                calculation.PersonalAllowance,
                calculation.TaxableIncome,
                calculation.IncomeTax,
                calculation.Class4NI,
                calculation.Class2NIVoluntary,
                calculation.StudentLoanRepayment,
                calculation.TotalLiability,
                calculation.TaxDeductedAtSource,
                calculation.StudentLoanDeductedAtSource,
                calculation.AmountDue,
                calculation.PaymentOnAccount,
                Warnings = JsonSerializer.Serialize(calculation.Warnings, JsonOptions),
                CalculatedAt = calculatedAt
            },
            transaction, cancellationToken: ct));

        await connection.ExecuteAsync(new CommandDefinition("""
            INSERT dbo.TaxCalculationLines (TaxCalculationId, LineType, BandName, AmountInBand, Rate, Tax, SortOrder)
            VALUES (@TaxCalculationId, @LineType, @BandName, @AmountInBand, @Rate, @Tax, @SortOrder);
            """,
            calculation.Lines.Select((line, index) => new
            {
                TaxCalculationId = id,
                LineType = line.Type.ToString(),
                line.BandName,
                AmountInBand = line.Amount,
                line.Rate,
                line.Tax,
                SortOrder = (short)index
            }).ToList(),
            transaction, cancellationToken: ct));

        await transaction.CommitAsync(ct);
        return id;
    }

    public async Task<TaxCalculationResponse?> GetAsync(int userId, int taxCalculationId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT tc.*, ty.Label AS TaxYearLabel
            FROM dbo.TaxCalculations tc
            JOIN dbo.TaxYears ty ON ty.TaxYearId = tc.TaxYearId
            WHERE tc.TaxCalculationId = @TaxCalculationId AND tc.UserId = @UserId;

            SELECT l.LineType, l.BandName, l.AmountInBand, l.Rate, l.Tax
            FROM dbo.TaxCalculationLines l
            JOIN dbo.TaxCalculations tc ON tc.TaxCalculationId = l.TaxCalculationId
            WHERE l.TaxCalculationId = @TaxCalculationId AND tc.UserId = @UserId
            ORDER BY l.SortOrder;
            """;

        await using var connection = await connections.OpenAsync(ct);
        await using var results = await connection.QueryMultipleAsync(new CommandDefinition(sql,
            new { UserId = userId, TaxCalculationId = taxCalculationId }, cancellationToken: ct));

        var row = await results.ReadSingleOrDefaultAsync<CalculationRow>();
        if (row is null)
        {
            return null;
        }

        var lines = await results.ReadAsync<LineRow>();

        return new TaxCalculationResponse
        {
            TaxCalculationId = row.TaxCalculationId,
            TaxYearId = row.TaxYearId,
            TaxYearLabel = row.TaxYearLabel,
            Region = DbCodes.ToTaxRegion(row.TaxRegion),
            CalculatedAt = DateTime.SpecifyKind(row.CalculatedAt, DateTimeKind.Utc),
            UsedTradingAllowance = row.UsedTradingAllowance,
            TradingIncome = row.TradingIncome,
            AllowableExpenses = row.AllowableExpenses,
            TradingProfit = row.TradingProfit,
            OtherNonSavingsIncome = row.OtherNonSavingsIncome,
            PropertyIncome = row.PropertyIncome,
            SavingsIncome = row.SavingsIncome,
            DividendIncome = row.DividendIncome,
            TotalIncome = row.TotalIncome,
            PensionContributionsGross = row.PensionContributionsGross,
            PersonalAllowance = row.PersonalAllowance,
            TaxableIncome = row.TaxableIncome,
            IncomeTax = row.IncomeTax,
            Class4NI = row.Class4NI,
            Class2NIVoluntary = row.Class2NIVoluntary,
            StudentLoanRepayment = row.StudentLoanRepayment,
            TotalLiability = row.TotalLiability,
            TaxDeductedAtSource = row.TaxDeductedAtSource,
            StudentLoanDeductedAtSource = row.StudentLoanDeductedAtSource,
            AmountDue = row.AmountDue,
            PaymentOnAccount = row.PaymentOnAccount,
            Lines = lines.Select(l => new TaxLineResponse(Enum.Parse<TaxLineType>(l.LineType), l.BandName, l.AmountInBand, l.Rate, l.Tax)).ToList(),
            Warnings = JsonSerializer.Deserialize<List<TaxWarning>>(row.Warnings, JsonOptions) ?? []
        };
    }

    public async Task<IReadOnlyList<TaxCalculationSummary>> ListAsync(int userId, short? taxYearId, CancellationToken ct = default)
    {
        var where = new SqlWhere()
            .Add("tc.UserId = @UserId", "UserId", userId)
            .AddIf(taxYearId.HasValue, "tc.TaxYearId = @TaxYearId", "TaxYearId", taxYearId);

        await using var connection = await connections.OpenAsync(ct);
        var rows = await connection.QueryAsync<SummaryRow>(new CommandDefinition($"""
            SELECT tc.TaxCalculationId, tc.TaxYearId, ty.Label AS TaxYearLabel, tc.TaxRegion, tc.CalculatedAt,
                   tc.TotalIncome, tc.TotalLiability, tc.AmountDue
            FROM dbo.TaxCalculations tc
            JOIN dbo.TaxYears ty ON ty.TaxYearId = tc.TaxYearId
            {where}
            ORDER BY tc.CalculatedAt DESC, tc.TaxCalculationId DESC;
            """, where.Parameters, cancellationToken: ct));

        return rows.Select(r => new TaxCalculationSummary(
            r.TaxCalculationId, r.TaxYearId, r.TaxYearLabel, DbCodes.ToTaxRegion(r.TaxRegion),
            DateTime.SpecifyKind(r.CalculatedAt, DateTimeKind.Utc), r.TotalIncome, r.TotalLiability, r.AmountDue)).ToList();
    }

    private sealed class CalculationRow
    {
        public int TaxCalculationId { get; init; }
        public short TaxYearId { get; init; }
        public string TaxYearLabel { get; init; } = "";
        public string TaxRegion { get; init; } = "";
        public DateTime CalculatedAt { get; init; }
        public bool UsedTradingAllowance { get; init; }
        public decimal TradingIncome { get; init; }
        public decimal AllowableExpenses { get; init; }
        public decimal TradingProfit { get; init; }
        public decimal OtherNonSavingsIncome { get; init; }
        public decimal PropertyIncome { get; init; }
        public decimal SavingsIncome { get; init; }
        public decimal DividendIncome { get; init; }
        public decimal TotalIncome { get; init; }
        public decimal PensionContributionsGross { get; init; }
        public decimal PersonalAllowance { get; init; }
        public decimal TaxableIncome { get; init; }
        public decimal IncomeTax { get; init; }
        public decimal Class4NI { get; init; }
        public decimal Class2NIVoluntary { get; init; }
        public decimal StudentLoanRepayment { get; init; }
        public decimal TotalLiability { get; init; }
        public decimal TaxDeductedAtSource { get; init; }
        public decimal StudentLoanDeductedAtSource { get; init; }
        public decimal AmountDue { get; init; }
        public decimal PaymentOnAccount { get; init; }
        public string Warnings { get; init; } = "[]";
    }

    private sealed class LineRow
    {
        public string LineType { get; init; } = "";
        public string BandName { get; init; } = "";
        public decimal AmountInBand { get; init; }
        public decimal Rate { get; init; }
        public decimal Tax { get; init; }
    }

    private sealed class SummaryRow
    {
        public int TaxCalculationId { get; init; }
        public short TaxYearId { get; init; }
        public string TaxYearLabel { get; init; } = "";
        public string TaxRegion { get; init; } = "";
        public DateTime CalculatedAt { get; init; }
        public decimal TotalIncome { get; init; }
        public decimal TotalLiability { get; init; }
        public decimal AmountDue { get; init; }
    }
}
