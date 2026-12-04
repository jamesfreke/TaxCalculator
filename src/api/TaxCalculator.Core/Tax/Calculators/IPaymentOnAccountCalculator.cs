using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax.Calculators;

public interface IPaymentOnAccountCalculator
{
    /// <summary>
    /// Two payments on account, each half of the year's income tax and Class 4 after deductions at source,
    /// unless that amount is £1,000 or less or more than 80% of it was deducted at source.
    /// Student loan and Class 2 are excluded.
    /// </summary>
    PaymentOnAccountResult Calculate(decimal incomeTaxAndClass4, decimal taxDeductedAtSource, TaxYearRules rules);
}
