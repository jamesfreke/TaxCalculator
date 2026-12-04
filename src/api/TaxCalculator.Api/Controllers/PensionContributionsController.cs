using Microsoft.AspNetCore.Mvc;
using TaxCalculator.Api.Infrastructure;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Services;

namespace TaxCalculator.Api.Controllers;

[Route("api/pension-contributions")]
public sealed class PensionContributionsController(IPensionContributionService pensionService) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] short taxYearId, CancellationToken ct) =>
        this.ToActionResult(await pensionService.ListAsync(UserId, taxYearId, ct));

    [HttpPost]
    public async Task<IActionResult> Create(PensionContributionRequest request, CancellationToken ct) =>
        this.ToActionResult(await pensionService.CreateAsync(UserId, request, ct),
            pension => StatusCode(StatusCodes.Status201Created, pension));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, PensionContributionRequest request, CancellationToken ct) =>
        this.ToActionResult(await pensionService.UpdateAsync(UserId, id, request, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        this.ToActionResult(await pensionService.DeleteAsync(UserId, id, ct));
}
