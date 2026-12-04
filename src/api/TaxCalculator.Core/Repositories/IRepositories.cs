using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Repositories;

// Every user-owned query takes the userId and filters on it, so one user can never read or change
// another user's records. Soft-deleted rows are never returned.

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int userId, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
    Task<int> CreateAsync(User user, CancellationToken ct = default);
    Task UpdateProfileAsync(int userId, UpdateProfileRequest profile, CancellationToken ct = default);
    Task UpdatePasswordHashAsync(int userId, string passwordHash, CancellationToken ct = default);
    Task RecordLoginAsync(int userId, CancellationToken ct = default);
}

public interface IRefreshTokenRepository
{
    Task CreateAsync(int userId, byte[] tokenHash, DateTime expiresAt, CancellationToken ct = default);
    Task<RefreshToken?> GetByHashAsync(byte[] tokenHash, CancellationToken ct = default);
    Task RevokeAsync(int refreshTokenId, DateTime revokedAt, CancellationToken ct = default);
    Task RevokeAllForUserAsync(int userId, DateTime revokedAt, CancellationToken ct = default);
}

public interface IClientRepository
{
    Task<IReadOnlyList<Client>> ListAsync(int userId, CancellationToken ct = default);
    Task<Client?> GetAsync(int userId, int clientId, CancellationToken ct = default);
    Task<bool> NameExistsAsync(int userId, string name, int? excludeClientId, CancellationToken ct = default);
    Task<int> CreateAsync(int userId, ClientRequest request, CancellationToken ct = default);
    Task<bool> UpdateAsync(int userId, int clientId, ClientRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(int userId, int clientId, CancellationToken ct = default);
}

public interface IInvoiceRepository
{
    Task<PagedResult<Invoice>> QueryAsync(int userId, InvoiceQuery query, CancellationToken ct = default);
    Task<Invoice?> GetAsync(int userId, int invoiceId, CancellationToken ct = default);
    Task<bool> NumberExistsAsync(int userId, string invoiceNumber, int? excludeInvoiceId, CancellationToken ct = default);
    Task<int> CreateAsync(int userId, InvoiceRequest request, CancellationToken ct = default);
    Task<bool> UpdateAsync(int userId, int invoiceId, InvoiceRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(int userId, int invoiceId, CancellationToken ct = default);
    /// <summary>Cash basis: sum of invoices paid between the dates (inclusive).</summary>
    Task<decimal> GetPaidTotalAsync(int userId, DateOnly from, DateOnly to, CancellationToken ct = default);
}

public interface IExpenseRepository
{
    Task<PagedResult<Expense>> QueryAsync(int userId, ExpenseQuery query, CancellationToken ct = default);
    Task<Expense?> GetAsync(int userId, int expenseId, CancellationToken ct = default);
    Task<int> CreateAsync(int userId, ExpenseRequest request, CancellationToken ct = default);
    Task<bool> UpdateAsync(int userId, int expenseId, ExpenseRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(int userId, int expenseId, CancellationToken ct = default);
    /// <summary>Sum of the business-use portion of expenses in allowable categories between the dates (inclusive).</summary>
    Task<decimal> GetAllowableTotalAsync(int userId, DateOnly from, DateOnly to, CancellationToken ct = default);
}

public interface IOtherIncomeRepository
{
    Task<IReadOnlyList<OtherIncome>> ListAsync(int userId, short taxYearId, CancellationToken ct = default);
    Task<OtherIncome?> GetAsync(int userId, int otherIncomeId, CancellationToken ct = default);
    Task<int> CreateAsync(int userId, OtherIncomeRequest request, CancellationToken ct = default);
    Task<bool> UpdateAsync(int userId, int otherIncomeId, OtherIncomeRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(int userId, int otherIncomeId, CancellationToken ct = default);
}

public interface IPensionContributionRepository
{
    Task<IReadOnlyList<PensionContribution>> ListAsync(int userId, short taxYearId, CancellationToken ct = default);
    Task<PensionContribution?> GetAsync(int userId, int pensionContributionId, CancellationToken ct = default);
    Task<int> CreateAsync(int userId, PensionContributionRequest request, CancellationToken ct = default);
    Task<bool> UpdateAsync(int userId, int pensionContributionId, PensionContributionRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(int userId, int pensionContributionId, CancellationToken ct = default);
}

public interface IReferenceDataRepository
{
    Task<IReadOnlyList<TaxYear>> GetTaxYearsAsync(CancellationToken ct = default);
    Task<TaxYear?> GetTaxYearAsync(short taxYearId, CancellationToken ct = default);
    Task<IReadOnlyList<ExpenseCategory>> GetExpenseCategoriesAsync(CancellationToken ct = default);
    Task<bool> ExpenseCategoryExistsAsync(int expenseCategoryId, CancellationToken ct = default);
    Task<IReadOnlyList<OtherIncomeTypeInfo>> GetOtherIncomeTypesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<StudentLoanPlanInfo>> GetStudentLoanPlansAsync(CancellationToken ct = default);
}

public interface ITaxRulesRepository
{
    Task<TaxYearRules?> GetAsync(short taxYearId, CancellationToken ct = default);
}

public interface ITaxCalculationRepository
{
    Task<int> SaveAsync(int userId, TaxCalculationResponse calculation, DateTime calculatedAt, CancellationToken ct = default);
    Task<TaxCalculationResponse?> GetAsync(int userId, int taxCalculationId, CancellationToken ct = default);
    Task<IReadOnlyList<TaxCalculationSummary>> ListAsync(int userId, short? taxYearId, CancellationToken ct = default);
}
