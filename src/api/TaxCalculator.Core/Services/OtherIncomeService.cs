using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;

namespace TaxCalculator.Core.Services;

public sealed class OtherIncomeService(IOtherIncomeRepository otherIncome, IReferenceDataRepository referenceData) : IOtherIncomeService
{
    public async Task<Result<IReadOnlyList<OtherIncomeResponse>>> ListAsync(int userId, short taxYearId, CancellationToken ct = default)
    {
        if (await referenceData.GetTaxYearAsync(taxYearId, ct) is null)
        {
            return Error.NotFound("Tax year");
        }

        return (await otherIncome.ListAsync(userId, taxYearId, ct)).Select(ToResponse).ToList();
    }

    public async Task<Result<OtherIncomeResponse>> CreateAsync(int userId, OtherIncomeRequest request, CancellationToken ct = default)
    {
        if (await referenceData.GetTaxYearAsync(request.TaxYearId, ct) is null)
        {
            return UnknownTaxYear;
        }

        var id = await otherIncome.CreateAsync(userId, Clean(request), ct);
        return ToResponse((await otherIncome.GetAsync(userId, id, ct))!);
    }

    public async Task<Result<OtherIncomeResponse>> UpdateAsync(int userId, int otherIncomeId, OtherIncomeRequest request, CancellationToken ct = default)
    {
        if (await otherIncome.GetAsync(userId, otherIncomeId, ct) is null)
        {
            return Error.NotFound("Income");
        }

        if (await referenceData.GetTaxYearAsync(request.TaxYearId, ct) is null)
        {
            return UnknownTaxYear;
        }

        await otherIncome.UpdateAsync(userId, otherIncomeId, Clean(request), ct);
        return ToResponse((await otherIncome.GetAsync(userId, otherIncomeId, ct))!);
    }

    public async Task<Result> DeleteAsync(int userId, int otherIncomeId, CancellationToken ct = default) =>
        await otherIncome.DeleteAsync(userId, otherIncomeId, ct) ? Result.Success() : Error.NotFound("Income");

    private static readonly Error UnknownTaxYear = Error.Invalid("taxYearId", "Tax year not supported.");

    private static OtherIncomeRequest Clean(OtherIncomeRequest request) => request with { Description = Text.Clean(request.Description) };

    private static OtherIncomeResponse ToResponse(OtherIncome i) => new(
        i.OtherIncomeId, i.TaxYearId, i.Type, i.Description, i.GrossAmount, i.TaxDeducted, i.StudentLoanDeducted);
}
