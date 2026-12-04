using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax.Calculators;

public interface IPensionReliefCalculator
{
    /// <summary>
    /// Grosses up relief-at-source contributions and caps relief at the greater of relevant UK earnings
    /// and the minimum relief amount (£3,600).
    /// </summary>
    PensionReliefResult Calculate(decimal netPaid, decimal relevantEarnings, TaxYearRules rules);
}
