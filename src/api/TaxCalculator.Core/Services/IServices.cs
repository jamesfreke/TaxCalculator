using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;

namespace TaxCalculator.Core.Services;

// Request shape and format are validated by FluentValidation before these are called. The services enforce
// rules that need data: ownership, uniqueness and references to other records.

public interface IAuthService
{
    Task<Result<AuthResult>> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<Result<AuthResult>> LoginAsync(LoginRequest request, CancellationToken ct = default);
    /// <summary>Rotates the refresh token. Reusing a revoked token revokes every session for that user.</summary>
    Task<Result<AuthResult>> RefreshAsync(string? refreshToken, CancellationToken ct = default);
    Task LogoutAsync(string? refreshToken, CancellationToken ct = default);
}

public interface IProfileService
{
    Task<Result<ProfileResponse>> GetAsync(int userId, CancellationToken ct = default);
    Task<Result<ProfileResponse>> UpdateAsync(int userId, UpdateProfileRequest request, CancellationToken ct = default);
}

public interface IClientService
{
    Task<IReadOnlyList<ClientResponse>> ListAsync(int userId, CancellationToken ct = default);
    Task<Result<ClientResponse>> CreateAsync(int userId, ClientRequest request, CancellationToken ct = default);
    Task<Result<ClientResponse>> UpdateAsync(int userId, int clientId, ClientRequest request, CancellationToken ct = default);
    Task<Result> DeleteAsync(int userId, int clientId, CancellationToken ct = default);
}

public interface IInvoiceService
{
    Task<PagedResult<InvoiceResponse>> ListAsync(int userId, InvoiceQuery query, CancellationToken ct = default);
    Task<Result<InvoiceResponse>> GetAsync(int userId, int invoiceId, CancellationToken ct = default);
    Task<Result<InvoiceResponse>> CreateAsync(int userId, InvoiceRequest request, CancellationToken ct = default);
    Task<Result<InvoiceResponse>> UpdateAsync(int userId, int invoiceId, InvoiceRequest request, CancellationToken ct = default);
    Task<Result> DeleteAsync(int userId, int invoiceId, CancellationToken ct = default);
}

public interface IExpenseService
{
    Task<PagedResult<ExpenseResponse>> ListAsync(int userId, ExpenseQuery query, CancellationToken ct = default);
    Task<Result<ExpenseResponse>> GetAsync(int userId, int expenseId, CancellationToken ct = default);
    Task<Result<ExpenseResponse>> CreateAsync(int userId, ExpenseRequest request, CancellationToken ct = default);
    Task<Result<ExpenseResponse>> UpdateAsync(int userId, int expenseId, ExpenseRequest request, CancellationToken ct = default);
    Task<Result> DeleteAsync(int userId, int expenseId, CancellationToken ct = default);
}

public interface IOtherIncomeService
{
    Task<Result<IReadOnlyList<OtherIncomeResponse>>> ListAsync(int userId, short taxYearId, CancellationToken ct = default);
    Task<Result<OtherIncomeResponse>> CreateAsync(int userId, OtherIncomeRequest request, CancellationToken ct = default);
    Task<Result<OtherIncomeResponse>> UpdateAsync(int userId, int otherIncomeId, OtherIncomeRequest request, CancellationToken ct = default);
    Task<Result> DeleteAsync(int userId, int otherIncomeId, CancellationToken ct = default);
}

public interface IPensionContributionService
{
    Task<Result<IReadOnlyList<PensionContributionResponse>>> ListAsync(int userId, short taxYearId, CancellationToken ct = default);
    Task<Result<PensionContributionResponse>> CreateAsync(int userId, PensionContributionRequest request, CancellationToken ct = default);
    Task<Result<PensionContributionResponse>> UpdateAsync(int userId, int pensionContributionId, PensionContributionRequest request, CancellationToken ct = default);
    Task<Result> DeleteAsync(int userId, int pensionContributionId, CancellationToken ct = default);
}

public interface ITaxCalculationService
{
    Task<Result<TaxCalculationResponse>> EstimateAsync(EstimateRequest request, CancellationToken ct = default);
    Task<Result<TaxCalculationResponse>> CalculateAsync(int userId, CalculateRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<TaxCalculationSummary>> ListAsync(int userId, short? taxYearId, CancellationToken ct = default);
    Task<Result<TaxCalculationResponse>> GetAsync(int userId, int taxCalculationId, CancellationToken ct = default);
}

public interface IReferenceDataService
{
    Task<IReadOnlyList<TaxYear>> GetTaxYearsAsync(CancellationToken ct = default);
    /// <summary>The tax year containing today, or the latest configured year if today is outside them all.</summary>
    Task<TaxYear?> GetCurrentTaxYearAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ExpenseCategory>> GetExpenseCategoriesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<OtherIncomeTypeInfo>> GetOtherIncomeTypesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<StudentLoanPlanInfo>> GetStudentLoanPlansAsync(CancellationToken ct = default);
}
