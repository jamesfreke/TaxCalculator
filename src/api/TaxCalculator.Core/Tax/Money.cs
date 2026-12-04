using System.Globalization;

namespace TaxCalculator.Core.Tax;

/// <summary>
/// Rounding follows HMRC Self Assessment conventions, which always favour the taxpayer:
/// income is rounded down to whole pounds, expenses up, and tax is truncated to whole pence.
/// </summary>
public static class Money
{
    public static decimal IncomePounds(decimal amount) => Math.Floor(amount);

    public static decimal ExpensePounds(decimal amount) => Math.Ceiling(amount);

    public static decimal TaxPence(decimal amount) => Math.Round(amount, 2, MidpointRounding.ToZero);

    public static decimal Clamp(decimal value, decimal min, decimal max) => Math.Min(Math.Max(value, min), max);

    private static readonly CultureInfo UkCulture = CultureInfo.GetCultureInfo("en-GB");

    /// <summary>Formats as pounds regardless of the server's culture, e.g. £1,234.56.</summary>
    public static string Format(decimal amount) => amount.ToString("C", UkCulture);
}
