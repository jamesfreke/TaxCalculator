using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax.Calculators;

public sealed class StudentLoanCalculator : IStudentLoanCalculator
{
    public StudentLoanResult Calculate(IReadOnlyList<StudentLoanPlan> plans, decimal earnedIncome, decimal unearnedIncome, TaxYearRules rules)
    {
        if (plans.Count == 0)
        {
            return StudentLoanResult.None;
        }

        var income = Math.Max(0, earnedIncome)
            + (unearnedIncome > rules.StudentLoanUnearnedIncomeLimit ? unearnedIncome : 0);
        var lines = new List<TaxLine>();
        var warnings = new List<TaxWarning>();

        var thresholds = new List<StudentLoanThreshold>();
        foreach (var plan in plans.Distinct())
        {
            if (rules.FindStudentLoanThreshold(plan) is { } threshold)
            {
                thresholds.Add(threshold);
            }
            else
            {
                warnings.Add(new TaxWarning(
                    TaxWarningCodes.StudentLoanPlanNotApplicable,
                    $"{PlanName(plan)} repayments do not apply in {rules.Label}."));
            }
        }

        var undergraduate = thresholds
            .Where(t => t.Plan != StudentLoanPlan.Postgraduate)
            .MinBy(t => t.AnnualThreshold);
        if (undergraduate is not null)
        {
            AddRepayment(undergraduate);
        }

        if (thresholds.FirstOrDefault(t => t.Plan == StudentLoanPlan.Postgraduate) is { } postgraduate)
        {
            AddRepayment(postgraduate);
        }

        return new StudentLoanResult(income, lines.Sum(l => l.Tax), lines, warnings);

        void AddRepayment(StudentLoanThreshold threshold)
        {
            var above = income - threshold.AnnualThreshold;
            if (above > 0)
            {
                lines.Add(new TaxLine(TaxLineType.StudentLoan, PlanName(threshold.Plan), above, threshold.Rate,
                    Math.Floor(above * threshold.Rate)));
            }
        }
    }

    private static string PlanName(StudentLoanPlan plan) => plan switch
    {
        StudentLoanPlan.Postgraduate => "Postgraduate loan",
        _ => $"Plan {(byte)plan}"
    };
}
