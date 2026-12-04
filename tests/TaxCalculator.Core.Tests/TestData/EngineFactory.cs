using TaxCalculator.Core.Tax;
using TaxCalculator.Core.Tax.Calculators;

namespace TaxCalculator.Core.Tests.TestData;

public static class EngineFactory
{
    public static TaxCalculationEngine Create() => new(
        new TradingProfitCalculator(),
        new PensionReliefCalculator(),
        new PersonalAllowanceCalculator(),
        new IncomeTaxCalculator(new BandAllocator()),
        new NationalInsuranceCalculator(),
        new StudentLoanCalculator(),
        new PaymentOnAccountCalculator());
}
