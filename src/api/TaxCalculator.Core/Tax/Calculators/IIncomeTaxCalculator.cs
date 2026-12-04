using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax.Calculators;

public interface IIncomeTaxCalculator
{
    /// <summary>
    /// Taxes each class of taxable income in stacking order. Non-savings and property income use the
    /// region's bands; savings and dividends always use the UK bands, Scottish taxpayers included.
    /// </summary>
    IncomeTaxResult Calculate(IncomeByClass taxableIncome, TaxRegion region, decimal bandExtension, TaxYearRules rules);
}
