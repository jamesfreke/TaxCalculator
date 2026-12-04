using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax.Calculators;

public sealed class PensionReliefCalculator : IPensionReliefCalculator
{
    public PensionReliefResult Calculate(decimal netPaid, decimal relevantEarnings, TaxYearRules rules)
    {
        if (netPaid <= 0)
        {
            return PensionReliefResult.None;
        }

        var gross = Money.TaxPence(netPaid / (1 - rules.PensionReliefAtSourceRate));
        var cap = Math.Max(rules.PensionMinimumReliefAmount, Math.Max(0, relevantEarnings));
        var relievable = Math.Min(gross, cap);
        var warnings = new List<TaxWarning>();

        if (gross > cap)
        {
            warnings.Add(new TaxWarning(
                TaxWarningCodes.PensionReliefCapped,
                $"Gross pension contributions of {Money.Format(gross)} exceed the {Money.Format(cap)} you can get tax relief on. " +
                "Only the capped amount has been used, and your provider may need to return the excess relief."));
        }

        if (gross > rules.PensionAnnualAllowance)
        {
            warnings.Add(new TaxWarning(
                TaxWarningCodes.PensionAnnualAllowanceExceeded,
                $"Gross contributions exceed the {Money.Format(rules.PensionAnnualAllowance)} annual allowance. " +
                "An annual allowance charge may apply; it is not included in this calculation."));
        }

        return new PensionReliefResult(netPaid, gross, relievable, warnings);
    }
}
