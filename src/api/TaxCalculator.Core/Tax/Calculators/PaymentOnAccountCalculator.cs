using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax.Calculators;

public sealed class PaymentOnAccountCalculator : IPaymentOnAccountCalculator
{
    public PaymentOnAccountResult Calculate(decimal incomeTaxAndClass4, decimal taxDeductedAtSource, TaxYearRules rules)
    {
        var selfAssessmentLiability = incomeTaxAndClass4 - taxDeductedAtSource;

        if (selfAssessmentLiability <= rules.PaymentOnAccountThreshold)
        {
            return new PaymentOnAccountResult(PaymentOnAccountStatus.BelowThreshold, 0);
        }

        if (taxDeductedAtSource > incomeTaxAndClass4 * rules.PaymentOnAccountAtSourcePercent)
        {
            return new PaymentOnAccountResult(PaymentOnAccountStatus.MostlyTaxedAtSource, 0);
        }

        return new PaymentOnAccountResult(PaymentOnAccountStatus.Required, Money.TaxPence(selfAssessmentLiability / 2));
    }
}
