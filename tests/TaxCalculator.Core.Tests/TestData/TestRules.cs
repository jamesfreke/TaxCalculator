using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tests.TestData;

/// <summary>Mirrors the seed scripts 0003_SeedTaxYear2025.sql and 0004_SeedTaxYear2026.sql.</summary>
public static class TestRules
{
    public static readonly IReadOnlyList<TaxBand> RestOfUkBands =
    [
        new("Basic rate", 0, 37700, 0.20m, IsBasicRateBand: true),
        new("Higher rate", 37700, 125140, 0.40m),
        new("Additional rate", 125140, null, 0.45m)
    ];

    public static readonly IReadOnlyList<TaxBand> Scotland2025Bands =
    [
        new("Starter rate", 0, 2827, 0.19m),
        new("Basic rate", 2827, 14921, 0.20m, IsBasicRateBand: true),
        new("Intermediate rate", 14921, 31092, 0.21m),
        new("Higher rate", 31092, 62430, 0.42m),
        new("Advanced rate", 62430, 125140, 0.45m),
        new("Top rate", 125140, null, 0.48m)
    ];

    public static readonly IReadOnlyList<TaxBand> Scotland2026Bands =
    [
        new("Starter rate", 0, 3967, 0.19m),
        new("Basic rate", 3967, 16956, 0.20m, IsBasicRateBand: true),
        new("Intermediate rate", 16956, 31092, 0.21m),
        new("Higher rate", 31092, 62430, 0.42m),
        new("Advanced rate", 62430, 125140, 0.45m),
        new("Top rate", 125140, null, 0.48m)
    ];

    public static TaxYearRules TaxYear2025 { get; } = new()
    {
        TaxYearId = 2025,
        Label = "2025/26",
        StartDate = new DateOnly(2025, 4, 6),
        EndDate = new DateOnly(2026, 4, 5),
        PersonalAllowance = 12570,
        PersonalAllowanceTaperThreshold = 100000,
        TradingAllowance = 1000,
        Class4LowerProfitsLimit = 12570,
        Class4UpperProfitsLimit = 50270,
        Class4MainRate = 0.06m,
        Class4AdditionalRate = 0.02m,
        Class2SmallProfitsThreshold = 6845,
        Class2WeeklyRate = 3.50m,
        StartingRateForSavingsLimit = 5000,
        PersonalSavingsAllowanceBasic = 1000,
        PersonalSavingsAllowanceHigher = 500,
        DividendAllowance = 500,
        PensionReliefAtSourceRate = 0.20m,
        PensionAnnualAllowance = 60000,
        PensionMinimumReliefAmount = 3600,
        StudentLoanUnearnedIncomeLimit = 2000,
        PaymentOnAccountThreshold = 1000,
        PaymentOnAccountAtSourcePercent = 0.80m,
        BandSets =
        [
            new(TaxRegion.RestOfUk, IncomeClass.NonSavings, RestOfUkBands),
            new(TaxRegion.Scotland, IncomeClass.NonSavings, Scotland2025Bands),
            new(TaxRegion.RestOfUk, IncomeClass.Savings, RestOfUkBands),
            new(TaxRegion.RestOfUk, IncomeClass.Dividends,
            [
                new("Ordinary rate", 0, 37700, 0.0875m, IsBasicRateBand: true),
                new("Upper rate", 37700, 125140, 0.3375m),
                new("Additional rate", 125140, null, 0.3935m)
            ])
        ],
        StudentLoanThresholds =
        [
            new(StudentLoanPlan.Plan1, 26065, 0.09m),
            new(StudentLoanPlan.Plan2, 28470, 0.09m),
            new(StudentLoanPlan.Plan4, 32745, 0.09m),
            new(StudentLoanPlan.Postgraduate, 21000, 0.06m)
        ]
    };

    public static TaxYearRules TaxYear2026 { get; } = TaxYear2025 with
    {
        TaxYearId = 2026,
        Label = "2026/27",
        StartDate = new DateOnly(2026, 4, 6),
        EndDate = new DateOnly(2027, 4, 5),
        Class2SmallProfitsThreshold = 7105,
        Class2WeeklyRate = 3.65m,
        BandSets =
        [
            new(TaxRegion.RestOfUk, IncomeClass.NonSavings, RestOfUkBands),
            new(TaxRegion.Scotland, IncomeClass.NonSavings, Scotland2026Bands),
            new(TaxRegion.RestOfUk, IncomeClass.Savings, RestOfUkBands),
            new(TaxRegion.RestOfUk, IncomeClass.Dividends,
            [
                new("Ordinary rate", 0, 37700, 0.1075m, IsBasicRateBand: true),
                new("Upper rate", 37700, 125140, 0.3575m),
                new("Additional rate", 125140, null, 0.3935m)
            ])
        ],
        StudentLoanThresholds =
        [
            new(StudentLoanPlan.Plan1, 26900, 0.09m),
            new(StudentLoanPlan.Plan2, 29385, 0.09m),
            new(StudentLoanPlan.Plan4, 33795, 0.09m),
            new(StudentLoanPlan.Plan5, 25000, 0.09m),
            new(StudentLoanPlan.Postgraduate, 21000, 0.06m)
        ]
    };
}
