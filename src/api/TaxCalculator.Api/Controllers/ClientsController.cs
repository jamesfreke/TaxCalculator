using Microsoft.AspNetCore.Mvc;
using TaxCalculator.Api.Infrastructure;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Services;

namespace TaxCalculator.Api.Controllers;

[Route("api/clients")]
public sealed class ClientsController(IClientService clientService) : ApiControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<ClientResponse>> List(CancellationToken ct) =>
        await clientService.ListAsync(UserId, ct);

    [HttpPost]
    public async Task<IActionResult> Create(ClientRequest request, CancellationToken ct) =>
        this.ToActionResult(await clientService.CreateAsync(UserId, request, ct),
            client => StatusCode(StatusCodes.Status201Created, client));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ClientRequest request, CancellationToken ct) =>
        this.ToActionResult(await clientService.UpdateAsync(UserId, id, request, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        this.ToActionResult(await clientService.DeleteAsync(UserId, id, ct));
}
