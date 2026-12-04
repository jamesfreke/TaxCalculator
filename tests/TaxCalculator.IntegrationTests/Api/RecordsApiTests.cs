using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Shouldly;
using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.IntegrationTests.Infrastructure;

namespace TaxCalculator.IntegrationTests.Api;

[Collection(DatabaseCollection.Name)]
public sealed class RecordsApiTests(DatabaseFixture database) : IDisposable
{
    private readonly ApiFactory _factory = new(database);

    public void Dispose() => _factory.Dispose();

    private static InvoiceRequest Invoice(string number, decimal amount, DateOnly date, DateOnly? paid = null, int? clientId = null) =>
        new(clientId, number, null, date, null, paid, amount, 0);

    private static async Task<InvoiceResponse> CreateInvoiceAsync(HttpClient client, InvoiceRequest request)
    {
        var response = await client.PostAsJsonAsync("/api/invoices", request, ApiFactory.Json);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<InvoiceResponse>(ApiFactory.Json))!;
    }

    [Fact]
    public async Task Invoices_CrudRoundTrip()
    {
        var client = await _factory.CreateSignedInClientAsync();
        var clientRecord = await (await client.PostAsJsonAsync("/api/clients", new ClientRequest("Acme Ltd", "accounts@acme.test")))
            .Content.ReadFromJsonAsync<ClientResponse>();

        var created = await CreateInvoiceAsync(client, Invoice("INV-001", 1500.50m, new DateOnly(2026, 5, 1), clientId: clientRecord!.ClientId));
        created.ClientName.ShouldBe("Acme Ltd");

        var update = await client.PutAsJsonAsync($"/api/invoices/{created.InvoiceId}",
            Invoice("INV-001", 1600m, new DateOnly(2026, 5, 1), paid: new DateOnly(2026, 5, 20)), ApiFactory.Json);
        update.EnsureSuccessStatusCode();
        var updated = await client.GetFromJsonAsync<InvoiceResponse>($"/api/invoices/{created.InvoiceId}", ApiFactory.Json);
        updated!.Amount.ShouldBe(1600m);
        updated.PaidDate.ShouldBe(new DateOnly(2026, 5, 20));
        updated.ClientId.ShouldBeNull();

        (await client.DeleteAsync($"/api/invoices/{created.InvoiceId}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.GetAsync($"/api/invoices/{created.InvoiceId}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Invoices_AnotherUsersInvoice_IsNotFound()
    {
        var owner = await _factory.CreateSignedInClientAsync();
        var intruder = await _factory.CreateSignedInClientAsync();
        var invoice = await CreateInvoiceAsync(owner, Invoice("PRIVATE-1", 100, new DateOnly(2026, 5, 1)));

        (await intruder.GetAsync($"/api/invoices/{invoice.InvoiceId}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await intruder.PutAsJsonAsync($"/api/invoices/{invoice.InvoiceId}", Invoice("X", 1, new DateOnly(2026, 5, 1)), ApiFactory.Json))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await intruder.DeleteAsync($"/api/invoices/{invoice.InvoiceId}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var page = await intruder.GetFromJsonAsync<PagedResult<InvoiceResponse>>("/api/invoices", ApiFactory.Json);
        page!.TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task Invoices_AnotherUsersClient_IsRejected()
    {
        var owner = await _factory.CreateSignedInClientAsync();
        var intruder = await _factory.CreateSignedInClientAsync();
        var ownersClient = await (await owner.PostAsJsonAsync("/api/clients", new ClientRequest("Owner's client", null)))
            .Content.ReadFromJsonAsync<ClientResponse>();

        var response = await intruder.PostAsJsonAsync("/api/invoices",
            Invoice("INV-1", 100, new DateOnly(2026, 5, 1), clientId: ownersClient!.ClientId), ApiFactory.Json);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.ShouldContainKey("clientId");
    }

    [Fact]
    public async Task Invoices_DuplicateNumber_Returns409()
    {
        var client = await _factory.CreateSignedInClientAsync();
        await CreateInvoiceAsync(client, Invoice("INV-42", 100, new DateOnly(2026, 5, 1)));

        var response = await client.PostAsJsonAsync("/api/invoices", Invoice("INV-42", 200, new DateOnly(2026, 5, 2)), ApiFactory.Json);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.ShouldContainKey("invoiceNumber");
    }

    [Fact]
    public async Task Invoices_InvalidRequest_Returns400()
    {
        var client = await _factory.CreateSignedInClientAsync();

        var response = await client.PostAsJsonAsync("/api/invoices", Invoice("", -5, new DateOnly(2026, 5, 1)), ApiFactory.Json);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.Keys
            .ShouldBe(["invoiceNumber", "amount"], ignoreOrder: true);
    }

    [Fact]
    public async Task Invoices_FilterByMonth_SortByLargest_AndPage()
    {
        var client = await _factory.CreateSignedInClientAsync();
        await CreateInvoiceAsync(client, Invoice("APR-1", 900, new DateOnly(2026, 4, 30)));
        await CreateInvoiceAsync(client, Invoice("MAY-1", 300, new DateOnly(2026, 5, 1)));
        await CreateInvoiceAsync(client, Invoice("MAY-2", 1200, new DateOnly(2026, 5, 15)));
        await CreateInvoiceAsync(client, Invoice("MAY-3", 700, new DateOnly(2026, 5, 31)));
        await CreateInvoiceAsync(client, Invoice("JUN-1", 5000, new DateOnly(2026, 6, 1)));

        var may = await client.GetFromJsonAsync<PagedResult<InvoiceResponse>>(
            "/api/invoices?from=2026-05-01&to=2026-05-31&sortBy=amount&sortDirection=desc", ApiFactory.Json);
        may!.Items.Select(i => i.InvoiceNumber).ShouldBe(["MAY-2", "MAY-3", "MAY-1"]);
        may.TotalAmount.ShouldBe(2200);

        var secondPage = await client.GetFromJsonAsync<PagedResult<InvoiceResponse>>(
            "/api/invoices?sortBy=amount&sortDirection=desc&page=2&pageSize=2", ApiFactory.Json);
        secondPage!.Items.Select(i => i.InvoiceNumber).ShouldBe(["APR-1", "MAY-3"]);
        secondPage.TotalCount.ShouldBe(5);
    }

    [Fact]
    public async Task Invoices_UnknownSortField_Returns400()
    {
        var client = await _factory.CreateSignedInClientAsync();

        var response = await client.GetAsync("/api/invoices?sortBy=1;DROP%20TABLE%20dbo.Invoices");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Expenses_CreateAndFilterByCategory()
    {
        var client = await _factory.CreateSignedInClientAsync();
        var categories = await client.GetFromJsonAsync<List<ExpenseCategory>>("/api/reference/expense-categories", ApiFactory.Json);
        var travel = categories!.Single(c => c.Code == "TRAVEL");
        var office = categories.Single(c => c.Code == "OFFICE");

        var created = await client.PostAsJsonAsync("/api/expenses",
            new ExpenseRequest(travel.ExpenseCategoryId, new DateOnly(2026, 5, 3), "Trainline", null, 100, 50), ApiFactory.Json);
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await created.Content.ReadFromJsonAsync<ExpenseResponse>(ApiFactory.Json))!.AllowableAmount.ShouldBe(50);
        await client.PostAsJsonAsync("/api/expenses",
            new ExpenseRequest(office.ExpenseCategoryId, new DateOnly(2026, 5, 4), "Stationers", null, 20, 100), ApiFactory.Json);

        var travelOnly = await client.GetFromJsonAsync<PagedResult<ExpenseResponse>>(
            $"/api/expenses?categoryId={travel.ExpenseCategoryId}", ApiFactory.Json);
        travelOnly!.Items.Single().Supplier.ShouldBe("Trainline");
    }

    [Fact]
    public async Task Expenses_UnknownCategory_Returns400()
    {
        var client = await _factory.CreateSignedInClientAsync();

        var response = await client.PostAsJsonAsync("/api/expenses",
            new ExpenseRequest(9999, new DateOnly(2026, 5, 3), null, null, 10, 100), ApiFactory.Json);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.ShouldContainKey("expenseCategoryId");
    }

    [Fact]
    public async Task OtherIncome_TaxDeductedOnDividends_Returns400()
    {
        var client = await _factory.CreateSignedInClientAsync();

        var response = await client.PostAsJsonAsync("/api/other-income",
            new OtherIncomeRequest(2026, OtherIncomeType.Dividends, null, 1000, 100, 0), ApiFactory.Json);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.ShouldContainKey("taxDeducted");
    }

    [Fact]
    public async Task ReferenceData_IsPublic()
    {
        var client = _factory.CreateAnonymousClient();

        var years = await client.GetFromJsonAsync<List<TaxYear>>("/api/reference/tax-years", ApiFactory.Json);
        var types = await client.GetFromJsonAsync<List<OtherIncomeTypeInfo>>("/api/reference/income-types", ApiFactory.Json);
        var plans = await client.GetFromJsonAsync<List<StudentLoanPlanInfo>>("/api/reference/student-loan-plans", ApiFactory.Json);

        years!.Select(y => y.Label).ShouldBe(["2026/27", "2025/26"]);
        types!.Select(t => t.Type).ShouldBe(Enum.GetValues<OtherIncomeType>());
        plans!.Select(p => p.Plan).ShouldBe(Enum.GetValues<StudentLoanPlan>());
    }
}
