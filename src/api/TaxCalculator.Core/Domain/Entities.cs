namespace TaxCalculator.Core.Domain;

// Persisted records as the repositories read and write them. Services map these to response contracts.

public sealed record User(
    int UserId,
    string Email,
    string PasswordHash,
    string FirstName,
    string LastName,
    TaxRegion TaxRegion,
    IReadOnlyList<StudentLoanPlan> StudentLoanPlans);

public sealed record RefreshToken(int RefreshTokenId, int UserId, DateTime ExpiresAt, DateTime? RevokedAt);

public sealed record Client(int ClientId, int UserId, string Name, string? Email);

public sealed record Invoice(
    int InvoiceId,
    int UserId,
    int? ClientId,
    string? ClientName,
    string InvoiceNumber,
    string? Description,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    DateOnly? PaidDate,
    decimal Amount,
    decimal VatAmount);

public sealed record Expense(
    int ExpenseId,
    int UserId,
    int ExpenseCategoryId,
    string CategoryName,
    bool IsAllowable,
    DateOnly ExpenseDate,
    string? Supplier,
    string? Description,
    decimal Amount,
    decimal BusinessUsePercent,
    decimal AllowableAmount);

public sealed record OtherIncome(
    int OtherIncomeId,
    int UserId,
    short TaxYearId,
    OtherIncomeType Type,
    string? Description,
    decimal GrossAmount,
    decimal TaxDeducted,
    decimal StudentLoanDeducted);

public sealed record PensionContribution(
    int PensionContributionId,
    int UserId,
    short TaxYearId,
    string? ProviderName,
    decimal NetAmountPaid);

public sealed record TaxYear(short TaxYearId, string Label, DateOnly StartDate, DateOnly EndDate);

public sealed record ExpenseCategory(int ExpenseCategoryId, string Code, string Name, string? Description, bool IsAllowable);

public sealed record OtherIncomeTypeInfo(OtherIncomeType Type, string Name, bool AllowsTaxDeducted, bool AllowsStudentLoanDeducted);

public sealed record StudentLoanPlanInfo(StudentLoanPlan Plan, string Name, bool IsPostgraduate);
