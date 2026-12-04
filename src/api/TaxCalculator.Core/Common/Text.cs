namespace TaxCalculator.Core.Common;

public static class Text
{
    /// <summary>Trims the value; blank becomes null.</summary>
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static string NormaliseEmail(string email) => email.Trim().ToLowerInvariant();
}
