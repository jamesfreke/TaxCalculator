using Shouldly;
using TaxCalculator.Core.Tax;
using TaxCalculator.Core.Tax.Calculators;
using TaxCalculator.Core.Tests.TestData;

namespace TaxCalculator.Core.Tests.Tax;

public class PensionReliefCalculatorTests
{
    private readonly PensionReliefCalculator _calculator = new();

    [Fact]
    public void NoContributions_ReturnsNone()
    {
        _calculator.Calculate(0, 50000, TestRules.TaxYear2025).ShouldBe(PensionReliefResult.None);
    }

    [Fact]
    public void GrossesUpAtBasicRate()
    {
        var result = _calculator.Calculate(4000, 60000, TestRules.TaxYear2025);

        result.GrossContributions.ShouldBe(5000);
        result.RelievableGross.ShouldBe(5000);
        result.BandExtension.ShouldBe(5000);
        result.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public void GrossAboveEarnings_CapsAtEarnings()
    {
        var result = _calculator.Calculate(8000, 6000, TestRules.TaxYear2025);

        result.GrossContributions.ShouldBe(10000);
        result.RelievableGross.ShouldBe(6000);
        result.Warnings.Single().Code.ShouldBe(TaxWarningCodes.PensionReliefCapped);
    }

    [Fact]
    public void LowEarnings_CapsAtMinimumReliefAmount()
    {
        var result = _calculator.Calculate(4000, 2000, TestRules.TaxYear2025);

        result.GrossContributions.ShouldBe(5000);
        result.RelievableGross.ShouldBe(3600);
        result.Warnings.Single().Code.ShouldBe(TaxWarningCodes.PensionReliefCapped);
    }

    [Fact]
    public void LowEarnings_WithinMinimumReliefAmount_IsNotCapped()
    {
        var result = _calculator.Calculate(2880, 0, TestRules.TaxYear2025);

        result.RelievableGross.ShouldBe(3600);
        result.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public void AboveAnnualAllowance_Warns()
    {
        var result = _calculator.Calculate(56000, 200000, TestRules.TaxYear2025);

        result.GrossContributions.ShouldBe(70000);
        result.RelievableGross.ShouldBe(70000);
        result.Warnings.Single().Code.ShouldBe(TaxWarningCodes.PensionAnnualAllowanceExceeded);
    }
}
