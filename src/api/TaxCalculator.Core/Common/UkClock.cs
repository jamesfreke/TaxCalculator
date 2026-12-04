namespace TaxCalculator.Core.Common;

/// <summary>Dates in the UK, so "today" does not lag an hour behind during British Summer Time.</summary>
public static class UkClock
{
    private static readonly TimeZoneInfo UkTimeZone = FindUkTimeZone();

    public static DateOnly Today(TimeProvider timeProvider) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), UkTimeZone).DateTime);

    private static TimeZoneInfo FindUkTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/London");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");
        }
    }
}
