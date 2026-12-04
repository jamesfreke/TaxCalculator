using Shouldly;
using TaxCalculator.Core.Tax;
using TaxCalculator.Core.Tax.Calculators;
using TaxCalculator.Core.Tests.TestData;

namespace TaxCalculator.Core.Tests.Tax;

public class PaymentOnAccountCalculatorTests
{
    private readonly PaymentOnAccountCalculator _calculator = new();

    [Theory]
    [InlineData(500, 0)]
    [InlineData(1000, 0)]
    [InlineData(5000, 4000)]
    public void LiabilityAtOrBelowThreshold_NotRequired(decimal liability, decimal deducted)
    {
        var result = _calculator.Calculate(liability, deducted, TestRules.TaxYear2025);

        result.Status.ShouldBe(PaymentOnAccountStatus.BelowThreshold);
        result.EachPayment.ShouldBe(0);
    }

    [Fact]
    public void JustAboveThreshold_Required_HalvedAndTruncatedToPence()
    {
        var result = _calculator.Calculate(1000.01m, 0, TestRules.TaxYear2025);

        result.Status.ShouldBe(PaymentOnAccountStatus.Required);
        result.EachPayment.ShouldBe(500.00m);
    }

    [Fact]
    public void MoreThanEightyPercentDeductedAtSource_NotRequired()
    {
        var result = _calculator.Calculate(13032, 11432, TestRules.TaxYear2025);

        result.Status.ShouldBe(PaymentOnAccountStatus.MostlyTaxedAtSource);
    }

    [Fact]
    public void ExactlyEightyPercentDeductedAtSource_StillRequired()
    {
        var result = _calculator.Calculate(10000, 8000, TestRules.TaxYear2025);

        result.Status.ShouldBe(PaymentOnAccountStatus.Required);
        result.EachPayment.ShouldBe(1000);
    }

    [Fact]
    public void Required_IsHalfOfLiabilityAfterDeductions()
    {
        var result = _calculator.Calculate(7931.80m, 3486, TestRules.TaxYear2025);

        result.EachPayment.ShouldBe(2222.90m);
    }
}
