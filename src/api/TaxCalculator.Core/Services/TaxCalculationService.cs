using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Repositories;
using TaxCalculator.Core.Tax;

namespace TaxCalculator.Core.Services;

public sealed class TaxCalculationService(
    ITaxRulesRepository taxRules,
    IUserRepository users,
    IInvoiceRepository invoices,
    IExpenseRepository expenses,
    IOtherIncomeRepository otherIncome,
    IPensionContributionRepository pensions,
    ITaxCalculationRepository calculations,
    ITaxCalculationEngine engine,
    TimeProvider timeProvider) : ITaxCalculationService
{
    private static readonly Error UnknownTaxYear = Error.Invalid("taxYearId", "Tax year not supported.");

    public async Task<Result<TaxCalculationResponse>> EstimateAsync(EstimateRequest request, CancellationToken ct = default)
    {
        var rules = await taxRules.GetAsync(request.TaxYearId, ct);
        if (rules is null)
        {
            return UnknownTaxYear;
        }

        var input = new TaxCalculationInput
        {
            Region = request.Region,
            TradingIncome = request.TradingIncome,
            AllowableExpenses = request.AllowableExpenses,
            OtherIncome = (request.OtherIncome ?? [])
                .Select(i => new OtherIncomeItem(i.Type, i.GrossAmount, i.TaxDeducted, i.StudentLoanDeducted))
                .ToList(),
            PensionContributionsNet = request.PensionContributionsNet,
            StudentLoanPlans = (request.StudentLoanPlans ?? []).Distinct().ToList()
        };

        return TaxCalculationMapper.ToResponse(engine.Calculate(input, rules), rules.Label);
    }

    public async Task<Result<TaxCalculationResponse>> CalculateAsync(int userId, CalculateRequest request, CancellationToken ct = default)
    {
        var rules = await taxRules.GetAsync(request.TaxYearId, ct);
        if (rules is null)
        {
            return UnknownTaxYear;
        }

        var user = await users.GetByIdAsync(userId, ct);
        if (user is null)
        {
            return Error.NotFound("User");
        }

        var input = new TaxCalculationInput
        {
            Region = user.TaxRegion,
            TradingIncome = await invoices.GetPaidTotalAsync(userId, rules.StartDate, rules.EndDate, ct),
            AllowableExpenses = await expenses.GetAllowableTotalAsync(userId, rules.StartDate, rules.EndDate, ct),
            OtherIncome = (await otherIncome.ListAsync(userId, rules.TaxYearId, ct))
                .Select(i => new OtherIncomeItem(i.Type, i.GrossAmount, i.TaxDeducted, i.StudentLoanDeducted))
                .ToList(),
            PensionContributionsNet = (await pensions.ListAsync(userId, rules.TaxYearId, ct)).Sum(p => p.NetAmountPaid),
            StudentLoanPlans = user.StudentLoanPlans
        };

        var response = TaxCalculationMapper.ToResponse(engine.Calculate(input, rules), rules.Label);

        // The column is DATETIME2(0); drop sub-second precision so the response matches what is stored.
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var calculatedAt = new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
        var id = await calculations.SaveAsync(userId, response, calculatedAt, ct);

        return response with { TaxCalculationId = id, CalculatedAt = calculatedAt };
    }

    public Task<IReadOnlyList<TaxCalculationSummary>> ListAsync(int userId, short? taxYearId, CancellationToken ct = default) =>
        calculations.ListAsync(userId, taxYearId, ct);

    public async Task<Result<TaxCalculationResponse>> GetAsync(int userId, int taxCalculationId, CancellationToken ct = default) =>
        await calculations.GetAsync(userId, taxCalculationId, ct) is { } calculation
            ? calculation
            : Error.NotFound("Calculation");
}
