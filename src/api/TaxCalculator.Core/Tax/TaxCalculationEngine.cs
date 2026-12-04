using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Tax.Calculators;
using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax;

public sealed class TaxCalculationEngine(
    ITradingProfitCalculator tradingProfitCalculator,
    IPensionReliefCalculator pensionReliefCalculator,
    IPersonalAllowanceCalculator personalAllowanceCalculator,
    IIncomeTaxCalculator incomeTaxCalculator,
    INationalInsuranceCalculator nationalInsuranceCalculator,
    IStudentLoanCalculator studentLoanCalculator,
    IPaymentOnAccountCalculator paymentOnAccountCalculator) : ITaxCalculationEngine
{
    public TaxCalculationResult Calculate(TaxCalculationInput input, TaxYearRules rules)
    {
        var trading = tradingProfitCalculator.Calculate(input.TradingIncome, input.AllowableExpenses, rules);

        decimal OtherIncome(Func<OtherIncomeItem, bool> predicate) =>
            Money.IncomePounds(input.OtherIncome.Where(predicate).Sum(i => i.GrossAmount));

        var otherNonSavings = OtherIncome(i => i.Type.GetIncomeClass() == IncomeClass.NonSavings);
        var income = new IncomeByClass(
            NonSavings: trading.Profit + otherNonSavings,
            Property: OtherIncome(i => i.Type.GetIncomeClass() == IncomeClass.Property),
            Savings: OtherIncome(i => i.Type.GetIncomeClass() == IncomeClass.Savings),
            Dividends: OtherIncome(i => i.Type.GetIncomeClass() == IncomeClass.Dividends));

        var earnedIncome = trading.Profit + OtherIncome(i => i.Type.IsEarned());
        var unearnedIncome = income.Total - earnedIncome;

        var pension = pensionReliefCalculator.Calculate(input.PensionContributionsNet, earnedIncome, rules);
        var personalAllowance = personalAllowanceCalculator.Calculate(income, pension.RelievableGross, rules);
        var incomeTax = incomeTaxCalculator.Calculate(personalAllowance.TaxableIncome, input.Region, pension.BandExtension, rules);
        var nationalInsurance = nationalInsuranceCalculator.Calculate(trading.Profit, rules);
        var studentLoan = studentLoanCalculator.Calculate(input.StudentLoanPlans, earnedIncome, unearnedIncome, rules);

        var taxDeducted = input.OtherIncome.Where(i => i.Type.AllowsTaxDeducted()).Sum(i => i.TaxDeducted);
        var studentLoanDeducted = input.OtherIncome.Where(i => i.Type.AllowsStudentLoanDeducted()).Sum(i => i.StudentLoanDeducted);
        var paymentOnAccount = paymentOnAccountCalculator.Calculate(incomeTax.Total + nationalInsurance.Class4, taxDeducted, rules);

        return new TaxCalculationResult
        {
            TaxYearId = rules.TaxYearId,
            Region = input.Region,
            Trading = trading,
            Income = income,
            OtherNonSavingsIncome = otherNonSavings,
            Pension = pension,
            PersonalAllowance = personalAllowance,
            IncomeTax = incomeTax,
            NationalInsurance = nationalInsurance,
            StudentLoan = studentLoan,
            TaxDeductedAtSource = taxDeducted,
            StudentLoanDeductedAtSource = studentLoanDeducted,
            PaymentOnAccount = paymentOnAccount,
            Warnings = BuildWarnings(trading, pension, nationalInsurance, studentLoan, rules)
        };
    }

    private static List<TaxWarning> BuildWarnings(
        TradingProfitResult trading,
        PensionReliefResult pension,
        NationalInsuranceResult nationalInsurance,
        StudentLoanResult studentLoan,
        TaxYearRules rules)
    {
        var warnings = new List<TaxWarning>();

        if (trading.Loss > 0)
        {
            warnings.Add(new TaxWarning(
                TaxWarningCodes.TradingLoss,
                $"Your allowable expenses exceed your income by {Money.Format(trading.Loss)}. " +
                "Relief for trading losses is not included in this calculation."));
        }

        if (nationalInsurance.Class2Voluntary > 0)
        {
            warnings.Add(new TaxWarning(
                TaxWarningCodes.Class2VoluntaryAvailable,
                $"Your profit is below the small profits threshold of {Money.Format(rules.Class2SmallProfitsThreshold)}. " +
                $"You can choose to pay voluntary Class 2 National Insurance of {Money.Format(nationalInsurance.Class2Voluntary)} " +
                "to protect your State Pension record. It is not included in the amount due."));
        }

        warnings.AddRange(pension.Warnings);
        warnings.AddRange(studentLoan.Warnings);
        return warnings;
    }
}
