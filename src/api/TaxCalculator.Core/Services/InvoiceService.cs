using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;

namespace TaxCalculator.Core.Services;

public sealed class InvoiceService(IInvoiceRepository invoices, IClientRepository clients) : IInvoiceService
{
    public async Task<PagedResult<InvoiceResponse>> ListAsync(int userId, InvoiceQuery query, CancellationToken ct = default)
    {
        var page = await invoices.QueryAsync(userId, query, ct);
        return new PagedResult<InvoiceResponse>(page.Items.Select(ToResponse).ToList(), page.Page, page.PageSize, page.TotalCount, page.TotalAmount);
    }

    public async Task<Result<InvoiceResponse>> GetAsync(int userId, int invoiceId, CancellationToken ct = default) =>
        await invoices.GetAsync(userId, invoiceId, ct) is { } invoice
            ? ToResponse(invoice)
            : Error.NotFound("Invoice");

    public async Task<Result<InvoiceResponse>> CreateAsync(int userId, InvoiceRequest request, CancellationToken ct = default)
    {
        var cleaned = Clean(request);
        if (await CheckReferencesAsync(userId, cleaned, null, ct) is { } error)
        {
            return error;
        }

        var invoiceId = await invoices.CreateAsync(userId, cleaned, ct);
        return await GetAsync(userId, invoiceId, ct);
    }

    public async Task<Result<InvoiceResponse>> UpdateAsync(int userId, int invoiceId, InvoiceRequest request, CancellationToken ct = default)
    {
        if (await invoices.GetAsync(userId, invoiceId, ct) is null)
        {
            return Error.NotFound("Invoice");
        }

        var cleaned = Clean(request);
        if (await CheckReferencesAsync(userId, cleaned, invoiceId, ct) is { } error)
        {
            return error;
        }

        await invoices.UpdateAsync(userId, invoiceId, cleaned, ct);
        return await GetAsync(userId, invoiceId, ct);
    }

    public async Task<Result> DeleteAsync(int userId, int invoiceId, CancellationToken ct = default) =>
        await invoices.DeleteAsync(userId, invoiceId, ct) ? Result.Success() : Error.NotFound("Invoice");

    private async Task<Error?> CheckReferencesAsync(int userId, InvoiceRequest request, int? invoiceId, CancellationToken ct)
    {
        if (request.ClientId is { } clientId && await clients.GetAsync(userId, clientId, ct) is null)
        {
            return Error.Invalid("clientId", "Client not found.");
        }

        if (await invoices.NumberExistsAsync(userId, request.InvoiceNumber, invoiceId, ct))
        {
            return Error.Conflict("invoiceNumber", "You already have an invoice with this number.");
        }

        return null;
    }

    private static InvoiceRequest Clean(InvoiceRequest request) => request with
    {
        InvoiceNumber = request.InvoiceNumber.Trim(),
        Description = Text.Clean(request.Description)
    };

    private static InvoiceResponse ToResponse(Invoice i) => new(
        i.InvoiceId, i.ClientId, i.ClientName, i.InvoiceNumber, i.Description,
        i.InvoiceDate, i.DueDate, i.PaidDate, i.Amount, i.VatAmount);
}
