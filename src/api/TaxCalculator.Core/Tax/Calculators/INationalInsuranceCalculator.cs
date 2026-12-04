using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax.Calculators;

public interface INationalInsuranceCalculator
{
    /// <summary>
    /// Class 4 on trading profit (UK-wide rates). Class 2 is no longer compulsory; when profit is below the
    /// small profits threshold the voluntary amount is reported for information only.
    /// </summary>
    NationalInsuranceResult Calculate(decimal tradingProfit, TaxYearRules rules);
}
