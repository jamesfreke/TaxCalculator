using Microsoft.AspNetCore.Mvc;
using TaxCalculator.Api.Infrastructure;
using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Services;

namespace TaxCalculator.Api.Controllers;

[Route("api/invoices")]
public sealed class InvoicesController(IInvoiceService invoiceService) : ApiControllerBase
{
    /// <summary>GET /api/invoices?from=2026-05-01&amp;to=2026-05-31&amp;sortBy=amount&amp;sortDirection=desc&amp;page=1&amp;pageSize=25</summary>
    [HttpGet]
    public async Task<PagedResult<InvoiceResponse>> List([FromQuery] InvoiceQuery query, CancellationToken ct) =>
        await invoiceService.ListAsync(UserId, query, ct);

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct) =>
        this.ToActionResult(await invoiceService.GetAsync(UserId, id, ct));

    [HttpPost]
    public async Task<IActionResult> Create(InvoiceRequest request, CancellationToken ct) =>
        this.ToActionResult(await invoiceService.CreateAsync(UserId, request, ct),
            invoice => CreatedAtAction(nameof(Get), new { id = invoice.InvoiceId }, invoice));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, InvoiceRequest request, CancellationToken ct) =>
        this.ToActionResult(await invoiceService.UpdateAsync(UserId, id, request, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        this.ToActionResult(await invoiceService.DeleteAsync(UserId, id, ct));
}
