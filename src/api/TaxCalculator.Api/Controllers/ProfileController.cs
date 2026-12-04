using Microsoft.AspNetCore.Mvc;
using TaxCalculator.Api.Infrastructure;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Services;

namespace TaxCalculator.Api.Controllers;

[Route("api/profile")]
public sealed class ProfileController(IProfileService profileService) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        this.ToActionResult(await profileService.GetAsync(UserId, ct));

    [HttpPut]
    public async Task<IActionResult> Update(UpdateProfileRequest request, CancellationToken ct) =>
        this.ToActionResult(await profileService.UpdateAsync(UserId, request, ct));
}
