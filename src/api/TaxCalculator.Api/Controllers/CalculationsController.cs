using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TaxCalculator.Api.Infrastructure;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Services;

namespace TaxCalculator.Api.Controllers;

[Route("api/calculations")]
public sealed class CalculationsController(ITaxCalculationService calculationService) : ApiControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<TaxCalculationSummary>> List([FromQuery] short? taxYearId, CancellationToken ct) =>
        await calculationService.ListAsync(UserId, taxYearId, ct);

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct) =>
        this.ToActionResult(await calculationService.GetAsync(UserId, id, ct));

    /// <summary>Calculates from the user's stored records and saves a snapshot.</summary>
    [HttpPost]
    public async Task<IActionResult> Calculate(CalculateRequest request, CancellationToken ct) =>
        this.ToActionResult(await calculationService.CalculateAsync(UserId, request, ct),
            calculation => CreatedAtAction(nameof(Get), new { id = calculation.TaxCalculationId }, calculation));
}

[Route("api/estimate")]
[AllowAnonymous]
[EnableRateLimiting(RateLimitPolicies.Estimate)]
public sealed class EstimateController(ITaxCalculationService calculationService) : ApiControllerBase
{
    /// <summary>Anonymous estimate from figures in the request. Nothing is stored.</summary>
    [HttpPost]
    public async Task<IActionResult> Estimate(EstimateRequest request, CancellationToken ct) =>
        this.ToActionResult(await calculationService.EstimateAsync(request, ct));
}
