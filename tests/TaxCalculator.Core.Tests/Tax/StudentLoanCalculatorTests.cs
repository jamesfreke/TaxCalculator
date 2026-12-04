using Shouldly;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Tax;
using TaxCalculator.Core.Tax.Calculators;
using TaxCalculator.Core.Tests.TestData;

namespace TaxCalculator.Core.Tests.Tax;

public class StudentLoanCalculatorTests
{
    private readonly StudentLoanCalculator _calculator = new();

    [Fact]
    public void NoPlans_ReturnsNone()
    {
        _calculator.Calculate([], 50000, 0, TestRules.TaxYear2025).ShouldBe(StudentLoanResult.None);
    }

    [Theory]
    [InlineData(StudentLoanPlan.Plan1, 1254)]   // 13,935 @ 9% = 1,254.15
    [InlineData(StudentLoanPlan.Plan2, 1037)]   // 11,530 @ 9% = 1,037.70
    [InlineData(StudentLoanPlan.Plan4, 652)]    // 7,255 @ 9% = 652.95
    public void SinglePlan_NinePercentAboveThreshold_RoundedDownToPounds(StudentLoanPlan plan, decimal expected)
    {
        _calculator.Calculate([plan], 40000, 0, TestRules.TaxYear2025).Repayment.ShouldBe(expected);
    }

    [Fact]
    public void BelowThreshold_NothingToRepay()
    {
        var result = _calculator.Calculate([StudentLoanPlan.Plan2], 25000, 0, TestRules.TaxYear2025);

        result.Repayment.ShouldBe(0);
        result.Lines.ShouldBeEmpty();
    }

    [Fact]
    public void MultipleUndergraduatePlans_UseLowestThreshold()
    {
        var result = _calculator.Calculate([StudentLoanPlan.Plan2, StudentLoanPlan.Plan1], 40000, 0, TestRules.TaxYear2025);

        result.Repayment.ShouldBe(1254);
        result.Lines.Single().BandName.ShouldBe("Plan 1");
    }

    [Fact]
    public void Postgraduate_RepaysAlongsideUndergraduatePlan()
    {
        // Plan 2: 1,037; postgraduate: 19,000 @ 6% = 1,140
        var result = _calculator.Calculate([StudentLoanPlan.Plan2, StudentLoanPlan.Postgraduate], 40000, 0, TestRules.TaxYear2025);

        result.Repayment.ShouldBe(2177);
        result.Lines.Count.ShouldBe(2);
    }

    [Fact]
    public void UnearnedIncomeAtLimit_IsIgnored()
    {
        // 1,530 @ 9% = 137.70
        _calculator.Calculate([StudentLoanPlan.Plan2], 30000, 2000, TestRules.TaxYear2025).Repayment.ShouldBe(137);
    }

    [Fact]
    public void UnearnedIncomeAboveLimit_IsIncludedInFull()
    {
        // income 32,001: 3,531 @ 9% = 317.79
        var result = _calculator.Calculate([StudentLoanPlan.Plan2], 30000, 2001, TestRules.TaxYear2025);

        result.IncomeAssessed.ShouldBe(32001);
        result.Repayment.ShouldBe(317);
    }

    [Fact]
    public void PlanWithoutThresholdForYear_IsSkippedWithWarning()
    {
        var result = _calculator.Calculate([StudentLoanPlan.Plan5], 40000, 0, TestRules.TaxYear2025);

        result.Repayment.ShouldBe(0);
        result.Warnings.Single().Code.ShouldBe(TaxWarningCodes.StudentLoanPlanNotApplicable);
    }

    [Fact]
    public void Plan5_AppliesFrom2026()
    {
        // 15,000 @ 9%
        _calculator.Calculate([StudentLoanPlan.Plan5], 40000, 0, TestRules.TaxYear2026).Repayment.ShouldBe(1350);
    }
}
