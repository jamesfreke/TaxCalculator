using TaxCalculator.Core.Common;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;

namespace TaxCalculator.Core.Services;

public sealed class ReferenceDataService(IReferenceDataRepository referenceData, TimeProvider timeProvider) : IReferenceDataService
{
    public Task<IReadOnlyList<TaxYear>> GetTaxYearsAsync(CancellationToken ct = default) =>
        referenceData.GetTaxYearsAsync(ct);

    public async Task<TaxYear?> GetCurrentTaxYearAsync(CancellationToken ct = default)
    {
        var today = UkClock.Today(timeProvider);
        var taxYears = await referenceData.GetTaxYearsAsync(ct);

        return taxYears.FirstOrDefault(y => y.StartDate <= today && today <= y.EndDate)
            ?? taxYears.MaxBy(y => y.StartDate);
    }

    public Task<IReadOnlyList<ExpenseCategory>> GetExpenseCategoriesAsync(CancellationToken ct = default) =>
        referenceData.GetExpenseCategoriesAsync(ct);

    public Task<IReadOnlyList<OtherIncomeTypeInfo>> GetOtherIncomeTypesAsync(CancellationToken ct = default) =>
        referenceData.GetOtherIncomeTypesAsync(ct);

    public Task<IReadOnlyList<StudentLoanPlanInfo>> GetStudentLoanPlansAsync(CancellationToken ct = default) =>
        referenceData.GetStudentLoanPlansAsync(ct);
}
