using FluentValidation;
using TaxCalculator.Core.Common;
using TaxCalculator.Core.Domain;

namespace TaxCalculator.Core.Validation;

public static class ValidationRules
{
    public const decimal MaxAmount = 10_000_000m;
    public static readonly DateOnly EarliestDate = new(2000, 1, 1);

    public static bool HasAtMostTwoDecimalPlaces(decimal value) => decimal.Round(value, 2) == value;

    /// <summary>Non-negative, at most £10m, whole pence.</summary>
    public static IRuleBuilderOptions<T, decimal> MoneyAmount<T>(this IRuleBuilder<T, decimal> rule) =>
        rule
            .GreaterThanOrEqualTo(0)
            .LessThanOrEqualTo(MaxAmount)
            .Must(HasAtMostTwoDecimalPlaces).WithMessage("'{PropertyName}' must have no more than 2 decimal places.");

    public static IRuleBuilderOptions<T, DateOnly> RequiredDate<T>(this IRuleBuilder<T, DateOnly> rule) =>
        rule
            .NotEqual(default(DateOnly)).WithMessage("'{PropertyName}' is required.")
            .GreaterThanOrEqualTo(EarliestDate).WithMessage("'{PropertyName}' must be on or after 1 January 2000.");

    public static IRuleBuilderOptions<T, DateOnly> NotInFuture<T>(this IRuleBuilder<T, DateOnly> rule, TimeProvider timeProvider) =>
        rule.Must(date => date <= UkClock.Today(timeProvider)).WithMessage("'{PropertyName}' cannot be in the future.");

    public static IRuleBuilderOptions<T, IReadOnlyList<StudentLoanPlan>?> ValidStudentLoanPlans<T>(
        this IRuleBuilder<T, IReadOnlyList<StudentLoanPlan>?> rule) =>
        rule
            .Must(plans => plans is null || plans.All(Enum.IsDefined)).WithMessage("Unknown student loan plan.")
            .Must(plans => plans is null || plans.Distinct().Count() == plans.Count).WithMessage("Each student loan plan can only be selected once.");

    public static IRuleBuilderOptions<T, TaxRegion> ValidTaxRegion<T>(this IRuleBuilder<T, TaxRegion> rule) =>
        rule.IsInEnum().WithMessage("Select whether you pay tax in Scotland or elsewhere in the UK.");

    public static IRuleBuilderOptions<T, string> OneOf<T>(this IRuleBuilder<T, string> rule, IReadOnlyList<string> allowed) =>
        rule.Must(value => allowed.Contains(value)).WithMessage($"'{{PropertyName}}' must be one of: {string.Join(", ", allowed)}.");
}
