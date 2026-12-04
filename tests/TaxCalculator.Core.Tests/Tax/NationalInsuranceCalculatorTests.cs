using Shouldly;
using TaxCalculator.Core.Tax.Calculators;
using TaxCalculator.Core.Tests.TestData;

namespace TaxCalculator.Core.Tests.Tax;

public class NationalInsuranceCalculatorTests
{
    private readonly NationalInsuranceCalculator _calculator = new();

    [Theory]
    [InlineData(10000, 0)]
    [InlineData(12570, 0)]
    [InlineData(40000, 1645.80)]   // 27,430 @ 6%
    [InlineData(50270, 2262.00)]   // 37,700 @ 6%
    [InlineData(80000, 2856.60)]   // 2,262 + 29,730 @ 2%
    public void Class4(decimal profit, decimal expected)
    {
        _calculator.Calculate(profit, TestRules.TaxYear2025).Class4.ShouldBe(expected);
    }

    [Theory]
    [InlineData(0, 182.00)]
    [InlineData(6844, 182.00)]
    [InlineData(6845, 0)]
    [InlineData(40000, 0)]
    public void Class2Voluntary_OnlyBelowSmallProfitsThreshold(decimal profit, decimal expected)
    {
        _calculator.Calculate(profit, TestRules.TaxYear2025).Class2Voluntary.ShouldBe(expected);
    }

    [Fact]
    public void Class2Voluntary_UsesTaxYearRate()
    {
        _calculator.Calculate(5000, TestRules.TaxYear2026).Class2Voluntary.ShouldBe(189.80m);
    }

    [Fact]
    public void AboveUpperLimit_ProducesTwoLines()
    {
        var result = _calculator.Calculate(80000, TestRules.TaxYear2025);

        result.Lines.Select(l => (l.Amount, l.Rate)).ShouldBe([(37700m, 0.06m), (29730m, 0.02m)]);
    }
}
