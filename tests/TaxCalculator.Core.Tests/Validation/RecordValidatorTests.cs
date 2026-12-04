using FluentValidation.TestHelper;
using Microsoft.Extensions.Time.Testing;
using Shouldly;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Validation;

namespace TaxCalculator.Core.Tests.Validation;

public class RecordValidatorTests
{
    private static readonly FakeTimeProvider Clock = new(new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero));
    private static readonly DateOnly Today = new(2026, 12, 4);

    private static readonly InvoiceRequest ValidInvoice =
        new(null, "INV-001", "Website build", Today.AddDays(-10), Today.AddDays(20), Today, 1500.00m, 300.00m);

    private static readonly ExpenseRequest ValidExpense =
        new(4, Today, "Trainline", "Client visit", 84.50m, 100);

    [Fact]
    public void Invoice_Valid_Passes()
    {
        new InvoiceRequestValidator(Clock).TestValidate(ValidInvoice).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(10_000_000.01)]
    [InlineData(10.123)]
    public void Invoice_InvalidAmount_Fails(decimal amount)
    {
        new InvoiceRequestValidator(Clock).TestValidate(ValidInvoice with { Amount = amount, VatAmount = 0 })
            .ShouldHaveValidationErrorFor(x => x.Amount);
    }

    [Fact]
    public void Invoice_BlankNumber_Fails()
    {
        new InvoiceRequestValidator(Clock).TestValidate(ValidInvoice with { InvoiceNumber = "" })
            .ShouldHaveValidationErrorFor(x => x.InvoiceNumber);
    }

    [Fact]
    public void Invoice_MissingDate_Fails()
    {
        new InvoiceRequestValidator(Clock).TestValidate(ValidInvoice with { InvoiceDate = default, DueDate = null })
            .ShouldHaveValidationErrorFor(x => x.InvoiceDate);
    }

    [Fact]
    public void Invoice_PaidInFuture_Fails()
    {
        new InvoiceRequestValidator(Clock).TestValidate(ValidInvoice with { PaidDate = Today.AddDays(1) })
            .ShouldHaveValidationErrorFor(x => x.PaidDate);
    }

    [Fact]
    public void Invoice_DueBeforeInvoiceDate_Fails()
    {
        new InvoiceRequestValidator(Clock).TestValidate(ValidInvoice with { DueDate = ValidInvoice.InvoiceDate.AddDays(-1) })
            .ShouldHaveValidationErrorFor(x => x.DueDate);
    }

    [Fact]
    public void Invoice_VatAboveAmount_Fails()
    {
        new InvoiceRequestValidator(Clock).TestValidate(ValidInvoice with { VatAmount = 1500.01m })
            .ShouldHaveValidationErrorFor(x => x.VatAmount);
    }

    [Fact]
    public void Invoice_InvalidAmount_DoesNotAlsoFlagVat()
    {
        new InvoiceRequestValidator(Clock).TestValidate(ValidInvoice with { Amount = -5, VatAmount = 0 })
            .ShouldNotHaveValidationErrorFor(x => x.VatAmount);
    }

    [Fact]
    public void Invoice_UnpaidWithNoDueDate_Passes()
    {
        new InvoiceRequestValidator(Clock).TestValidate(ValidInvoice with { PaidDate = null, DueDate = null })
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void InvoiceQuery_Defaults_Pass()
    {
        new InvoiceQueryValidator().TestValidate(new InvoiceQuery()).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void InvoiceQuery_UnknownSort_Fails()
    {
        new InvoiceQueryValidator().TestValidate(new InvoiceQuery { SortBy = "InvoiceId; DROP TABLE dbo.Invoices" })
            .ShouldHaveValidationErrorFor(x => x.SortBy);
    }

    [Fact]
    public void InvoiceQuery_ToBeforeFrom_Fails()
    {
        new InvoiceQueryValidator().TestValidate(new InvoiceQuery { From = Today, To = Today.AddDays(-1) })
            .ShouldHaveValidationErrorFor(x => x.To);
    }

    [Theory]
    [InlineData(0, 25)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void InvoiceQuery_InvalidPaging_Fails(int page, int pageSize)
    {
        new InvoiceQueryValidator().TestValidate(new InvoiceQuery { Page = page, PageSize = pageSize }).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Expense_Valid_Passes()
    {
        new ExpenseRequestValidator(Clock).TestValidate(ValidExpense).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Expense_FutureDate_Fails()
    {
        new ExpenseRequestValidator(Clock).TestValidate(ValidExpense with { ExpenseDate = Today.AddDays(1) })
            .ShouldHaveValidationErrorFor(x => x.ExpenseDate);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(100.01)]
    [InlineData(33.333)]
    public void Expense_InvalidBusinessUse_Fails(decimal percent)
    {
        new ExpenseRequestValidator(Clock).TestValidate(ValidExpense with { BusinessUsePercent = percent })
            .ShouldHaveValidationErrorFor(x => x.BusinessUsePercent);
    }

    [Fact]
    public void Expense_NoCategory_Fails()
    {
        new ExpenseRequestValidator(Clock).TestValidate(ValidExpense with { ExpenseCategoryId = 0 })
            .ShouldHaveValidationErrorFor(x => x.ExpenseCategoryId);
    }

    [Fact]
    public void ExpenseQuery_UnknownSort_Fails()
    {
        new ExpenseQueryValidator().TestValidate(new ExpenseQuery { SortBy = "nope" }).ShouldHaveValidationErrorFor(x => x.SortBy);
    }

    [Fact]
    public void Client_InvalidEmail_Fails()
    {
        new ClientRequestValidator().TestValidate(new ClientRequest("Acme", "acme")).ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void Client_NoEmail_Passes()
    {
        new ClientRequestValidator().TestValidate(new ClientRequest("Acme", null)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void OtherIncome_EmploymentWithDeductions_Passes()
    {
        new OtherIncomeRequestValidator()
            .TestValidate(new OtherIncomeRequest(2026, OtherIncomeType.Employment, "Acme Ltd", 30000, 3486, 137))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void OtherIncome_TaxDeductedOnDividends_Fails()
    {
        new OtherIncomeRequestValidator()
            .TestValidate(new OtherIncomeRequest(2026, OtherIncomeType.Dividends, null, 5000, 100, 0))
            .ShouldHaveValidationErrorFor(x => x.TaxDeducted);
    }

    [Fact]
    public void OtherIncome_StudentLoanOnPension_Fails()
    {
        new OtherIncomeRequestValidator()
            .TestValidate(new OtherIncomeRequest(2026, OtherIncomeType.PensionIncome, null, 5000, 0, 50))
            .ShouldHaveValidationErrorFor(x => x.StudentLoanDeducted);
    }

    [Fact]
    public void OtherIncome_TaxAboveGross_Fails()
    {
        new OtherIncomeRequestValidator()
            .TestValidate(new OtherIncomeRequest(2026, OtherIncomeType.Employment, null, 1000, 1001, 0))
            .ShouldHaveValidationErrorFor(x => x.TaxDeducted);
    }

    [Fact]
    public void OtherIncome_UnknownType_Fails()
    {
        new OtherIncomeRequestValidator()
            .TestValidate(new OtherIncomeRequest(2026, (OtherIncomeType)42, null, 1000, 0, 0))
            .ShouldHaveValidationErrorFor(x => x.Type);
    }

    [Fact]
    public void Pension_ZeroAmount_Fails()
    {
        new PensionContributionRequestValidator()
            .TestValidate(new PensionContributionRequest(2026, "Vanguard", 0))
            .ShouldHaveValidationErrorFor(x => x.NetAmountPaid);
    }
}
