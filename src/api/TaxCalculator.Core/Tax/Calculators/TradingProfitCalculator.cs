using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax.Calculators;

public sealed class TradingProfitCalculator : ITradingProfitCalculator
{
    public TradingProfitResult Calculate(decimal income, decimal allowableExpenses, TaxYearRules rules)
    {
        var roundedIncome = Money.IncomePounds(Math.Max(0, income));
        var roundedExpenses = Money.ExpensePounds(Math.Max(0, allowableExpenses));
        var tradingAllowance = Math.Min(rules.TradingAllowance, roundedIncome);

        if (tradingAllowance > roundedExpenses)
        {
            return new TradingProfitResult(
                roundedIncome, roundedExpenses, tradingAllowance, UsedTradingAllowance: true,
                Profit: roundedIncome - tradingAllowance, Loss: 0);
        }

        return new TradingProfitResult(
            roundedIncome, roundedExpenses, roundedExpenses, UsedTradingAllowance: false,
            Profit: Math.Max(0, roundedIncome - roundedExpenses),
            Loss: Math.Max(0, roundedExpenses - roundedIncome));
    }
}
