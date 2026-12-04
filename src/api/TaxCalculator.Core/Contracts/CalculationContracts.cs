using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Tax;

namespace TaxCalculator.Core.Contracts;

public sealed record EstimateOtherIncome(OtherIncomeType Type, decimal GrossAmount, decimal TaxDeducted, decimal StudentLoanDeducted);

/// <summary>Anonymous estimate: the figures are supplied directly and nothing is saved.</summary>
public sealed record EstimateRequest(
    short TaxYearId,
    TaxRegion Region,
    decimal TradingIncome,
    decimal AllowableExpenses,
    IReadOnlyList<EstimateOtherIncome>? OtherIncome,
    decimal PensionContributionsNet,
    IReadOnlyList<StudentLoanPlan>? StudentLoanPlans);

/// <summary>Full calculation from the user's stored invoices, expenses, other income and pensions.</summary>
public sealed record CalculateRequest(short TaxYearId);

public sealed record TaxLineResponse(TaxLineType Type, string BandName, decimal Amount, decimal Rate, decimal Tax);

public sealed record TaxCalculationResponse
{
    /// <summary>Null for an anonymous estimate.</summary>
    public int? TaxCalculationId { get; init; }
    public required short TaxYearId { get; init; }
    public required string TaxYearLabel { get; init; }
    public required TaxRegion Region { get; init; }
    public DateTime? CalculatedAt { get; init; }

    public required bool UsedTradingAllowance { get; init; }
    public required decimal TradingIncome { get; init; }
    public required decimal AllowableExpenses { get; init; }
    public required decimal TradingProfit { get; init; }
    public required decimal OtherNonSavingsIncome { get; init; }
    public required decimal PropertyIncome { get; init; }
    public required decimal SavingsIncome { get; init; }
    public required decimal DividendIncome { get; init; }
    public required decimal TotalIncome { get; init; }

    public required decimal PensionContributionsGross { get; init; }
    public required decimal PersonalAllowance { get; init; }
    public required decimal TaxableIncome { get; init; }

    public required decimal IncomeTax { get; init; }
    public required decimal Class4NI { get; init; }
    public required decimal Class2NIVoluntary { get; init; }
    public required decimal StudentLoanRepayment { get; init; }
    public required decimal TotalLiability { get; init; }
    public required decimal TaxDeductedAtSource { get; init; }
    public required decimal StudentLoanDeductedAtSource { get; init; }
    public required decimal AmountDue { get; init; }
    public required decimal PaymentOnAccount { get; init; }

    public required IReadOnlyList<TaxLineResponse> Lines { get; init; }
    public required IReadOnlyList<TaxWarning> Warnings { get; init; }
}

public sealed record TaxCalculationSummary(
    int TaxCalculationId,
    short TaxYearId,
    string TaxYearLabel,
    TaxRegion Region,
    DateTime CalculatedAt,
    decimal TotalIncome,
    decimal TotalLiability,
    decimal AmountDue);

public static class TaxCalculationMapper
{
    public static TaxCalculationResponse ToResponse(TaxCalculationResult result, string taxYearLabel) => new()
    {
        TaxYearId = result.TaxYearId,
        TaxYearLabel = taxYearLabel,
        Region = result.Region,
        UsedTradingAllowance = result.Trading.UsedTradingAllowance,
        TradingIncome = result.Trading.Income,
        AllowableExpenses = result.Trading.AllowableExpenses,
        TradingProfit = result.Trading.Profit,
        OtherNonSavingsIncome = result.OtherNonSavingsIncome,
        PropertyIncome = result.Income.Property,
        SavingsIncome = result.Income.Savings,
        DividendIncome = result.Income.Dividends,
        TotalIncome = result.TotalIncome,
        PensionContributionsGross = result.Pension.RelievableGross,
        PersonalAllowance = result.PersonalAllowance.Allowance,
        TaxableIncome = result.TaxableIncome,
        IncomeTax = result.IncomeTax.Total,
        Class4NI = result.NationalInsurance.Class4,
        Class2NIVoluntary = result.NationalInsurance.Class2Voluntary,
        StudentLoanRepayment = result.StudentLoan.Repayment,
        TotalLiability = result.TotalLiability,
        TaxDeductedAtSource = result.TaxDeductedAtSource,
        StudentLoanDeductedAtSource = result.StudentLoanDeductedAtSource,
        AmountDue = result.AmountDue,
        PaymentOnAccount = result.PaymentOnAccount.EachPayment,
        Lines = result.Lines.Select(l => new TaxLineResponse(l.Type, l.BandName, l.Amount, l.Rate, l.Tax)).ToList(),
        Warnings = result.Warnings
    };
}
