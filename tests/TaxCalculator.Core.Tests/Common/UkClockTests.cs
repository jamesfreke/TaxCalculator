using Microsoft.Extensions.Time.Testing;
using Shouldly;
using TaxCalculator.Core.Common;

namespace TaxCalculator.Core.Tests.Common;

public class UkClockTests
{
    [Fact]
    public void DuringBritishSummerTime_IsAheadOfUtc()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 6, 30, 23, 30, 0, TimeSpan.Zero));

        UkClock.Today(clock).ShouldBe(new DateOnly(2026, 7, 1));
    }

    [Fact]
    public void InWinter_MatchesUtc()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 31, 23, 30, 0, TimeSpan.Zero));

        UkClock.Today(clock).ShouldBe(new DateOnly(2026, 12, 31));
    }
}
