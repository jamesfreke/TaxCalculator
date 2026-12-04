using Shouldly;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Tax;
using TaxCalculator.Core.Tax.Calculators;
using TaxCalculator.Core.Tests.TestData;

namespace TaxCalculator.Core.Tests.Tax;

/// <summary>Inputs are taxable income, i.e. already after the personal allowance.</summary>
public class IncomeTaxCalculatorTests
{
    private readonly IncomeTaxCalculator _calculator = new(new BandAllocator());

    private static IncomeByClass NonSavings(decimal amount) => new(amount, 0, 0, 0);

    [Theory]
    [InlineData(27430, 5486.00)]                  // all basic rate
    [InlineData(37700, 7540.00)]                  // top of basic rate band
    [InlineData(67430, 19432.00)]                 // 7,540 + 29,730 @ 40%
    [InlineData(130000, 44703.00)]                // 7,540 + 34,976 + 4,860 @ 45%
    public void RestOfUk_NonSavings(decimal taxable, decimal expected)
    {
        var result = _calculator.Calculate(NonSavings(taxable), TaxRegion.RestOfUk, 0, TestRules.TaxYear2025);

        result.Total.ShouldBe(expected);
    }

    [Theory]
    [InlineData(2000, 380.00)]                    // starter only
    [InlineData(27430, 5582.82)]                  // 537.13 + 2,418.80 + 12,509 @ 21%
    [InlineData(37430, 9013.80)]                  // 537.13 + 2,418.80 + 3,395.91 + 6,338 @ 42%
    [InlineData(130000, 50066.10)]                // 6,351.84 + 31,338 @ 42% + 62,710 @ 45% + 4,860 @ 48%
    public void Scotland_NonSavings2025(decimal taxable, decimal expected)
    {
        var result = _calculator.Calculate(NonSavings(taxable), TaxRegion.Scotland, 0, TestRules.TaxYear2025);

        result.Total.ShouldBe(expected);
    }

    [Fact]
    public void Scotland_NonSavings2026_UsesRaisedStarterAndBasicThresholds()
    {
        // 3,967 @ 19% = 753.73; 12,989 @ 20% = 2,597.80; 474 @ 21% = 99.54
        var result = _calculator.Calculate(NonSavings(17430), TaxRegion.Scotland, 0, TestRules.TaxYear2026);

        result.Total.ShouldBe(3451.07m);
    }

    [Fact]
    public void BandExtension_MovesIncomeFromHigherToBasicRate()
    {
        // basic band extended to 42,700: 42,700 @ 20% = 8,540; 4,730 @ 40% = 1,892
        var result = _calculator.Calculate(NonSavings(47430), TaxRegion.RestOfUk, 5000, TestRules.TaxYear2025);

        result.Total.ShouldBe(10432.00m);
    }

    [Fact]
    public void BandExtension_Scotland_GivesReliefAtMarginalRate()
    {
        // Without extension 9,013.80; extension of 2,500 saves 2,500 x (42% - 20%) = 550
        var result = _calculator.Calculate(NonSavings(37430), TaxRegion.Scotland, 2500, TestRules.TaxYear2025);

        result.Total.ShouldBe(8463.80m);
    }

    [Fact]
    public void Property_StacksOnTopOfNonSavingsUsingRegionBands()
    {
        // non-savings 17,430 @ 20% = 3,486; property 10,000 @ 20% = 2,000
        var result = _calculator.Calculate(new IncomeByClass(17430, 10000, 0, 0), TaxRegion.RestOfUk, 0, TestRules.TaxYear2025);

        result.Total.ShouldBe(5486.00m);
        result.Lines.Where(l => l.Type == TaxLineType.PropertyIncome).Sum(l => l.Amount).ShouldBe(10000);
    }

    [Fact]
    public void Property_Scotland_UsesScottishBands()
    {
        // property sits entirely in the intermediate band: 10,000 @ 21%
        var result = _calculator.Calculate(new IncomeByClass(17430, 10000, 0, 0), TaxRegion.Scotland, 0, TestRules.TaxYear2025);

        result.Lines.Where(l => l.Type == TaxLineType.PropertyIncome).Sum(l => l.Tax).ShouldBe(2100.00m);
    }

    [Fact]
    public void Savings_StartingRateForSavings_AppliesWhenNonSavingsBelowLimit()
    {
        // 2,570 starting rate, remaining 430 covered by the £1,000 personal savings allowance
        var result = _calculator.Calculate(new IncomeByClass(2430, 0, 3000, 0), TaxRegion.RestOfUk, 0, TestRules.TaxYear2025);

        var savings = result.Lines.Where(l => l.Type == TaxLineType.SavingsIncome).ToList();
        savings.Single(l => l.BandName == "Starting rate for savings").Amount.ShouldBe(2570);
        savings.Single(l => l.BandName == "Personal Savings Allowance").Amount.ShouldBe(430);
        savings.Sum(l => l.Tax).ShouldBe(0);
        result.Total.ShouldBe(486.00m);
    }

    [Fact]
    public void Savings_BasicRateTaxpayer_GetsFullPersonalSavingsAllowance()
    {
        // 1,000 allowance then 2,000 @ 20%
        var result = _calculator.Calculate(new IncomeByClass(7430, 0, 3000, 0), TaxRegion.RestOfUk, 0, TestRules.TaxYear2025);

        result.PersonalSavingsAllowance.ShouldBe(1000);
        result.Lines.Where(l => l.Type == TaxLineType.SavingsIncome).Sum(l => l.Tax).ShouldBe(400.00m);
    }

    [Fact]
    public void Savings_HigherRateTaxpayer_GetsReducedAllowance()
    {
        // 500 allowance then 1,500 @ 40%
        var result = _calculator.Calculate(new IncomeByClass(47430, 0, 2000, 0), TaxRegion.RestOfUk, 0, TestRules.TaxYear2025);

        result.PersonalSavingsAllowance.ShouldBe(500);
        result.Lines.Where(l => l.Type == TaxLineType.SavingsIncome).Sum(l => l.Tax).ShouldBe(600.00m);
    }

    [Fact]
    public void Savings_AdditionalRateTaxpayer_GetsNoAllowance()
    {
        var result = _calculator.Calculate(new IncomeByClass(130000, 0, 1000, 0), TaxRegion.RestOfUk, 0, TestRules.TaxYear2025);

        result.PersonalSavingsAllowance.ShouldBe(0);
        result.Lines.Where(l => l.Type == TaxLineType.SavingsIncome).Sum(l => l.Tax).ShouldBe(450.00m);
    }

    [Fact]
    public void Savings_ScottishTaxpayer_UsesUkBands()
    {
        // Scottish higher rate on non-savings, but total 34,430 is UK basic rate: £1,000 PSA then 1,000 @ 20%
        var result = _calculator.Calculate(new IncomeByClass(32430, 0, 2000, 0), TaxRegion.Scotland, 0, TestRules.TaxYear2025);

        result.PersonalSavingsAllowance.ShouldBe(1000);
        result.Lines.Where(l => l.Type == TaxLineType.SavingsIncome).Sum(l => l.Tax).ShouldBe(200.00m);
        result.Total.ShouldBe(7113.80m);
    }

    [Fact]
    public void Dividends_AllowanceThenOrdinaryRate()
    {
        // 500 allowance then 9,500 @ 8.75%
        var result = _calculator.Calculate(new IncomeByClass(17430, 0, 0, 10000), TaxRegion.RestOfUk, 0, TestRules.TaxYear2025);

        result.Lines.Where(l => l.Type == TaxLineType.DividendIncome).Sum(l => l.Tax).ShouldBe(831.25m);
        result.Total.ShouldBe(4317.25m);
    }

    [Theory]
    [InlineData(2025, 2013.74)]  // 4,770 @ 8.75% = 417.37 (truncated); 4,730 @ 33.75% = 1,596.37
    [InlineData(2026, 2203.74)]  // 4,770 @ 10.75% = 512.77; 4,730 @ 35.75% = 1,690.97
    public void Dividends_CrossingIntoUpperRate(int taxYear, decimal expectedDividendTax)
    {
        var rules = taxYear == 2025 ? TestRules.TaxYear2025 : TestRules.TaxYear2026;

        var result = _calculator.Calculate(new IncomeByClass(32430, 0, 0, 10000), TaxRegion.RestOfUk, 0, rules);

        result.Lines.Where(l => l.Type == TaxLineType.DividendIncome).Sum(l => l.Tax).ShouldBe(expectedDividendTax);
    }

    [Fact]
    public void Dividends_ScottishTaxpayer_UsesUkBands()
    {
        // Scottish intermediate rate on non-savings, dividends still at UK ordinary rate: 4,500 @ 8.75%
        var result = _calculator.Calculate(new IncomeByClass(27430, 0, 0, 5000), TaxRegion.Scotland, 0, TestRules.TaxYear2025);

        result.Lines.Where(l => l.Type == TaxLineType.DividendIncome).Sum(l => l.Tax).ShouldBe(393.75m);
        result.Total.ShouldBe(5976.57m);
    }

    [Fact]
    public void NoTaxableIncome_NoLines()
    {
        var result = _calculator.Calculate(IncomeByClass.Zero, TaxRegion.RestOfUk, 0, TestRules.TaxYear2025);

        result.Total.ShouldBe(0);
        result.Lines.ShouldBeEmpty();
    }
}
