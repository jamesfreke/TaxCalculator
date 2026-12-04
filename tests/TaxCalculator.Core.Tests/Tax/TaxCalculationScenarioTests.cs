using Shouldly;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Tax;
using TaxCalculator.Core.Tests.TestData;

namespace TaxCalculator.Core.Tests.Tax;

/// <summary>
/// End-to-end calculations through the real calculators. Expected figures are worked by hand in the
/// comments so each scenario can be checked against HMRC guidance.
/// </summary>
public class TaxCalculationScenarioTests
{
    private readonly TaxCalculationEngine _engine = EngineFactory.Create();

    private TaxCalculationResult Calculate(
        decimal income,
        decimal expenses,
        TaxRegion region = TaxRegion.RestOfUk,
        IReadOnlyList<OtherIncomeItem>? otherIncome = null,
        decimal pensionNet = 0,
        IReadOnlyList<StudentLoanPlan>? plans = null,
        int taxYear = 2025) =>
        _engine.Calculate(new TaxCalculationInput
        {
            Region = region,
            TradingIncome = income,
            AllowableExpenses = expenses,
            OtherIncome = otherIncome ?? [],
            PensionContributionsNet = pensionNet,
            StudentLoanPlans = plans ?? []
        }, taxYear == 2025 ? TestRules.TaxYear2025 : TestRules.TaxYear2026);

    [Fact]
    public void BasicRateSoleTrader()
    {
        // profit 40,000; taxable 27,430 @ 20% = 5,486; Class 4 27,430 @ 6% = 1,645.80
        var result = Calculate(50000, 10000);

        result.Trading.Profit.ShouldBe(40000);
        result.IncomeTax.Total.ShouldBe(5486.00m);
        result.NationalInsurance.Class4.ShouldBe(1645.80m);
        result.TotalLiability.ShouldBe(7131.80m);
        result.AmountDue.ShouldBe(7131.80m);
        result.PaymentOnAccount.ShouldBe(new PaymentOnAccountResult(PaymentOnAccountStatus.Required, 3565.90m));
        result.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public void SmallSideBusiness_UsesTradingAllowance_NoTax()
    {
        var result = Calculate(3000, 500);

        result.Trading.UsedTradingAllowance.ShouldBeTrue();
        result.Trading.Profit.ShouldBe(2000);
        result.TotalLiability.ShouldBe(0);
        result.NationalInsurance.Class2Voluntary.ShouldBe(182.00m);
        result.Warnings.Single().Code.ShouldBe(TaxWarningCodes.Class2VoluntaryAvailable);
        result.PaymentOnAccount.Status.ShouldBe(PaymentOnAccountStatus.BelowThreshold);
    }

    [Fact]
    public void TradingLoss_IsWarnedAndNotRelieved()
    {
        var result = Calculate(5000, 7000);

        result.Trading.Loss.ShouldBe(2000);
        result.TotalLiability.ShouldBe(0);
        result.Warnings.Select(w => w.Code).ShouldContain(TaxWarningCodes.TradingLoss);
    }

    [Fact]
    public void HigherRateSoleTrader()
    {
        // profit 80,000; taxable 67,430: 7,540 + 29,730 @ 40% = 19,432; Class 4: 2,262 + 594.60
        var result = Calculate(85000, 5000);

        result.IncomeTax.Total.ShouldBe(19432.00m);
        result.NationalInsurance.Class4.ShouldBe(2856.60m);
    }

    [Fact]
    public void PersonalAllowanceTaper()
    {
        // profit 110,000; allowance 7,570; taxable 102,430: 7,540 + 64,730 @ 40% = 33,432
        var result = Calculate(115000, 5000);

        result.PersonalAllowance.Allowance.ShouldBe(7570);
        result.IncomeTax.Total.ShouldBe(33432.00m);
        result.NationalInsurance.Class4.ShouldBe(3456.60m);
    }

    [Fact]
    public void AdditionalRate_NoPersonalAllowance()
    {
        // profit 130,000: 7,540 + 87,440 @ 40% + 4,860 @ 45%
        var result = Calculate(135000, 5000);

        result.PersonalAllowance.Allowance.ShouldBe(0);
        result.IncomeTax.Total.ShouldBe(44703.00m);
    }

    [Fact]
    public void Scotland_HigherRate()
    {
        // taxable 37,430: 537.13 + 2,418.80 + 3,395.91 + 2,661.96
        var result = Calculate(55000, 5000, TaxRegion.Scotland);

        result.IncomeTax.Total.ShouldBe(9013.80m);
        result.NationalInsurance.Class4.ShouldBe(2245.80m);
    }

    [Fact]
    public void Scotland_2026_RaisedThresholds()
    {
        // profit 30,000; taxable 17,430: 753.73 + 2,597.80 + 99.54
        var result = Calculate(35000, 5000, TaxRegion.Scotland, taxYear: 2026);

        result.IncomeTax.Total.ShouldBe(3451.07m);
    }

    [Fact]
    public void PensionContribution_ExtendsBasicRateBand()
    {
        // profit 60,000; net 4,000 = gross 5,000; basic band to 42,700: 8,540 + 4,730 @ 40% = 10,432
        var result = Calculate(65000, 5000, pensionNet: 4000);

        result.Pension.GrossContributions.ShouldBe(5000);
        result.IncomeTax.Total.ShouldBe(10432.00m);
    }

    [Fact]
    public void PensionContribution_RestoresPersonalAllowance()
    {
        // profit 110,000; gross 10,000 brings adjusted net income to 100,000
        // taxable 97,430; basic band to 47,700: 9,540 + 49,730 @ 40% = 29,432
        var result = Calculate(115000, 5000, pensionNet: 8000);

        result.PersonalAllowance.Allowance.ShouldBe(12570);
        result.IncomeTax.Total.ShouldBe(29432.00m);
    }

    [Fact]
    public void PensionContribution_LowEarner_CappedAt3600()
    {
        var result = Calculate(3000, 0, pensionNet: 4000);

        result.Pension.RelievableGross.ShouldBe(3600);
        result.Warnings.Select(w => w.Code).ShouldContain(TaxWarningCodes.PensionReliefCapped);
    }

    [Fact]
    public void EmploymentAndSelfEmployment()
    {
        // employment 30,000 (PAYE 3,486) + profit 20,000 = 50,000; taxable 37,430 @ 20% = 7,486
        // Class 4 on 20,000 only: 7,430 @ 6% = 445.80
        var result = Calculate(25000, 5000, otherIncome: [new(OtherIncomeType.Employment, 30000, TaxDeducted: 3486)]);

        result.IncomeTax.Total.ShouldBe(7486.00m);
        result.NationalInsurance.Class4.ShouldBe(445.80m);
        result.TotalLiability.ShouldBe(7931.80m);
        result.AmountDue.ShouldBe(4445.80m);
        result.PaymentOnAccount.ShouldBe(new PaymentOnAccountResult(PaymentOnAccountStatus.Required, 2222.90m));
    }

    [Fact]
    public void MostlyTaxedThroughPaye_NoPaymentsOnAccount()
    {
        // employment 60,000 (PAYE 11,432) + profit 4,000; total tax 13,032; 87.7% deducted at source
        var result = Calculate(6000, 2000, otherIncome: [new(OtherIncomeType.Employment, 60000, TaxDeducted: 11432)]);

        result.IncomeTax.Total.ShouldBe(13032.00m);
        result.NationalInsurance.Class4.ShouldBe(0);
        result.AmountDue.ShouldBe(1600.00m);
        result.PaymentOnAccount.Status.ShouldBe(PaymentOnAccountStatus.MostlyTaxedAtSource);
    }

    [Fact]
    public void StudentLoan_WithPayeDeductions()
    {
        // earned 40,000: Plan 2 11,530 @ 9% = 1,037; PAYE already took 137
        // tax 5,486 - PAYE 3,486; liability 5,486 + 1,037 = 6,523; due 6,523 - 3,486 - 137 = 2,900
        var result = Calculate(12000, 2000,
            otherIncome: [new(OtherIncomeType.Employment, 30000, TaxDeducted: 3486, StudentLoanDeducted: 137)],
            plans: [StudentLoanPlan.Plan2]);

        result.StudentLoan.Repayment.ShouldBe(1037);
        result.TotalLiability.ShouldBe(6523.00m);
        result.AmountDue.ShouldBe(2900.00m);
        result.PaymentOnAccount.EachPayment.ShouldBe(1000.00m);
    }

    [Fact]
    public void StudentLoan_UnearnedIncomeAboveLimitIncluded()
    {
        // earned 30,000 + savings 2,500 = 32,500: 4,030 @ 9% = 362.70
        var result = Calculate(35000, 5000,
            otherIncome: [new(OtherIncomeType.SavingsInterest, 2500)],
            plans: [StudentLoanPlan.Plan2]);

        result.StudentLoan.Repayment.ShouldBe(362);
    }

    [Fact]
    public void SavingsAtStartingRate()
    {
        // profit 15,000; non-savings taxable 2,430 = 486; savings 3,000 all at 0% (2,570 starting rate + 430 PSA)
        var result = Calculate(16000, 1000, otherIncome: [new(OtherIncomeType.SavingsInterest, 3000)]);

        result.IncomeTax.Total.ShouldBe(486.00m);
    }

    [Fact]
    public void HigherRateTaxpayerWithSavings()
    {
        // non-savings 11,432; savings 500 PSA + 1,500 @ 40% = 600
        var result = Calculate(65000, 5000, otherIncome: [new(OtherIncomeType.SavingsInterest, 2000)]);

        result.IncomeTax.Total.ShouldBe(12032.00m);
    }

    [Fact]
    public void ScottishTaxpayerWithSavings_UsesUkBands()
    {
        var result = Calculate(50000, 5000, TaxRegion.Scotland, [new(OtherIncomeType.SavingsInterest, 2000)]);

        result.IncomeTax.Total.ShouldBe(7113.80m);
    }

    [Theory]
    [InlineData(2025, 8499.74)]   // 6,486 + 417.37 + 1,596.37
    [InlineData(2026, 8689.74)]   // 6,486 + 512.77 + 1,690.97
    public void DividendsCrossingIntoUpperRate(int taxYear, decimal expected)
    {
        var result = Calculate(50000, 5000, otherIncome: [new(OtherIncomeType.Dividends, 10000)], taxYear: taxYear);

        result.IncomeTax.Total.ShouldBe(expected);
    }

    [Fact]
    public void RentalIncome_TaxedButNoClass4()
    {
        // profit 30,000 + rent 10,000: taxable 27,430 @ 20% = 5,486; Class 4 on 30,000 only
        var result = Calculate(35000, 5000, otherIncome: [new(OtherIncomeType.Property, 10000)]);

        result.IncomeTax.Total.ShouldBe(5486.00m);
        result.NationalInsurance.Class4.ShouldBe(1045.80m);
    }

    [Fact]
    public void FullTaxableIncomeIsReported()
    {
        var result = Calculate(50000, 10000, otherIncome: [new(OtherIncomeType.Dividends, 1000)]);

        result.TotalIncome.ShouldBe(41000);
        result.TaxableIncome.ShouldBe(28430);
        result.OtherNonSavingsIncome.ShouldBe(0);
    }
}
