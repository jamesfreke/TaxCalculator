namespace TaxCalculator.Core.Domain;

public static class OtherIncomeTypeExtensions
{
    public static IncomeClass GetIncomeClass(this OtherIncomeType type) => type switch
    {
        OtherIncomeType.Property => IncomeClass.Property,
        OtherIncomeType.SavingsInterest => IncomeClass.Savings,
        OtherIncomeType.Dividends => IncomeClass.Dividends,
        _ => IncomeClass.NonSavings
    };

    /// <summary>Income that can have income tax deducted before it is paid (P60, P45, pension statements).</summary>
    public static bool AllowsTaxDeducted(this OtherIncomeType type) =>
        type is OtherIncomeType.Employment or OtherIncomeType.PensionIncome or OtherIncomeType.Other;

    /// <summary>Only employers deduct student loan repayments through PAYE.</summary>
    public static bool AllowsStudentLoanDeducted(this OtherIncomeType type) =>
        type is OtherIncomeType.Employment;

    /// <summary>
    /// Earned income counts towards pension relief limits and is always assessed for student loan;
    /// everything else is unearned and only assessed for student loan above a limit.
    /// </summary>
    public static bool IsEarned(this OtherIncomeType type) =>
        type is OtherIncomeType.Employment;
}
