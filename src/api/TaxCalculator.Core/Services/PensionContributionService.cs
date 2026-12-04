using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;

namespace TaxCalculator.Core.Services;

public sealed class PensionContributionService(
    IPensionContributionRepository pensions,
    IReferenceDataRepository referenceData) : IPensionContributionService
{
    public async Task<Result<IReadOnlyList<PensionContributionResponse>>> ListAsync(int userId, short taxYearId, CancellationToken ct = default)
    {
        if (await referenceData.GetTaxYearAsync(taxYearId, ct) is null)
        {
            return Error.NotFound("Tax year");
        }

        return (await pensions.ListAsync(userId, taxYearId, ct)).Select(ToResponse).ToList();
    }

    public async Task<Result<PensionContributionResponse>> CreateAsync(int userId, PensionContributionRequest request, CancellationToken ct = default)
    {
        if (await referenceData.GetTaxYearAsync(request.TaxYearId, ct) is null)
        {
            return UnknownTaxYear;
        }

        var id = await pensions.CreateAsync(userId, Clean(request), ct);
        return ToResponse((await pensions.GetAsync(userId, id, ct))!);
    }

    public async Task<Result<PensionContributionResponse>> UpdateAsync(int userId, int pensionContributionId, PensionContributionRequest request, CancellationToken ct = default)
    {
        if (await pensions.GetAsync(userId, pensionContributionId, ct) is null)
        {
            return Error.NotFound("Pension contribution");
        }

        if (await referenceData.GetTaxYearAsync(request.TaxYearId, ct) is null)
        {
            return UnknownTaxYear;
        }

        await pensions.UpdateAsync(userId, pensionContributionId, Clean(request), ct);
        return ToResponse((await pensions.GetAsync(userId, pensionContributionId, ct))!);
    }

    public async Task<Result> DeleteAsync(int userId, int pensionContributionId, CancellationToken ct = default) =>
        await pensions.DeleteAsync(userId, pensionContributionId, ct) ? Result.Success() : Error.NotFound("Pension contribution");

    private static readonly Error UnknownTaxYear = Error.Invalid("taxYearId", "Tax year not supported.");

    private static PensionContributionRequest Clean(PensionContributionRequest request) =>
        request with { ProviderName = Text.Clean(request.ProviderName) };

    private static PensionContributionResponse ToResponse(PensionContribution p) =>
        new(p.PensionContributionId, p.TaxYearId, p.ProviderName, p.NetAmountPaid);
}
