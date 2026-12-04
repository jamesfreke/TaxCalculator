using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax.Calculators;

public sealed class NationalInsuranceCalculator : INationalInsuranceCalculator
{
    private const int WeeksInYear = 52;

    public NationalInsuranceResult Calculate(decimal tradingProfit, TaxYearRules rules)
    {
        var lines = new List<TaxLine>();

        var mainBand = Money.Clamp(tradingProfit, rules.Class4LowerProfitsLimit, rules.Class4UpperProfitsLimit) - rules.Class4LowerProfitsLimit;
        if (mainBand > 0)
        {
            lines.Add(new TaxLine(TaxLineType.Class4NI, "Class 4 main rate", mainBand, rules.Class4MainRate,
                Money.TaxPence(mainBand * rules.Class4MainRate)));
        }

        var additionalBand = Math.Max(0, tradingProfit - rules.Class4UpperProfitsLimit);
        if (additionalBand > 0)
        {
            lines.Add(new TaxLine(TaxLineType.Class4NI, "Class 4 additional rate", additionalBand, rules.Class4AdditionalRate,
                Money.TaxPence(additionalBand * rules.Class4AdditionalRate)));
        }

        var class2Voluntary = tradingProfit < rules.Class2SmallProfitsThreshold
            ? rules.Class2WeeklyRate * WeeksInYear
            : 0;

        return new NationalInsuranceResult(lines.Sum(l => l.Tax), class2Voluntary, lines);
    }
}
