using TaxCalculator.Core.Domain;

namespace TaxCalculator.Core.Tax.Rules;

/// <summary>
/// One band of an income tax ladder. Limits are amounts of taxable income (after the personal allowance).
/// </summary>
public sealed record TaxBand(string Name, decimal LowerLimit, decimal? UpperLimit, decimal Rate, bool IsBasicRateBand = false);

public sealed record TaxBandSet(TaxRegion Regime, IncomeClass IncomeClass, IReadOnlyList<TaxBand> Bands);

public sealed record StudentLoanThreshold(StudentLoanPlan Plan, decimal AnnualThreshold, decimal Rate);

/// <summary>Every rate and threshold for one tax year, loaded from the database.</summary>
public sealed record TaxYearRules
{
    public required short TaxYearId { get; init; }
    public required string Label { get; init; }
    public required DateOnly StartDate { get; init; }
    public required DateOnly EndDate { get; init; }

    public required decimal PersonalAllowance { get; init; }
    public required decimal PersonalAllowanceTaperThreshold { get; init; }
    public required decimal TradingAllowance { get; init; }

    public required decimal Class4LowerProfitsLimit { get; init; }
    public required decimal Class4UpperProfitsLimit { get; init; }
    public required decimal Class4MainRate { get; init; }
    public required decimal Class4AdditionalRate { get; init; }
    public required decimal Class2SmallProfitsThreshold { get; init; }
    public required decimal Class2WeeklyRate { get; init; }

    public required decimal StartingRateForSavingsLimit { get; init; }
    public required decimal PersonalSavingsAllowanceBasic { get; init; }
    public required decimal PersonalSavingsAllowanceHigher { get; init; }
    public required decimal DividendAllowance { get; init; }

    public required decimal PensionReliefAtSourceRate { get; init; }
    public required decimal PensionAnnualAllowance { get; init; }
    public required decimal PensionMinimumReliefAmount { get; init; }

    public required decimal StudentLoanUnearnedIncomeLimit { get; init; }
    public required decimal PaymentOnAccountThreshold { get; init; }
    public required decimal PaymentOnAccountAtSourcePercent { get; init; }

    public required IReadOnlyList<TaxBandSet> BandSets { get; init; }
    public required IReadOnlyList<StudentLoanThreshold> StudentLoanThresholds { get; init; }

    public IReadOnlyList<TaxBand>? FindBands(TaxRegion regime, IncomeClass incomeClass) =>
        BandSets.FirstOrDefault(s => s.Regime == regime && s.IncomeClass == incomeClass)?.Bands;

    public IReadOnlyList<TaxBand> GetBands(TaxRegion regime, IncomeClass incomeClass) =>
        FindBands(regime, incomeClass)
        ?? throw new InvalidOperationException($"No {incomeClass} tax bands configured for {regime} in {Label}.");

    public StudentLoanThreshold? FindStudentLoanThreshold(StudentLoanPlan plan) =>
        StudentLoanThresholds.FirstOrDefault(t => t.Plan == plan);
}
