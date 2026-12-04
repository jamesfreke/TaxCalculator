using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Shouldly;
using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;
using TaxCalculator.Core.Services;
using TaxCalculator.Core.Tax;
using TaxCalculator.Core.Tests.TestData;

namespace TaxCalculator.Core.Tests.Services;

public class TaxCalculationServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 12, 30, 15, 789, TimeSpan.Zero);

    private readonly ITaxRulesRepository _rules = Substitute.For<ITaxRulesRepository>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IInvoiceRepository _invoices = Substitute.For<IInvoiceRepository>();
    private readonly IExpenseRepository _expenses = Substitute.For<IExpenseRepository>();
    private readonly IOtherIncomeRepository _otherIncome = Substitute.For<IOtherIncomeRepository>();
    private readonly IPensionContributionRepository _pensions = Substitute.For<IPensionContributionRepository>();
    private readonly ITaxCalculationRepository _calculations = Substitute.For<ITaxCalculationRepository>();
    private readonly ITaxCalculationEngine _engine = Substitute.For<ITaxCalculationEngine>();
    private readonly TaxCalculationService _service;

    public TaxCalculationServiceTests()
    {
        _rules.GetAsync(2026).Returns(TestRules.TaxYear2026);
        // Run the real engine behind the substitute so results are meaningful while calls can be inspected.
        var realEngine = EngineFactory.Create();
        _engine.Calculate(Arg.Any<TaxCalculationInput>(), Arg.Any<Core.Tax.Rules.TaxYearRules>())
            .Returns(ci => realEngine.Calculate(ci.ArgAt<TaxCalculationInput>(0), ci.ArgAt<Core.Tax.Rules.TaxYearRules>(1)));

        _service = new TaxCalculationService(_rules, _users, _invoices, _expenses, _otherIncome, _pensions, _calculations, _engine,
            new FakeTimeProvider(Now));
    }

    [Fact]
    public async Task Estimate_UnknownTaxYear_Invalid()
    {
        var result = await _service.EstimateAsync(new EstimateRequest(1999, TaxRegion.RestOfUk, 0, 0, null, 0, null));

        result.Error!.Field.ShouldBe("taxYearId");
    }

    [Fact]
    public async Task Estimate_PassesFiguresToEngine_AndDoesNotSave()
    {
        var result = await _service.EstimateAsync(new EstimateRequest(
            2026, TaxRegion.Scotland, 50000, 10000,
            [new EstimateOtherIncome(OtherIncomeType.Dividends, 2000, 0, 0)],
            800, [StudentLoanPlan.Plan4, StudentLoanPlan.Plan4]));

        _engine.Received(1).Calculate(Arg.Is<TaxCalculationInput>(i =>
            i.Region == TaxRegion.Scotland &&
            i.TradingIncome == 50000 && i.AllowableExpenses == 10000 &&
            i.OtherIncome.Single().Type == OtherIncomeType.Dividends &&
            i.PensionContributionsNet == 800 &&
            i.StudentLoanPlans.Count == 1), TestRules.TaxYear2026);
        result.Value.TaxCalculationId.ShouldBeNull();
        result.Value.TaxYearLabel.ShouldBe("2026/27");
        await _calculations.DidNotReceiveWithAnyArgs().SaveAsync(default, default!, default);
    }

    [Fact]
    public async Task Calculate_UnknownTaxYear_Invalid()
    {
        (await _service.CalculateAsync(1, new CalculateRequest(1999))).Error!.Field.ShouldBe("taxYearId");
    }

    [Fact]
    public async Task Calculate_UnknownUser_NotFound()
    {
        (await _service.CalculateAsync(1, new CalculateRequest(2026))).Error!.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task Calculate_GathersUsersDataForTheTaxYear_AndSavesSnapshot()
    {
        var start = new DateOnly(2026, 4, 6);
        var end = new DateOnly(2027, 4, 5);
        _users.GetByIdAsync(1).Returns(new User(1, "jo@example.com", "h", "Jo", "B", TaxRegion.Scotland, [StudentLoanPlan.Plan2]));
        _invoices.GetPaidTotalAsync(1, start, end).Returns(60000);
        _expenses.GetAllowableTotalAsync(1, start, end).Returns(8000);
        _otherIncome.ListAsync(1, 2026).Returns([new OtherIncome(1, 1, 2026, OtherIncomeType.Employment, null, 10000, 500, 20)]);
        _pensions.ListAsync(1, 2026).Returns([new PensionContribution(1, 1, 2026, null, 1000), new PensionContribution(2, 1, 2026, null, 600)]);
        _calculations.SaveAsync(1, Arg.Any<TaxCalculationResponse>(), Arg.Any<DateTime>()).Returns(55);

        var result = await _service.CalculateAsync(1, new CalculateRequest(2026));

        _engine.Received(1).Calculate(Arg.Is<TaxCalculationInput>(i =>
            i.Region == TaxRegion.Scotland &&
            i.TradingIncome == 60000 && i.AllowableExpenses == 8000 &&
            i.OtherIncome.Single().TaxDeducted == 500 &&
            i.PensionContributionsNet == 1600 &&
            i.StudentLoanPlans.Single() == StudentLoanPlan.Plan2), TestRules.TaxYear2026);

        var expectedTime = new DateTime(2026, 12, 4, 12, 30, 15, DateTimeKind.Utc);
        await _calculations.Received(1).SaveAsync(1, Arg.Is<TaxCalculationResponse>(r => r.TradingProfit == 52000), expectedTime);
        result.Value.TaxCalculationId.ShouldBe(55);
        result.Value.CalculatedAt.ShouldBe(expectedTime);
    }

    [Fact]
    public async Task Get_OtherUsersCalculation_NotFound()
    {
        (await _service.GetAsync(1, 55)).Error!.Type.ShouldBe(ErrorType.NotFound);
    }
}

public class ReferenceDataServiceTests
{
    private static readonly TaxYear Year2025 = new(2025, "2025/26", new DateOnly(2025, 4, 6), new DateOnly(2026, 4, 5));
    private static readonly TaxYear Year2026 = new(2026, "2026/27", new DateOnly(2026, 4, 6), new DateOnly(2027, 4, 5));

    private readonly IReferenceDataRepository _repository = Substitute.For<IReferenceDataRepository>();

    public ReferenceDataServiceTests() => _repository.GetTaxYearsAsync().Returns([Year2025, Year2026]);

    [Theory]
    [InlineData(2026, 4, 5, 2025)]
    [InlineData(2026, 4, 6, 2026)]
    [InlineData(2026, 12, 4, 2026)]
    [InlineData(2030, 1, 1, 2026)] // outside every configured year: latest
    public async Task CurrentTaxYear(int year, int month, int day, short expected)
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(year, month, day, 12, 0, 0, TimeSpan.Zero));

        var current = await new ReferenceDataService(_repository, clock).GetCurrentTaxYearAsync();

        current!.TaxYearId.ShouldBe(expected);
    }
}
