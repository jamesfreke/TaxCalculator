using Dapper;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;
using TaxCalculator.Core.Tax.Rules;
using TaxCalculator.Infrastructure.Data;

namespace TaxCalculator.Infrastructure.Repositories;

public sealed class TaxRulesRepository(ISqlConnectionFactory connections) : ITaxRulesRepository
{
    public async Task<TaxYearRules?> GetAsync(short taxYearId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT * FROM dbo.TaxYears WHERE TaxYearId = @TaxYearId;

            SELECT TaxRegime, IncomeClass, BandName, LowerLimit, UpperLimit, Rate, IsBasicRateBand
            FROM dbo.IncomeTaxBands WHERE TaxYearId = @TaxYearId
            ORDER BY TaxRegime, IncomeClass, SortOrder;

            SELECT StudentLoanPlanId, AnnualThreshold, Rate
            FROM dbo.StudentLoanThresholds WHERE TaxYearId = @TaxYearId;
            """;

        await using var connection = await connections.OpenAsync(ct);
        await using var results = await connection.QueryMultipleAsync(new CommandDefinition(sql, new { TaxYearId = taxYearId }, cancellationToken: ct));

        var year = await results.ReadSingleOrDefaultAsync<TaxYearRow>();
        if (year is null)
        {
            return null;
        }

        var bands = await results.ReadAsync<BandRow>();
        var thresholds = await results.ReadAsync<ThresholdRow>();

        return new TaxYearRules
        {
            TaxYearId = year.TaxYearId,
            Label = year.Label,
            StartDate = year.StartDate,
            EndDate = year.EndDate,
            PersonalAllowance = year.PersonalAllowance,
            PersonalAllowanceTaperThreshold = year.PersonalAllowanceTaperThreshold,
            TradingAllowance = year.TradingAllowance,
            Class4LowerProfitsLimit = year.Class4LowerProfitsLimit,
            Class4UpperProfitsLimit = year.Class4UpperProfitsLimit,
            Class4MainRate = year.Class4MainRate,
            Class4AdditionalRate = year.Class4AdditionalRate,
            Class2SmallProfitsThreshold = year.Class2SmallProfitsThreshold,
            Class2WeeklyRate = year.Class2WeeklyRate,
            StartingRateForSavingsLimit = year.StartingRateForSavingsLimit,
            PersonalSavingsAllowanceBasic = year.PersonalSavingsAllowanceBasic,
            PersonalSavingsAllowanceHigher = year.PersonalSavingsAllowanceHigher,
            DividendAllowance = year.DividendAllowance,
            PensionReliefAtSourceRate = year.PensionReliefAtSourceRate,
            PensionAnnualAllowance = year.PensionAnnualAllowance,
            PensionMinimumReliefAmount = year.PensionMinimumReliefAmount,
            StudentLoanUnearnedIncomeLimit = year.StudentLoanUnearnedIncomeLimit,
            PaymentOnAccountThreshold = year.PaymentOnAccountThreshold,
            PaymentOnAccountAtSourcePercent = year.PaymentOnAccountAtSourcePercent,
            BandSets = bands
                .GroupBy(b => (b.TaxRegime, b.IncomeClass))
                .Select(g => new TaxBandSet(
                    DbCodes.ToTaxRegion(g.Key.TaxRegime),
                    DbCodes.ToIncomeClass(g.Key.IncomeClass),
                    g.Select(b => new TaxBand(b.BandName, b.LowerLimit, b.UpperLimit, b.Rate, b.IsBasicRateBand)).ToList()))
                .ToList(),
            StudentLoanThresholds = thresholds
                .Select(t => new StudentLoanThreshold((StudentLoanPlan)t.StudentLoanPlanId, t.AnnualThreshold, t.Rate))
                .ToList()
        };
    }

    private sealed class TaxYearRow
    {
        public short TaxYearId { get; init; }
        public string Label { get; init; } = "";
        public DateOnly StartDate { get; init; }
        public DateOnly EndDate { get; init; }
        public decimal PersonalAllowance { get; init; }
        public decimal PersonalAllowanceTaperThreshold { get; init; }
        public decimal TradingAllowance { get; init; }
        public decimal Class4LowerProfitsLimit { get; init; }
        public decimal Class4UpperProfitsLimit { get; init; }
        public decimal Class4MainRate { get; init; }
        public decimal Class4AdditionalRate { get; init; }
        public decimal Class2SmallProfitsThreshold { get; init; }
        public decimal Class2WeeklyRate { get; init; }
        public decimal StartingRateForSavingsLimit { get; init; }
        public decimal PersonalSavingsAllowanceBasic { get; init; }
        public decimal PersonalSavingsAllowanceHigher { get; init; }
        public decimal DividendAllowance { get; init; }
        public decimal PensionReliefAtSourceRate { get; init; }
        public decimal PensionAnnualAllowance { get; init; }
        public decimal PensionMinimumReliefAmount { get; init; }
        public decimal StudentLoanUnearnedIncomeLimit { get; init; }
        public decimal PaymentOnAccountThreshold { get; init; }
        public decimal PaymentOnAccountAtSourcePercent { get; init; }
    }

    private sealed class BandRow
    {
        public string TaxRegime { get; init; } = "";
        public string IncomeClass { get; init; } = "";
        public string BandName { get; init; } = "";
        public decimal LowerLimit { get; init; }
        public decimal? UpperLimit { get; init; }
        public decimal Rate { get; init; }
        public bool IsBasicRateBand { get; init; }
    }

    private sealed class ThresholdRow
    {
        public byte StudentLoanPlanId { get; init; }
        public decimal AnnualThreshold { get; init; }
        public decimal Rate { get; init; }
    }
}
