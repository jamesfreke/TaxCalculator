using TaxCalculator.Core.Domain;

namespace TaxCalculator.Core.Tax;

public sealed record OtherIncomeItem(OtherIncomeType Type, decimal GrossAmount, decimal TaxDeducted = 0, decimal StudentLoanDeducted = 0);

public sealed record TaxCalculationInput
{
    public required TaxRegion Region { get; init; }
    public decimal TradingIncome { get; init; }
    public decimal AllowableExpenses { get; init; }
    public IReadOnlyList<OtherIncomeItem> OtherIncome { get; init; } = [];
    /// <summary>Relief-at-source pension contributions: the amount the user actually paid.</summary>
    public decimal PensionContributionsNet { get; init; }
    public IReadOnlyList<StudentLoanPlan> StudentLoanPlans { get; init; } = [];
}

public sealed record IncomeByClass(decimal NonSavings, decimal Property, decimal Savings, decimal Dividends)
{
    public static readonly IncomeByClass Zero = new(0, 0, 0, 0);

    public decimal Total => NonSavings + Property + Savings + Dividends;
}

public enum TaxLineType
{
    NonSavingsIncome = 1,
    PropertyIncome = 2,
    SavingsIncome = 3,
    DividendIncome = 4,
    Class4NI = 5,
    StudentLoan = 6
}

public sealed record TaxLine(TaxLineType Type, string BandName, decimal Amount, decimal Rate, decimal Tax);

public sealed record TaxWarning(string Code, string Message);

public static class TaxWarningCodes
{
    public const string TradingLoss = "TRADING_LOSS";
    public const string PensionReliefCapped = "PENSION_RELIEF_CAPPED";
    public const string PensionAnnualAllowanceExceeded = "PENSION_ANNUAL_ALLOWANCE_EXCEEDED";
    public const string Class2VoluntaryAvailable = "CLASS2_VOLUNTARY_AVAILABLE";
    public const string StudentLoanPlanNotApplicable = "STUDENT_LOAN_PLAN_NOT_APPLICABLE";
}

public sealed record TradingProfitResult(
    decimal Income,
    decimal AllowableExpenses,
    decimal Deduction,
    bool UsedTradingAllowance,
    decimal Profit,
    decimal Loss);

public sealed record PensionReliefResult(
    decimal NetPaid,
    decimal GrossContributions,
    decimal RelievableGross,
    IReadOnlyList<TaxWarning> Warnings)
{
    public static readonly PensionReliefResult None = new(0, 0, 0, []);

    /// <summary>Relief at source extends the basic and higher rate limits by the relievable gross amount.</summary>
    public decimal BandExtension => RelievableGross;
}

public sealed record PersonalAllowanceResult(
    decimal AdjustedNetIncome,
    decimal Allowance,
    IncomeByClass TaxableIncome);

public sealed record IncomeTaxResult(decimal Total, decimal PersonalSavingsAllowance, IReadOnlyList<TaxLine> Lines);

public sealed record NationalInsuranceResult(
    decimal Class4,
    decimal Class2Voluntary,
    IReadOnlyList<TaxLine> Lines);

public sealed record StudentLoanResult(
    decimal IncomeAssessed,
    decimal Repayment,
    IReadOnlyList<TaxLine> Lines,
    IReadOnlyList<TaxWarning> Warnings)
{
    public static readonly StudentLoanResult None = new(0, 0, [], []);
}

public enum PaymentOnAccountStatus
{
    Required = 1,
    BelowThreshold = 2,
    MostlyTaxedAtSource = 3
}

public sealed record PaymentOnAccountResult(PaymentOnAccountStatus Status, decimal EachPayment);

public sealed record TaxCalculationResult
{
    public required short TaxYearId { get; init; }
    public required TaxRegion Region { get; init; }
    public required TradingProfitResult Trading { get; init; }
    /// <summary>Total income by class; NonSavings includes the trading profit.</summary>
    public required IncomeByClass Income { get; init; }
    public required decimal OtherNonSavingsIncome { get; init; }
    public required PensionReliefResult Pension { get; init; }
    public required PersonalAllowanceResult PersonalAllowance { get; init; }
    public required IncomeTaxResult IncomeTax { get; init; }
    public required NationalInsuranceResult NationalInsurance { get; init; }
    public required StudentLoanResult StudentLoan { get; init; }
    public required decimal TaxDeductedAtSource { get; init; }
    public required decimal StudentLoanDeductedAtSource { get; init; }
    public required PaymentOnAccountResult PaymentOnAccount { get; init; }
    public required IReadOnlyList<TaxWarning> Warnings { get; init; }

    public decimal TotalIncome => Income.Total;
    public decimal TaxableIncome => PersonalAllowance.TaxableIncome.Total;
    public decimal TotalLiability => IncomeTax.Total + NationalInsurance.Class4 + StudentLoan.Repayment;
    /// <summary>What is left to pay after deductions at source. Negative means a repayment is due.</summary>
    public decimal AmountDue => TotalLiability - TaxDeductedAtSource - StudentLoanDeductedAtSource;

    public IEnumerable<TaxLine> Lines =>
        IncomeTax.Lines.Concat(NationalInsurance.Lines).Concat(StudentLoan.Lines);
}
