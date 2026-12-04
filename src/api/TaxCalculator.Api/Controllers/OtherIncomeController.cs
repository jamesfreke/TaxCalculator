using Microsoft.AspNetCore.Mvc;
using TaxCalculator.Api.Infrastructure;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Services;

namespace TaxCalculator.Api.Controllers;

[Route("api/other-income")]
public sealed class OtherIncomeController(IOtherIncomeService otherIncomeService) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] short taxYearId, CancellationToken ct) =>
        this.ToActionResult(await otherIncomeService.ListAsync(UserId, taxYearId, ct));

    [HttpPost]
    public async Task<IActionResult> Create(OtherIncomeRequest request, CancellationToken ct) =>
        this.ToActionResult(await otherIncomeService.CreateAsync(UserId, request, ct),
            income => StatusCode(StatusCodes.Status201Created, income));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, OtherIncomeRequest request, CancellationToken ct) =>
        this.ToActionResult(await otherIncomeService.UpdateAsync(UserId, id, request, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        this.ToActionResult(await otherIncomeService.DeleteAsync(UserId, id, ct));
}
