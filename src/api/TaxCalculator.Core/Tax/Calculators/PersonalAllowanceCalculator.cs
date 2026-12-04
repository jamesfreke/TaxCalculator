using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax.Calculators;

public sealed class PersonalAllowanceCalculator : IPersonalAllowanceCalculator
{
    public PersonalAllowanceResult Calculate(IncomeByClass income, decimal grossPensionRelief, TaxYearRules rules)
    {
        var adjustedNetIncome = Math.Max(0, income.Total - grossPensionRelief);
        var reduction = adjustedNetIncome > rules.PersonalAllowanceTaperThreshold
            ? Math.Floor((adjustedNetIncome - rules.PersonalAllowanceTaperThreshold) / 2)
            : 0;
        var allowance = Math.Max(0, rules.PersonalAllowance - reduction);

        var remaining = allowance;
        decimal Apply(decimal amount)
        {
            var used = Math.Min(remaining, amount);
            remaining -= used;
            return amount - used;
        }

        var taxable = new IncomeByClass(
            NonSavings: Apply(income.NonSavings),
            Property: Apply(income.Property),
            Savings: Apply(income.Savings),
            Dividends: Apply(income.Dividends));

        return new PersonalAllowanceResult(adjustedNetIncome, allowance, taxable);
    }
}
