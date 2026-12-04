using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax;

/// <summary>
/// Calculates a full Self Assessment liability. Pure: no I/O, so the anonymous estimator and the
/// logged-in calculation share exactly the same logic.
/// </summary>
public interface ITaxCalculationEngine
{
    TaxCalculationResult Calculate(TaxCalculationInput input, TaxYearRules rules);
}
