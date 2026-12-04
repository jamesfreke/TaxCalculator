using Shouldly;
using TaxCalculator.Core.Tax.Calculators;
using TaxCalculator.Core.Tax.Rules;
using TaxCalculator.Core.Tests.TestData;

namespace TaxCalculator.Core.Tests.Tax;

public class BandAllocatorTests
{
    private readonly BandAllocator _allocator = new();

    [Fact]
    public void Extend_WithZero_ReturnsBandsUnchanged()
    {
        _allocator.Extend(TestRules.RestOfUkBands, 0).ShouldBeSameAs(TestRules.RestOfUkBands);
    }

    [Fact]
    public void Extend_RestOfUk_MovesBasicAndHigherRateLimits()
    {
        var bands = _allocator.Extend(TestRules.RestOfUkBands, 5000);

        bands.Select(b => (b.LowerLimit, b.UpperLimit)).ShouldBe(
        [
            (0m, 42700m),
            (42700m, 130140m),
            (130140m, (decimal?)null)
        ]);
    }

    [Fact]
    public void Extend_Scotland_LeavesStarterBandAlone()
    {
        var bands = _allocator.Extend(TestRules.Scotland2025Bands, 5000);

        bands[0].ShouldBe(TestRules.Scotland2025Bands[0]);
        bands[1].LowerLimit.ShouldBe(2827);
        bands[1].UpperLimit.ShouldBe(19921);
        bands[2].LowerLimit.ShouldBe(19921);
        bands[5].LowerLimit.ShouldBe(130140);
        bands[5].UpperLimit.ShouldBeNull();
    }

    [Fact]
    public void Extend_WithoutBasicRateBand_ReturnsBandsUnchanged()
    {
        IReadOnlyList<TaxBand> bands = [new("Flat", 0, null, 0.1m)];

        _allocator.Extend(bands, 1000).ShouldBeSameAs(bands);
    }

    [Fact]
    public void Allocate_SpanningTwoBands_SplitsAtTheLimit()
    {
        var slices = _allocator.Allocate(TestRules.RestOfUkBands, 30000, 20000);

        slices.Select(s => (s.Band.Name, s.Amount)).ShouldBe(
        [
            ("Basic rate", 7700m),
            ("Higher rate", 12300m)
        ]);
    }

    [Fact]
    public void Allocate_IntoOpenEndedTopBand_TakesTheRemainder()
    {
        var slices = _allocator.Allocate(TestRules.RestOfUkBands, 120000, 10000);

        slices.Select(s => (s.Band.Name, s.Amount)).ShouldBe(
        [
            ("Higher rate", 5140m),
            ("Additional rate", 4860m)
        ]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void Allocate_NothingToAllocate_ReturnsNoSlices(decimal amount)
    {
        _allocator.Allocate(TestRules.RestOfUkBands, 0, amount).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0, "Basic rate")]
    [InlineData(37700, "Basic rate")]
    [InlineData(37701, "Higher rate")]
    [InlineData(125140, "Higher rate")]
    [InlineData(200000, "Additional rate")]
    public void BandAt_ReturnsBandReachedByIncome(decimal position, string expected)
    {
        _allocator.BandAt(TestRules.RestOfUkBands, position).Name.ShouldBe(expected);
    }
}
