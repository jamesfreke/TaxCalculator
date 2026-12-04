using FluentValidation.TestHelper;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Validation;

namespace TaxCalculator.Core.Tests.Validation;

public class CalculationValidatorTests
{
    private static readonly EstimateRequest ValidEstimate = new(
        2026, TaxRegion.RestOfUk, 50000, 10000,
        [new EstimateOtherIncome(OtherIncomeType.SavingsInterest, 500, 0, 0)],
        1000, [StudentLoanPlan.Plan2]);

    [Fact]
    public void Estimate_Valid_Passes()
    {
        new EstimateRequestValidator().TestValidate(ValidEstimate).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Estimate_NegativeIncome_Fails()
    {
        new EstimateRequestValidator().TestValidate(ValidEstimate with { TradingIncome = -1 })
            .ShouldHaveValidationErrorFor(x => x.TradingIncome);
    }

    [Fact]
    public void Estimate_MissingTaxYear_Fails()
    {
        new EstimateRequestValidator().TestValidate(ValidEstimate with { TaxYearId = 0 })
            .ShouldHaveValidationErrorFor(x => x.TaxYearId);
    }

    [Fact]
    public void Estimate_InvalidOtherIncomeItem_ReportsItsIndex()
    {
        var request = ValidEstimate with
        {
            OtherIncome = [new EstimateOtherIncome(OtherIncomeType.Property, 1000, 200, 0)]
        };

        new EstimateRequestValidator().TestValidate(request).ShouldHaveValidationErrorFor("OtherIncome[0].TaxDeducted");
    }

    [Fact]
    public void Estimate_TooManyOtherIncomeItems_Fails()
    {
        var request = ValidEstimate with
        {
            OtherIncome = Enumerable.Repeat(new EstimateOtherIncome(OtherIncomeType.Other, 1, 0, 0), 51).ToList()
        };

        new EstimateRequestValidator().TestValidate(request).ShouldHaveValidationErrorFor(x => x.OtherIncome);
    }

    [Fact]
    public void Calculate_RequiresTaxYear()
    {
        new CalculateRequestValidator().TestValidate(new CalculateRequest(0)).ShouldHaveValidationErrorFor(x => x.TaxYearId);
    }
}
