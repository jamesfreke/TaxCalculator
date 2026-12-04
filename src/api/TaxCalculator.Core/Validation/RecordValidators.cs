using System.Linq.Expressions;
using FluentValidation;
using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;

namespace TaxCalculator.Core.Validation;

public sealed class ClientRequestValidator : AbstractValidator<ClientRequest>
{
    public ClientRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(256).When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}

public sealed class InvoiceRequestValidator : AbstractValidator<InvoiceRequest>
{
    public InvoiceRequestValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.ClientId).GreaterThan(0).When(x => x.ClientId.HasValue);
        RuleFor(x => x.InvoiceNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.InvoiceDate).RequiredDate()
            .Must(date => date <= UkClock.Today(timeProvider).AddYears(1))
            .WithMessage("'Invoice Date' cannot be more than a year in the future.");
        RuleFor(x => x.DueDate!.Value)
            .GreaterThanOrEqualTo(x => x.InvoiceDate).WithMessage("'Due Date' cannot be before the invoice date.")
            .OverridePropertyName(nameof(InvoiceRequest.DueDate))
            .When(x => x.DueDate.HasValue);
        RuleFor(x => x.PaidDate!.Value)
            .RequiredDate()
            .NotInFuture(timeProvider)
            .OverridePropertyName(nameof(InvoiceRequest.PaidDate))
            .When(x => x.PaidDate.HasValue);
        RuleFor(x => x.Amount).MoneyAmount().GreaterThan(0);
        RuleFor(x => x.VatAmount).MoneyAmount();
        RuleFor(x => x.VatAmount)
            .LessThanOrEqualTo(x => x.Amount).WithMessage("'Vat Amount' cannot be more than the invoice amount.")
            .When(x => x.Amount > 0);
    }
}

public sealed class InvoiceQueryValidator : AbstractValidator<InvoiceQuery>
{
    public InvoiceQueryValidator()
    {
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From)
            .When(x => x.From.HasValue && x.To.HasValue).WithMessage("'To' must be on or after 'From'.");
        RuleFor(x => x.ClientId).GreaterThan(0).When(x => x.ClientId.HasValue);
        RuleFor(x => x.SortBy).OneOf(InvoiceSortFields.All);
        RuleFor(x => x.SortDirection).OneOf(SortDirections.All);
        RuleFor(x => x.Page).InclusiveBetween(1, 10_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

public sealed class ExpenseRequestValidator : AbstractValidator<ExpenseRequest>
{
    public ExpenseRequestValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.ExpenseCategoryId).GreaterThan(0).WithMessage("Select a category.");
        RuleFor(x => x.ExpenseDate).RequiredDate().NotInFuture(timeProvider);
        RuleFor(x => x.Supplier).MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.Amount).MoneyAmount().GreaterThan(0);
        RuleFor(x => x.BusinessUsePercent).InclusiveBetween(0, 100)
            .Must(ValidationRules.HasAtMostTwoDecimalPlaces).WithMessage("'Business Use Percent' must have no more than 2 decimal places.");
    }
}

public sealed class ExpenseQueryValidator : AbstractValidator<ExpenseQuery>
{
    public ExpenseQueryValidator()
    {
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From)
            .When(x => x.From.HasValue && x.To.HasValue).WithMessage("'To' must be on or after 'From'.");
        RuleFor(x => x.CategoryId).GreaterThan(0).When(x => x.CategoryId.HasValue);
        RuleFor(x => x.SortBy).OneOf(ExpenseSortFields.All);
        RuleFor(x => x.SortDirection).OneOf(SortDirections.All);
        RuleFor(x => x.Page).InclusiveBetween(1, 10_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

/// <summary>Rules shared by stored other income and the anonymous estimator's other income.</summary>
internal static class OtherIncomeRules
{
    public static void Apply<T>(AbstractValidator<T> validator,
        Expression<Func<T, OtherIncomeType>> typeExpression,
        Expression<Func<T, decimal>> gross,
        Expression<Func<T, decimal>> taxDeducted,
        Expression<Func<T, decimal>> studentLoanDeducted)
    {
        var type = typeExpression.Compile();
        var grossValue = gross.Compile();

        validator.RuleFor(typeExpression).IsInEnum();
        validator.RuleFor(gross).MoneyAmount();
        validator.RuleFor(taxDeducted).MoneyAmount()
            .Must((item, value) => grossValue(item) < 0 || value <= grossValue(item)).WithMessage("Tax deducted cannot be more than the gross amount.")
            .Must((item, value) => value == 0 || type(item).AllowsTaxDeducted())
            .WithMessage("Tax deducted only applies to employment, pension or other income.");
        validator.RuleFor(studentLoanDeducted).MoneyAmount()
            .Must((item, value) => grossValue(item) < 0 || value <= grossValue(item)).WithMessage("Student loan deducted cannot be more than the gross amount.")
            .Must((item, value) => value == 0 || type(item).AllowsStudentLoanDeducted())
            .WithMessage("Student loan deducted only applies to employment income.");
    }
}

public sealed class OtherIncomeRequestValidator : AbstractValidator<OtherIncomeRequest>
{
    public OtherIncomeRequestValidator()
    {
        RuleFor(x => x.TaxYearId).GreaterThan((short)0);
        RuleFor(x => x.Description).MaximumLength(200);
        OtherIncomeRules.Apply(this, x => x.Type, x => x.GrossAmount, x => x.TaxDeducted, x => x.StudentLoanDeducted);
    }
}

public sealed class PensionContributionRequestValidator : AbstractValidator<PensionContributionRequest>
{
    public PensionContributionRequestValidator()
    {
        RuleFor(x => x.TaxYearId).GreaterThan((short)0);
        RuleFor(x => x.ProviderName).MaximumLength(200);
        RuleFor(x => x.NetAmountPaid).MoneyAmount().GreaterThan(0);
    }
}
