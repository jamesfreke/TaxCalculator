namespace TaxCalculator.Core.Common;

public static class SortDirections
{
    public const string Ascending = "asc";
    public const string Descending = "desc";

    public static readonly IReadOnlyList<string> All = [Ascending, Descending];
}

public static class Paging
{
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 100;
}

/// <param name="TotalAmount">Sum across every row matching the filter, not just this page.</param>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, decimal TotalAmount);
