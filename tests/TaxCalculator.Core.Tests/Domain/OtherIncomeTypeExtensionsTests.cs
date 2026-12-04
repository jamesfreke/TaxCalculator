using Shouldly;
using TaxCalculator.Core.Domain;

namespace TaxCalculator.Core.Tests.Domain;

public class OtherIncomeTypeExtensionsTests
{
    [Theory]
    [InlineData(OtherIncomeType.Employment, IncomeClass.NonSavings)]
    [InlineData(OtherIncomeType.PensionIncome, IncomeClass.NonSavings)]
    [InlineData(OtherIncomeType.Other, IncomeClass.NonSavings)]
    [InlineData(OtherIncomeType.Property, IncomeClass.Property)]
    [InlineData(OtherIncomeType.SavingsInterest, IncomeClass.Savings)]
    [InlineData(OtherIncomeType.Dividends, IncomeClass.Dividends)]
    public void GetIncomeClass(OtherIncomeType type, IncomeClass expected)
    {
        type.GetIncomeClass().ShouldBe(expected);
    }

    [Theory]
    [InlineData(OtherIncomeType.Employment, true, true, true)]
    [InlineData(OtherIncomeType.PensionIncome, true, false, false)]
    [InlineData(OtherIncomeType.Other, true, false, false)]
    [InlineData(OtherIncomeType.Property, false, false, false)]
    [InlineData(OtherIncomeType.SavingsInterest, false, false, false)]
    [InlineData(OtherIncomeType.Dividends, false, false, false)]
    public void Flags(OtherIncomeType type, bool taxDeducted, bool studentLoanDeducted, bool earned)
    {
        type.AllowsTaxDeducted().ShouldBe(taxDeducted);
        type.AllowsStudentLoanDeducted().ShouldBe(studentLoanDeducted);
        type.IsEarned().ShouldBe(earned);
    }
}
