using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax.Calculators;

public sealed class IncomeTaxCalculator(IBandAllocator bandAllocator) : IIncomeTaxCalculator
{
    public IncomeTaxResult Calculate(IncomeByClass taxableIncome, TaxRegion region, decimal bandExtension, TaxYearRules rules)
    {
        var nonSavingsBands = bandAllocator.Extend(rules.GetBands(region, IncomeClass.NonSavings), bandExtension);
        var propertyBands = rules.FindBands(region, IncomeClass.Property) is { } property
            ? bandAllocator.Extend(property, bandExtension)
            : nonSavingsBands;
        var savingsBands = bandAllocator.Extend(rules.GetBands(TaxRegion.RestOfUk, IncomeClass.Savings), bandExtension);
        var dividendBands = bandAllocator.Extend(rules.GetBands(TaxRegion.RestOfUk, IncomeClass.Dividends), bandExtension);

        var lines = new List<TaxLine>();
        var position = 0m;

        void Tax(TaxLineType type, IReadOnlyList<TaxBand> bands, decimal amount)
        {
            foreach (var slice in bandAllocator.Allocate(bands, position, amount))
            {
                lines.Add(new TaxLine(type, slice.Band.Name, slice.Amount, slice.Band.Rate, Money.TaxPence(slice.Amount * slice.Band.Rate)));
            }
            position += Math.Max(0, amount);
        }

        void NilRate(TaxLineType type, string name, decimal amount)
        {
            if (amount <= 0)
            {
                return;
            }
            lines.Add(new TaxLine(type, name, amount, 0, 0));
            position += amount;
        }

        Tax(TaxLineType.NonSavingsIncome, nonSavingsBands, taxableIncome.NonSavings);
        Tax(TaxLineType.PropertyIncome, propertyBands, taxableIncome.Property);

        var savings = taxableIncome.Savings;
        var startingRate = Money.Clamp(rules.StartingRateForSavingsLimit - position, 0, savings);
        NilRate(TaxLineType.SavingsIncome, "Starting rate for savings", startingRate);
        savings -= startingRate;

        var personalSavingsAllowance = PersonalSavingsAllowance(savingsBands, taxableIncome.Total, rules);
        var savingsAllowanceUsed = Math.Min(personalSavingsAllowance, savings);
        NilRate(TaxLineType.SavingsIncome, "Personal Savings Allowance", savingsAllowanceUsed);
        Tax(TaxLineType.SavingsIncome, savingsBands, savings - savingsAllowanceUsed);

        var dividendAllowanceUsed = Math.Min(rules.DividendAllowance, taxableIncome.Dividends);
        NilRate(TaxLineType.DividendIncome, "Dividend Allowance", dividendAllowanceUsed);
        Tax(TaxLineType.DividendIncome, dividendBands, taxableIncome.Dividends - dividendAllowanceUsed);

        return new IncomeTaxResult(lines.Sum(l => l.Tax), personalSavingsAllowance, lines);
    }

    /// <summary>
    /// £1,000 for basic rate taxpayers, £500 for higher rate, nothing for additional rate. Decided on the
    /// UK bands for everyone, because savings income is taxed at UK rates.
    /// </summary>
    private decimal PersonalSavingsAllowance(IReadOnlyList<TaxBand> ukBands, decimal totalTaxableIncome, TaxYearRules rules)
    {
        var basicIndex = ukBands.ToList().FindIndex(b => b.IsBasicRateBand);
        var reachedIndex = ukBands.ToList().IndexOf(bandAllocator.BandAt(ukBands, totalTaxableIncome));

        return (reachedIndex - basicIndex) switch
        {
            <= 0 => rules.PersonalSavingsAllowanceBasic,
            1 => rules.PersonalSavingsAllowanceHigher,
            _ => 0
        };
    }
}
