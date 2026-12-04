using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Shouldly;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Tax;
using TaxCalculator.IntegrationTests.Infrastructure;

namespace TaxCalculator.IntegrationTests.Api;

[Collection(DatabaseCollection.Name)]
public sealed class CalculationApiTests(DatabaseFixture database) : IDisposable
{
    private readonly ApiFactory _factory = new(database);

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Estimate_Anonymous_UsesSeededRules()
    {
        // Scotland 2025/26, profit 50,000: 537.13 + 2,418.80 + 3,395.91 + 2,661.96 = 9,013.80
        var response = await _factory.CreateAnonymousClient().PostAsJsonAsync("/api/estimate",
            new EstimateRequest(2025, TaxRegion.Scotland, 55000, 5000, null, 0, null), ApiFactory.Json);

        response.EnsureSuccessStatusCode();
        var estimate = await response.Content.ReadFromJsonAsync<TaxCalculationResponse>(ApiFactory.Json);
        estimate!.IncomeTax.ShouldBe(9013.80m);
        estimate.Class4NI.ShouldBe(2245.80m);
        estimate.TaxCalculationId.ShouldBeNull();
    }

    [Fact]
    public async Task Estimate_2026Dividends_UseNewRates()
    {
        // 6,486 + 4,770 @ 10.75% + 4,730 @ 35.75%
        var response = await _factory.CreateAnonymousClient().PostAsJsonAsync("/api/estimate",
            new EstimateRequest(2026, TaxRegion.RestOfUk, 50000, 5000,
                [new EstimateOtherIncome(OtherIncomeType.Dividends, 10000, 0, 0)], 0, null), ApiFactory.Json);

        (await response.Content.ReadFromJsonAsync<TaxCalculationResponse>(ApiFactory.Json))!.IncomeTax.ShouldBe(8689.74m);
    }

    [Fact]
    public async Task Estimate_Invalid_Returns400WithIndexedField()
    {
        var response = await _factory.CreateAnonymousClient().PostAsJsonAsync("/api/estimate",
            new EstimateRequest(2026, TaxRegion.RestOfUk, -1, 0,
                [new EstimateOtherIncome(OtherIncomeType.Property, 1000, 50, 0)], 0, null), ApiFactory.Json);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.Keys
            .ShouldBe(["tradingIncome", "otherIncome[0].taxDeducted"], ignoreOrder: true);
    }

    [Fact]
    public async Task Estimate_UnsupportedTaxYear_Returns400()
    {
        var response = await _factory.CreateAnonymousClient().PostAsJsonAsync("/api/estimate",
            new EstimateRequest(2019, TaxRegion.RestOfUk, 1000, 0, null, 0, null), ApiFactory.Json);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Calculate_UsesOnlyStoredRecordsInTheTaxYear_AndSavesSnapshot()
    {
        var client = await _factory.CreateSignedInClientAsync(TaxRegion.RestOfUk, StudentLoanPlan.Plan2);
        var categories = await client.GetFromJsonAsync<List<ExpenseCategory>>("/api/reference/expense-categories", ApiFactory.Json);
        int Category(string code) => categories!.Single(c => c.Code == code).ExpenseCategoryId;

        // Cash basis: only invoices paid between 6 April 2026 and 5 April 2027 count.
        await Post("/api/invoices", new InvoiceRequest(null, "A", null, new DateOnly(2026, 3, 20), null, new DateOnly(2026, 4, 10), 30000, 0));
        await Post("/api/invoices", new InvoiceRequest(null, "B", null, new DateOnly(2026, 6, 1), null, new DateOnly(2026, 6, 15), 25000, 0));
        await Post("/api/invoices", new InvoiceRequest(null, "C", null, new DateOnly(2026, 3, 1), null, new DateOnly(2026, 4, 5), 9999, 0));
        await Post("/api/invoices", new InvoiceRequest(null, "D", null, new DateOnly(2026, 11, 1), null, null, 8888, 0));

        // Allowable: 4,000 + 50% of 2,000. Entertainment is recorded but not allowable.
        await Post("/api/expenses", new ExpenseRequest(Category("OFFICE"), new DateOnly(2026, 5, 1), null, null, 4000, 100));
        await Post("/api/expenses", new ExpenseRequest(Category("TRAVEL"), new DateOnly(2026, 5, 2), null, null, 2000, 50));
        await Post("/api/expenses", new ExpenseRequest(Category("ENTERTAINMENT"), new DateOnly(2026, 5, 3), null, null, 700, 100));

        await Post("/api/other-income", new OtherIncomeRequest(2026, OtherIncomeType.SavingsInterest, "Bank", 500, 0, 0));
        await Post("/api/pension-contributions", new PensionContributionRequest(2026, "SIPP", 4000));

        var response = await client.PostAsJsonAsync("/api/calculations", new CalculateRequest(2026), ApiFactory.Json);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<TaxCalculationResponse>(ApiFactory.Json);

        // Profit 55,000 - 5,000 = 50,000; savings 500 within the PSA; pension gross 5,000 extends basic band to 42,700.
        // Taxable non-savings 37,430 @ 20% = 7,486. Class 4: 37,430 @ 6% = 2,245.80.
        // Student loan Plan 2: earned 50,000 - 29,385 = 20,615 @ 9% = 1,855.35 -> 1,855.
        result!.TradingIncome.ShouldBe(55000);
        result.AllowableExpenses.ShouldBe(5000);
        result.TradingProfit.ShouldBe(50000);
        result.SavingsIncome.ShouldBe(500);
        result.PensionContributionsGross.ShouldBe(5000);
        result.IncomeTax.ShouldBe(7486.00m);
        result.Class4NI.ShouldBe(2245.80m);
        result.StudentLoanRepayment.ShouldBe(1855);
        result.AmountDue.ShouldBe(11586.80m);
        result.PaymentOnAccount.ShouldBe(4865.90m);

        var stored = await client.GetFromJsonAsync<TaxCalculationResponse>($"/api/calculations/{result.TaxCalculationId}", ApiFactory.Json);
        stored.ShouldBeEquivalentTo(result);

        var history = await client.GetFromJsonAsync<List<TaxCalculationSummary>>("/api/calculations?taxYearId=2026", ApiFactory.Json);
        history!.Single().TaxCalculationId.ShouldBe(result.TaxCalculationId!.Value);

        async Task Post<T>(string url, T body) =>
            (await client.PostAsJsonAsync(url, body, ApiFactory.Json)).StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Calculate_ScottishTaxpayerWithPaye()
    {
        var client = await _factory.CreateSignedInClientAsync(TaxRegion.Scotland);
        (await client.PostAsJsonAsync("/api/invoices",
            new InvoiceRequest(null, "S1", null, new DateOnly(2025, 6, 1), null, new DateOnly(2025, 6, 30), 20000, 0), ApiFactory.Json))
            .EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/other-income",
            new OtherIncomeRequest(2025, OtherIncomeType.Employment, "Day job", 35000, 4500, 0), ApiFactory.Json))
            .EnsureSuccessStatusCode();

        var result = await (await client.PostAsJsonAsync("/api/calculations", new CalculateRequest(2025), ApiFactory.Json))
            .Content.ReadFromJsonAsync<TaxCalculationResponse>(ApiFactory.Json);

        // Trading allowance (1,000) beats zero expenses: profit 19,000; total 54,000; taxable 41,430 Scottish:
        // 537.13 + 2,418.80 + 3,395.91 + 10,338 @ 42% = 4,341.96 -> 10,693.80
        result!.UsedTradingAllowance.ShouldBeTrue();
        result.Region.ShouldBe(TaxRegion.Scotland);
        result.IncomeTax.ShouldBe(10693.80m);
        result.TaxDeductedAtSource.ShouldBe(4500);
        result.Lines.ShouldContain(l => l.Type == TaxLineType.NonSavingsIncome && l.BandName == "Higher rate" && l.Rate == 0.42m);
    }

    [Fact]
    public async Task Calculation_AnotherUsers_IsNotFound()
    {
        var owner = await _factory.CreateSignedInClientAsync();
        var intruder = await _factory.CreateSignedInClientAsync();
        var created = await (await owner.PostAsJsonAsync("/api/calculations", new CalculateRequest(2026), ApiFactory.Json))
            .Content.ReadFromJsonAsync<TaxCalculationResponse>(ApiFactory.Json);

        (await intruder.GetAsync($"/api/calculations/{created!.TaxCalculationId}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
