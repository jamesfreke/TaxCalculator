using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Services;

namespace TaxCalculator.Api.Controllers;

/// <summary>Lookup data for dropdowns. Public because the anonymous estimator needs it too.</summary>
[Route("api/reference")]
[AllowAnonymous]
public sealed class ReferenceController(IReferenceDataService referenceData) : ApiControllerBase
{
    [HttpGet("tax-years")]
    public Task<IReadOnlyList<TaxYear>> TaxYears(CancellationToken ct) => referenceData.GetTaxYearsAsync(ct);

    [HttpGet("tax-years/current")]
    public async Task<IActionResult> CurrentTaxYear(CancellationToken ct) =>
        await referenceData.GetCurrentTaxYearAsync(ct) is { } year ? Ok(year) : NotFound();

    [HttpGet("expense-categories")]
    public Task<IReadOnlyList<ExpenseCategory>> ExpenseCategories(CancellationToken ct) => referenceData.GetExpenseCategoriesAsync(ct);

    [HttpGet("income-types")]
    public Task<IReadOnlyList<OtherIncomeTypeInfo>> IncomeTypes(CancellationToken ct) => referenceData.GetOtherIncomeTypesAsync(ct);

    [HttpGet("student-loan-plans")]
    public Task<IReadOnlyList<StudentLoanPlanInfo>> StudentLoanPlans(CancellationToken ct) => referenceData.GetStudentLoanPlansAsync(ct);
}
