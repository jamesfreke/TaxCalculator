using TaxCalculator.Core.Tax.Rules;

namespace TaxCalculator.Core.Tax.Calculators;

public sealed record BandSlice(TaxBand Band, decimal Amount);

/// <summary>Places slices of income onto a ladder of tax bands.</summary>
public interface IBandAllocator
{
    /// <summary>
    /// Extends the basic rate band, and moves every limit above it up, by <paramref name="extension"/>
    /// (used for pension relief at source). Bands below the basic rate band are unchanged.
    /// </summary>
    IReadOnlyList<TaxBand> Extend(IReadOnlyList<TaxBand> bands, decimal extension);

    /// <summary>Splits income occupying [startPosition, startPosition + amount) across the bands.</summary>
    IReadOnlyList<BandSlice> Allocate(IReadOnlyList<TaxBand> bands, decimal startPosition, decimal amount);

    /// <summary>The band that income ending at <paramref name="position"/> reaches; the first band when position is 0.</summary>
    TaxBand BandAt(IReadOnlyList<TaxBand> bands, decimal position);
}
