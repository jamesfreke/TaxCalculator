namespace TaxCalculator.Core.Domain;

/// <summary>Which income tax regime applies to non-savings income.</summary>
public enum TaxRegion
{
    /// <summary>England, Wales or Northern Ireland.</summary>
    RestOfUk = 1,
    Scotland = 2
}

/// <summary>
/// How income is taxed. Income is stacked in this order: non-savings first, dividends last.
/// </summary>
public enum IncomeClass
{
    NonSavings = 1,
    Property = 2,
    Savings = 3,
    Dividends = 4
}

/// <summary>Kinds of income other than self-employment. Values match dbo.OtherIncomeTypes.</summary>
public enum OtherIncomeType : byte
{
    Employment = 1,
    Property = 2,
    SavingsInterest = 3,
    Dividends = 4,
    PensionIncome = 5,
    Other = 6
}

/// <summary>Values match dbo.StudentLoanPlans.</summary>
public enum StudentLoanPlan : byte
{
    Plan1 = 1,
    Plan2 = 2,
    Plan4 = 4,
    Plan5 = 5,
    Postgraduate = 9
}
