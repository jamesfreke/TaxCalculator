using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax.Calculators;

public sealed class BandAllocator : IBandAllocator
{
    public IReadOnlyList<TaxBand> Extend(IReadOnlyList<TaxBand> bands, decimal extension)
    {
        var basicIndex = bands.ToList().FindIndex(b => b.IsBasicRateBand);
        if (extension <= 0 || basicIndex < 0)
        {
            return bands;
        }

        return bands
            .Select((band, index) => index < basicIndex
                ? band
                : band with
                {
                    LowerLimit = index == basicIndex ? band.LowerLimit : band.LowerLimit + extension,
                    UpperLimit = band.UpperLimit + extension
                })
            .ToList();
    }

    public IReadOnlyList<BandSlice> Allocate(IReadOnlyList<TaxBand> bands, decimal startPosition, decimal amount)
    {
        if (amount <= 0)
        {
            return [];
        }

        var end = startPosition + amount;
        var slices = new List<BandSlice>();

        foreach (var band in bands)
        {
            var from = Math.Max(band.LowerLimit, startPosition);
            var to = band.UpperLimit is { } upper ? Math.Min(upper, end) : end;
            if (to > from)
            {
                slices.Add(new BandSlice(band, to - from));
            }
        }

        return slices;
    }

    public TaxBand BandAt(IReadOnlyList<TaxBand> bands, decimal position) =>
        bands.LastOrDefault(b => b.LowerLimit < position) ?? bands[0];
}
