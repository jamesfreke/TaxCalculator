using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax.Calculators;

public interface ITradingProfitCalculator
{
    /// <summary>
    /// Profit from self-employment. Deducts whichever is larger of the allowable expenses or the
    /// trading allowance; they cannot be combined.
    /// </summary>
    TradingProfitResult Calculate(decimal income, decimal allowableExpenses, TaxYearRules rules);
}
