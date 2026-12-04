using Shouldly;
using TaxCalculator.Core.Tax;
using TaxCalculator.Core.Tax.Calculators;
using TaxCalculator.Core.Tests.TestData;

namespace TaxCalculator.Core.Tests.Tax;

public class PersonalAllowanceCalculatorTests
{
    private readonly PersonalAllowanceCalculator _calculator = new();

    [Theory]
    [InlineData(50000, 12570)]
    [InlineData(100000, 12570)]
    [InlineData(100001, 12570)] // only whole £2 steps reduce the allowance
    [InlineData(100002, 12569)]
    [InlineData(110000, 7570)]
    [InlineData(125139, 1)]
    [InlineData(125140, 0)]
    [InlineData(200000, 0)]
    public void TapersAboveThreshold(decimal income, decimal expectedAllowance)
    {
        var result = _calculator.Calculate(new IncomeByClass(income, 0, 0, 0), 0, TestRules.TaxYear2025);

        result.Allowance.ShouldBe(expectedAllowance);
    }

    [Fact]
    public void PensionContributions_ReduceAdjustedNetIncome()
    {
        var result = _calculator.Calculate(new IncomeByClass(110000, 0, 0, 0), 10000, TestRules.TaxYear2025);

        result.AdjustedNetIncome.ShouldBe(100000);
        result.Allowance.ShouldBe(12570);
    }

    [Fact]
    public void AllowanceIsSetAgainstNonSavingsFirst()
    {
        var result = _calculator.Calculate(new IncomeByClass(20000, 5000, 1000, 1000), 0, TestRules.TaxYear2025);

        result.TaxableIncome.ShouldBe(new IncomeByClass(7430, 5000, 1000, 1000));
    }

    [Fact]
    public void UnusedAllowance_FlowsThroughPropertySavingsThenDividends()
    {
        var result = _calculator.Calculate(new IncomeByClass(5000, 3000, 10000, 2000), 0, TestRules.TaxYear2025);

        result.TaxableIncome.ShouldBe(new IncomeByClass(0, 0, 5430, 2000));
    }

    [Fact]
    public void IncomeBelowAllowance_NothingTaxable()
    {
        var result = _calculator.Calculate(new IncomeByClass(8000, 0, 2000, 500), 0, TestRules.TaxYear2025);

        result.TaxableIncome.ShouldBe(IncomeByClass.Zero);
    }
}
