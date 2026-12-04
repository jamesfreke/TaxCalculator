using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax.Calculators;

public interface IStudentLoanCalculator
{
    /// <summary>
    /// Undergraduate plans repay at the rate of the plan with the lowest threshold; the postgraduate loan
    /// repays separately. Unearned income is only assessed when it exceeds the unearned income limit.
    /// </summary>
    StudentLoanResult Calculate(IReadOnlyList<StudentLoanPlan> plans, decimal earnedIncome, decimal unearnedIncome, TaxYearRules rules);
}
