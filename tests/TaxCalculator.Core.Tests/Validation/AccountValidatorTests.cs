using FluentValidation.TestHelper;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Validation;

namespace TaxCalculator.Core.Tests.Validation;

public class AccountValidatorTests
{
    private static readonly RegisterRequest ValidRegistration =
        new("jo@example.com", "correct horse battery", "Jo", "Bloggs", TaxRegion.Scotland, [StudentLoanPlan.Plan4]);

    [Fact]
    public void Register_Valid_Passes()
    {
        new RegisterRequestValidator().TestValidate(ValidRegistration).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Register_InvalidEmail_Fails(string email)
    {
        new RegisterRequestValidator().TestValidate(ValidRegistration with { Email = email })
            .ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void Register_ShortPassword_Fails()
    {
        new RegisterRequestValidator().TestValidate(ValidRegistration with { Password = "elevenchars" })
            .ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void Register_MissingRegion_Fails()
    {
        new RegisterRequestValidator().TestValidate(ValidRegistration with { TaxRegion = default })
            .ShouldHaveValidationErrorFor(x => x.TaxRegion);
    }

    [Fact]
    public void Register_BlankNames_Fail()
    {
        var result = new RegisterRequestValidator().TestValidate(ValidRegistration with { FirstName = " ", LastName = "" });

        result.ShouldHaveValidationErrorFor(x => x.FirstName);
        result.ShouldHaveValidationErrorFor(x => x.LastName);
    }

    [Fact]
    public void Register_DuplicatePlan_Fails()
    {
        new RegisterRequestValidator().TestValidate(ValidRegistration with { StudentLoanPlans = [StudentLoanPlan.Plan2, StudentLoanPlan.Plan2] })
            .ShouldHaveValidationErrorFor(x => x.StudentLoanPlans);
    }

    [Fact]
    public void Register_UnknownPlan_Fails()
    {
        new RegisterRequestValidator().TestValidate(ValidRegistration with { StudentLoanPlans = [(StudentLoanPlan)3] })
            .ShouldHaveValidationErrorFor(x => x.StudentLoanPlans);
    }

    [Fact]
    public void Login_RequiresEmailAndPassword()
    {
        var result = new LoginRequestValidator().TestValidate(new LoginRequest("", ""));

        result.ShouldHaveValidationErrorFor(x => x.Email);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void UpdateProfile_InvalidRegion_Fails()
    {
        new UpdateProfileRequestValidator().TestValidate(new UpdateProfileRequest("Jo", "Bloggs", (TaxRegion)9, null))
            .ShouldHaveValidationErrorFor(x => x.TaxRegion);
    }
}
