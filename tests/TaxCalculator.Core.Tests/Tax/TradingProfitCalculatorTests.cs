using Shouldly;
using TaxCalculator.Core.Tax.Calculators;
using TaxCalculator.Core.Tests.TestData;

namespace TaxCalculator.Core.Tests.Tax;

public class TradingProfitCalculatorTests
{
    private readonly TradingProfitCalculator _calculator = new();

    [Fact]
    public void ExpensesAboveTradingAllowance_DeductsExpenses()
    {
        var result = _calculator.Calculate(50000, 10000, TestRules.TaxYear2025);

        result.UsedTradingAllowance.ShouldBeFalse();
        result.Deduction.ShouldBe(10000);
        result.Profit.ShouldBe(40000);
        result.Loss.ShouldBe(0);
    }

    [Fact]
    public void ExpensesBelowTradingAllowance_DeductsTradingAllowance()
    {
        var result = _calculator.Calculate(3000, 500, TestRules.TaxYear2025);

        result.UsedTradingAllowance.ShouldBeTrue();
        result.Deduction.ShouldBe(1000);
        result.Profit.ShouldBe(2000);
    }

    [Fact]
    public void ExpensesEqualToTradingAllowance_DeductsExpenses()
    {
        var result = _calculator.Calculate(5000, 1000, TestRules.TaxYear2025);

        result.UsedTradingAllowance.ShouldBeFalse();
        result.Profit.ShouldBe(4000);
    }

    [Fact]
    public void IncomeBelowTradingAllowance_ProfitIsZero()
    {
        var result = _calculator.Calculate(800, 0, TestRules.TaxYear2025);

        result.UsedTradingAllowance.ShouldBeTrue();
        result.Deduction.ShouldBe(800);
        result.Profit.ShouldBe(0);
    }

    [Fact]
    public void ExpensesAboveIncome_ReportsLoss()
    {
        var result = _calculator.Calculate(5000, 7000, TestRules.TaxYear2025);

        result.Profit.ShouldBe(0);
        result.Loss.ShouldBe(2000);
    }

    [Fact]
    public void RoundsIncomeDownAndExpensesUp()
    {
        var result = _calculator.Calculate(10000.99m, 2000.01m, TestRules.TaxYear2025);

        result.Income.ShouldBe(10000);
        result.AllowableExpenses.ShouldBe(2001);
        result.Profit.ShouldBe(7999);
    }

    [Fact]
    public void NegativeValues_TreatedAsZero()
    {
        var result = _calculator.Calculate(-100, -50, TestRules.TaxYear2025);

        result.Income.ShouldBe(0);
        result.Profit.ShouldBe(0);
        result.Loss.ShouldBe(0);
    }
}
