using NSubstitute;
using Shouldly;
using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;
using TaxCalculator.Core.Services;

namespace TaxCalculator.Core.Tests.Services;

public class ProfileServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();

    [Fact]
    public async Task Get_UnknownUser_NotFound()
    {
        (await new ProfileService(_users).GetAsync(1)).Error!.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task Update_TrimsNamesAndRemovesDuplicatePlans()
    {
        _users.GetByIdAsync(1).Returns(new User(1, "jo@example.com", "h", "Jo", "B", TaxRegion.RestOfUk, []));

        await new ProfileService(_users).UpdateAsync(1,
            new UpdateProfileRequest(" Joanne ", " Bloggs ", TaxRegion.Scotland, [StudentLoanPlan.Plan1, StudentLoanPlan.Plan1]));

        await _users.Received(1).UpdateProfileAsync(1, Arg.Is<UpdateProfileRequest>(r =>
            r.FirstName == "Joanne" && r.LastName == "Bloggs" && r.TaxRegion == TaxRegion.Scotland &&
            r.StudentLoanPlans!.Count == 1));
    }
}

public class ClientServiceTests
{
    private readonly IClientRepository _clients = Substitute.For<IClientRepository>();
    private readonly ClientService _service;

    public ClientServiceTests() => _service = new ClientService(_clients);

    [Fact]
    public async Task Create_DuplicateName_Conflict()
    {
        _clients.NameExistsAsync(1, "Acme", null).Returns(true);

        var result = await _service.CreateAsync(1, new ClientRequest(" Acme ", null));

        result.Error!.Type.ShouldBe(ErrorType.Conflict);
        result.Error.Field.ShouldBe("name");
    }

    [Fact]
    public async Task Create_StoresCleanedValues()
    {
        _clients.CreateAsync(1, Arg.Any<ClientRequest>()).Returns(5);
        _clients.GetAsync(1, 5).Returns(new Client(5, 1, "Acme", null));

        var result = await _service.CreateAsync(1, new ClientRequest(" Acme ", "  "));

        await _clients.Received(1).CreateAsync(1, new ClientRequest("Acme", null));
        result.Value.ClientId.ShouldBe(5);
    }

    [Fact]
    public async Task Update_OtherUsersClient_NotFound()
    {
        (await _service.UpdateAsync(1, 99, new ClientRequest("Acme", null))).Error!.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task Update_ChecksNameExcludingItself()
    {
        _clients.GetAsync(1, 5).Returns(new Client(5, 1, "Acme", null));

        await _service.UpdateAsync(1, 5, new ClientRequest("Acme", null));

        await _clients.Received(1).NameExistsAsync(1, "Acme", 5);
    }

    [Fact]
    public async Task Delete_NotFound()
    {
        (await _service.DeleteAsync(1, 5)).Error!.Type.ShouldBe(ErrorType.NotFound);
    }
}

public class InvoiceServiceTests
{
    private static readonly InvoiceRequest Request =
        new(3, " INV-1 ", "  ", new DateOnly(2026, 5, 1), null, new DateOnly(2026, 5, 20), 1000, 0);

    private readonly IInvoiceRepository _invoices = Substitute.For<IInvoiceRepository>();
    private readonly IClientRepository _clients = Substitute.For<IClientRepository>();
    private readonly InvoiceService _service;

    public InvoiceServiceTests()
    {
        _clients.GetAsync(1, 3).Returns(new Client(3, 1, "Acme", null));
        _invoices.CreateAsync(1, Arg.Any<InvoiceRequest>()).Returns(10);
        _invoices.GetAsync(1, 10).Returns(new Invoice(10, 1, 3, "Acme", "INV-1", null, Request.InvoiceDate, null, Request.PaidDate, 1000, 0));
        _service = new InvoiceService(_invoices, _clients);
    }

    [Fact]
    public async Task Create_ClientNotOwnedByUser_Invalid()
    {
        var result = await _service.CreateAsync(1, Request with { ClientId = 99 });

        result.Error!.Type.ShouldBe(ErrorType.Validation);
        result.Error.Field.ShouldBe("clientId");
        await _invoices.DidNotReceiveWithAnyArgs().CreateAsync(default, default!);
    }

    [Fact]
    public async Task Create_DuplicateNumber_Conflict()
    {
        _invoices.NumberExistsAsync(1, "INV-1", null).Returns(true);

        var result = await _service.CreateAsync(1, Request);

        result.Error!.Type.ShouldBe(ErrorType.Conflict);
        result.Error.Field.ShouldBe("invoiceNumber");
    }

    [Fact]
    public async Task Create_TrimsAndReturnsStoredInvoice()
    {
        var result = await _service.CreateAsync(1, Request);

        await _invoices.Received(1).CreateAsync(1, Arg.Is<InvoiceRequest>(r => r.InvoiceNumber == "INV-1" && r.Description == null));
        result.Value.InvoiceId.ShouldBe(10);
        result.Value.ClientName.ShouldBe("Acme");
    }

    [Fact]
    public async Task Create_WithoutClient_SkipsClientCheck()
    {
        await _service.CreateAsync(1, Request with { ClientId = null });

        await _clients.DidNotReceiveWithAnyArgs().GetAsync(default, default);
    }

    [Fact]
    public async Task Update_Missing_NotFound()
    {
        (await _service.UpdateAsync(1, 77, Request)).Error!.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task Update_ChecksNumberExcludingItself()
    {
        await _service.UpdateAsync(1, 10, Request);

        await _invoices.Received(1).NumberExistsAsync(1, "INV-1", 10);
        await _invoices.Received(1).UpdateAsync(1, 10, Arg.Any<InvoiceRequest>());
    }

    [Fact]
    public async Task Delete_Missing_NotFound()
    {
        (await _service.DeleteAsync(1, 77)).Error!.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task List_MapsPage()
    {
        var invoice = new Invoice(10, 1, null, null, "INV-1", null, new DateOnly(2026, 5, 1), null, null, 250, 0);
        _invoices.QueryAsync(1, Arg.Any<InvoiceQuery>()).Returns(new PagedResult<Invoice>([invoice], 2, 10, 11, 2750));

        var page = await _service.ListAsync(1, new InvoiceQuery { Page = 2, PageSize = 10 });

        page.Items.Single().InvoiceId.ShouldBe(10);
        page.TotalCount.ShouldBe(11);
        page.TotalAmount.ShouldBe(2750);
    }
}

public class ExpenseServiceTests
{
    private static readonly ExpenseRequest Request = new(4, new DateOnly(2026, 5, 1), " Trainline ", "", 84.50m, 100);

    private readonly IExpenseRepository _expenses = Substitute.For<IExpenseRepository>();
    private readonly IReferenceDataRepository _referenceData = Substitute.For<IReferenceDataRepository>();
    private readonly ExpenseService _service;

    public ExpenseServiceTests() => _service = new ExpenseService(_expenses, _referenceData);

    [Fact]
    public async Task Create_UnknownCategory_Invalid()
    {
        var result = await _service.CreateAsync(1, Request);

        result.Error!.Field.ShouldBe("expenseCategoryId");
    }

    [Fact]
    public async Task Create_CleansText()
    {
        _referenceData.ExpenseCategoryExistsAsync(4).Returns(true);

        await _service.CreateAsync(1, Request);

        await _expenses.Received(1).CreateAsync(1, Arg.Is<ExpenseRequest>(r => r.Supplier == "Trainline" && r.Description == null));
    }

    [Fact]
    public async Task Update_Missing_NotFound()
    {
        _referenceData.ExpenseCategoryExistsAsync(4).Returns(true);

        (await _service.UpdateAsync(1, 5, Request)).Error!.Type.ShouldBe(ErrorType.NotFound);
    }
}

public class OtherIncomeServiceTests
{
    private readonly IOtherIncomeRepository _otherIncome = Substitute.For<IOtherIncomeRepository>();
    private readonly IReferenceDataRepository _referenceData = Substitute.For<IReferenceDataRepository>();
    private readonly OtherIncomeService _service;

    public OtherIncomeServiceTests() => _service = new OtherIncomeService(_otherIncome, _referenceData);

    [Fact]
    public async Task List_UnknownTaxYear_NotFound()
    {
        (await _service.ListAsync(1, 1999)).Error!.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task Create_UnknownTaxYear_Invalid()
    {
        var result = await _service.CreateAsync(1, new OtherIncomeRequest(1999, OtherIncomeType.Employment, null, 1000, 0, 0));

        result.Error!.Field.ShouldBe("taxYearId");
    }

    [Fact]
    public async Task Create_KnownTaxYear_Stores()
    {
        _referenceData.GetTaxYearAsync(2026).Returns(new TaxYear(2026, "2026/27", new DateOnly(2026, 4, 6), new DateOnly(2027, 4, 5)));
        _otherIncome.CreateAsync(1, Arg.Any<OtherIncomeRequest>()).Returns(3);
        _otherIncome.GetAsync(1, 3).Returns(new OtherIncome(3, 1, 2026, OtherIncomeType.Dividends, null, 500, 0, 0));

        var result = await _service.CreateAsync(1, new OtherIncomeRequest(2026, OtherIncomeType.Dividends, " ", 500, 0, 0));

        result.Value.Type.ShouldBe(OtherIncomeType.Dividends);
        await _otherIncome.Received(1).CreateAsync(1, Arg.Is<OtherIncomeRequest>(r => r.Description == null));
    }

    [Fact]
    public async Task Delete_Missing_NotFound()
    {
        (await _service.DeleteAsync(1, 3)).Error!.Type.ShouldBe(ErrorType.NotFound);
    }
}

public class PensionContributionServiceTests
{
    private readonly IPensionContributionRepository _pensions = Substitute.For<IPensionContributionRepository>();
    private readonly IReferenceDataRepository _referenceData = Substitute.For<IReferenceDataRepository>();
    private readonly PensionContributionService _service;

    public PensionContributionServiceTests() => _service = new PensionContributionService(_pensions, _referenceData);

    [Fact]
    public async Task Create_UnknownTaxYear_Invalid()
    {
        (await _service.CreateAsync(1, new PensionContributionRequest(1999, null, 100))).Error!.Field.ShouldBe("taxYearId");
    }

    [Fact]
    public async Task Update_Missing_NotFound()
    {
        (await _service.UpdateAsync(1, 9, new PensionContributionRequest(2026, null, 100))).Error!.Type.ShouldBe(ErrorType.NotFound);
    }
}
