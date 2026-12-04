using FluentValidation;
using TaxCalculator.Core.Contracts;

namespace TaxCalculator.Core.Validation;

public sealed class EstimateOtherIncomeValidator : AbstractValidator<EstimateOtherIncome>
{
    public EstimateOtherIncomeValidator()
    {
        OtherIncomeRules.Apply(this, x => x.Type, x => x.GrossAmount, x => x.TaxDeducted, x => x.StudentLoanDeducted);
    }
}

public sealed class EstimateRequestValidator : AbstractValidator<EstimateRequest>
{
    public const int MaxOtherIncomeItems = 50;

    public EstimateRequestValidator()
    {
        RuleFor(x => x.TaxYearId).GreaterThan((short)0);
        RuleFor(x => x.Region).ValidTaxRegion();
        RuleFor(x => x.TradingIncome).MoneyAmount();
        RuleFor(x => x.AllowableExpenses).MoneyAmount();
        RuleFor(x => x.PensionContributionsNet).MoneyAmount();
        RuleFor(x => x.StudentLoanPlans).ValidStudentLoanPlans();
        RuleFor(x => x.OtherIncome)
            .Must(items => items is null || items.Count <= MaxOtherIncomeItems)
            .WithMessage($"No more than {MaxOtherIncomeItems} other income entries.");
        RuleForEach(x => x.OtherIncome).SetValidator(new EstimateOtherIncomeValidator());
    }
}

public sealed class CalculateRequestValidator : AbstractValidator<CalculateRequest>
{
    public CalculateRequestValidator()
    {
        RuleFor(x => x.TaxYearId).GreaterThan((short)0);
    }
}
