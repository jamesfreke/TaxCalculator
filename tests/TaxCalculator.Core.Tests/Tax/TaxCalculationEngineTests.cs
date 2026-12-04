using NSubstitute;
using Shouldly;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Tax;
using TaxCalculator.Core.Tax.Calculators;
using TaxCalculator.Core.Tax.Rules;
using TaxCalculator.Core.Tests.TestData;

namespace TaxCalculator.Core.Tests.Tax;

/// <summary>Checks how the engine wires the calculators together, using substitutes for each step.</summary>
public class TaxCalculationEngineTests
{
    private readonly ITradingProfitCalculator _trading = Substitute.For<ITradingProfitCalculator>();
    private readonly IPensionReliefCalculator _pension = Substitute.For<IPensionReliefCalculator>();
    private readonly IPersonalAllowanceCalculator _personalAllowance = Substitute.For<IPersonalAllowanceCalculator>();
    private readonly IIncomeTaxCalculator _incomeTax = Substitute.For<IIncomeTaxCalculator>();
    private readonly INationalInsuranceCalculator _nationalInsurance = Substitute.For<INationalInsuranceCalculator>();
    private readonly IStudentLoanCalculator _studentLoan = Substitute.For<IStudentLoanCalculator>();
    private readonly IPaymentOnAccountCalculator _paymentOnAccount = Substitute.For<IPaymentOnAccountCalculator>();
    private readonly TaxYearRules _rules = TestRules.TaxYear2025;
    private readonly TaxCalculationEngine _engine;

    public TaxCalculationEngineTests()
    {
        _trading.Calculate(default, default, default!).ReturnsForAnyArgs(new TradingProfitResult(30000, 5000, 5000, false, 25000, 0));
        _pension.Calculate(default, default, default!).ReturnsForAnyArgs(new PensionReliefResult(800, 1000, 1000, []));
        _personalAllowance.Calculate(default!, default, default!).ReturnsForAnyArgs(new PersonalAllowanceResult(0, 12570, new IncomeByClass(1, 2, 3, 4)));
        _incomeTax.Calculate(default!, default, default, default!).ReturnsForAnyArgs(new IncomeTaxResult(4000, 1000, []));
        _nationalInsurance.Calculate(default, default!).ReturnsForAnyArgs(new NationalInsuranceResult(700, 0, []));
        _studentLoan.Calculate(default!, default, default, default!).ReturnsForAnyArgs(new StudentLoanResult(0, 300, [], []));
        _paymentOnAccount.Calculate(default, default, default!).ReturnsForAnyArgs(new PaymentOnAccountResult(PaymentOnAccountStatus.Required, 1000));

        _engine = new TaxCalculationEngine(_trading, _pension, _personalAllowance, _incomeTax, _nationalInsurance, _studentLoan, _paymentOnAccount);
    }

    private static TaxCalculationInput Input(params OtherIncomeItem[] otherIncome) => new()
    {
        Region = TaxRegion.Scotland,
        TradingIncome = 30000,
        AllowableExpenses = 5000,
        PensionContributionsNet = 800,
        StudentLoanPlans = [StudentLoanPlan.Plan2],
        OtherIncome = otherIncome
    };

    [Fact]
    public void GroupsIncomeByClass_WithTradingProfitInNonSavings()
    {
        _engine.Calculate(Input(
            new(OtherIncomeType.Employment, 10000),
            new(OtherIncomeType.PensionIncome, 2000),
            new(OtherIncomeType.Property, 3000),
            new(OtherIncomeType.SavingsInterest, 400.75m),
            new(OtherIncomeType.Dividends, 600)), _rules);

        _personalAllowance.Received(1).Calculate(new IncomeByClass(37000, 3000, 400, 600), 1000, _rules);
    }

    [Fact]
    public void PassesEarnedIncomeToPensionRelief()
    {
        _engine.Calculate(Input(new OtherIncomeItem(OtherIncomeType.Employment, 10000), new(OtherIncomeType.Property, 3000)), _rules);

        _pension.Received(1).Calculate(800, 35000, _rules);
    }

    [Fact]
    public void PassesTaxableIncomeRegionAndBandExtensionToIncomeTax()
    {
        _engine.Calculate(Input(), _rules);

        _incomeTax.Received(1).Calculate(new IncomeByClass(1, 2, 3, 4), TaxRegion.Scotland, 1000, _rules);
    }

    [Fact]
    public void ChargesClass4OnTradingProfitOnly()
    {
        _engine.Calculate(Input(new OtherIncomeItem(OtherIncomeType.Employment, 10000)), _rules);

        _nationalInsurance.Received(1).Calculate(25000, _rules);
    }

    [Fact]
    public void SplitsEarnedAndUnearnedIncomeForStudentLoan()
    {
        _engine.Calculate(Input(new OtherIncomeItem(OtherIncomeType.Employment, 10000), new(OtherIncomeType.Dividends, 3000)), _rules);

        _studentLoan.Received(1).Calculate(
            Arg.Is<IReadOnlyList<StudentLoanPlan>>(p => p.Single() == StudentLoanPlan.Plan2), 35000, 3000, _rules);
    }

    [Fact]
    public void OnlyCountsDeductionsFromTypesThatAllowThem()
    {
        var result = _engine.Calculate(Input(
            new(OtherIncomeType.Employment, 10000, TaxDeducted: 1000, StudentLoanDeducted: 50),
            new(OtherIncomeType.PensionIncome, 5000, TaxDeducted: 200, StudentLoanDeducted: 99),
            new(OtherIncomeType.Property, 5000, TaxDeducted: 999)), _rules);

        result.TaxDeductedAtSource.ShouldBe(1200);
        result.StudentLoanDeductedAtSource.ShouldBe(50);
        _paymentOnAccount.Received(1).Calculate(4700, 1200, _rules);
    }

    [Fact]
    public void TotalsCombineIncomeTaxClass4AndStudentLoan()
    {
        var result = _engine.Calculate(Input(new OtherIncomeItem(OtherIncomeType.Employment, 10000, TaxDeducted: 1000, StudentLoanDeducted: 50)), _rules);

        result.TotalLiability.ShouldBe(5000);
        result.AmountDue.ShouldBe(3950);
    }

    [Fact]
    public void CollectsWarningsFromEverySource()
    {
        _trading.Calculate(default, default, default!).ReturnsForAnyArgs(new TradingProfitResult(1000, 2000, 2000, false, 0, 1000));
        _nationalInsurance.Calculate(default, default!).ReturnsForAnyArgs(new NationalInsuranceResult(0, 182, []));
        _pension.Calculate(default, default, default!).ReturnsForAnyArgs(
            new PensionReliefResult(800, 1000, 1000, [new TaxWarning(TaxWarningCodes.PensionReliefCapped, "")]));
        _studentLoan.Calculate(default!, default, default, default!).ReturnsForAnyArgs(
            new StudentLoanResult(0, 0, [], [new TaxWarning(TaxWarningCodes.StudentLoanPlanNotApplicable, "")]));

        var result = _engine.Calculate(Input(), _rules);

        result.Warnings.Select(w => w.Code).ShouldBe(
        [
            TaxWarningCodes.TradingLoss,
            TaxWarningCodes.Class2VoluntaryAvailable,
            TaxWarningCodes.PensionReliefCapped,
            TaxWarningCodes.StudentLoanPlanNotApplicable
        ]);
    }
}
