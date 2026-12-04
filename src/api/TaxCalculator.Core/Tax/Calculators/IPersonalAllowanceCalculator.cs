using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax.Calculators;

public interface IPersonalAllowanceCalculator
{
    /// <summary>
    /// Tapers the personal allowance by £1 for every £2 of adjusted net income over the threshold, then
    /// sets it against income in stacking order: non-savings, property, savings, dividends.
    /// </summary>
    PersonalAllowanceResult Calculate(IncomeByClass income, decimal grossPensionRelief, TaxYearRules rules);
}
