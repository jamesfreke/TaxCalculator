using TaxCalculator.Core.Common;
using TaxCalculator.Core.Domain;

namespace TaxCalculator.Core.Contracts;

public sealed record ClientRequest(string Name, string? Email);

public sealed record ClientResponse(int ClientId, string Name, string? Email);

public sealed record InvoiceRequest(
    int? ClientId,
    string InvoiceNumber,
    string? Description,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    DateOnly? PaidDate,
    decimal Amount,
    decimal VatAmount);

public sealed record InvoiceResponse(
    int InvoiceId,
    int? ClientId,
    string? ClientName,
    string InvoiceNumber,
    string? Description,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    DateOnly? PaidDate,
    decimal Amount,
    decimal VatAmount);

public static class InvoiceSortFields
{
    public const string InvoiceDate = "invoiceDate";
    public const string PaidDate = "paidDate";
    public const string Amount = "amount";
    public const string InvoiceNumber = "invoiceNumber";
    public const string Client = "client";

    public static readonly IReadOnlyList<string> All = [InvoiceDate, PaidDate, Amount, InvoiceNumber, Client];
}

/// <summary>
/// Every filter is a date range plus a sort: "by month" is the first to last day of that month and
/// "largest first" is sortBy=amount&amp;sortDirection=desc.
/// </summary>
public sealed record InvoiceQuery
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public int? ClientId { get; init; }
    public bool? IsPaid { get; init; }
    public string SortBy { get; init; } = InvoiceSortFields.InvoiceDate;
    public string SortDirection { get; init; } = SortDirections.Descending;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = Paging.DefaultPageSize;
}

public sealed record ExpenseRequest(
    int ExpenseCategoryId,
    DateOnly ExpenseDate,
    string? Supplier,
    string? Description,
    decimal Amount,
    decimal BusinessUsePercent);

public sealed record ExpenseResponse(
    int ExpenseId,
    int ExpenseCategoryId,
    string CategoryName,
    bool IsAllowable,
    DateOnly ExpenseDate,
    string? Supplier,
    string? Description,
    decimal Amount,
    decimal BusinessUsePercent,
    decimal AllowableAmount);

public static class ExpenseSortFields
{
    public const string ExpenseDate = "expenseDate";
    public const string Amount = "amount";
    public const string Category = "category";
    public const string Supplier = "supplier";

    public static readonly IReadOnlyList<string> All = [ExpenseDate, Amount, Category, Supplier];
}

public sealed record ExpenseQuery
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public int? CategoryId { get; init; }
    public string SortBy { get; init; } = ExpenseSortFields.ExpenseDate;
    public string SortDirection { get; init; } = SortDirections.Descending;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = Paging.DefaultPageSize;
}

public sealed record OtherIncomeRequest(
    short TaxYearId,
    OtherIncomeType Type,
    string? Description,
    decimal GrossAmount,
    decimal TaxDeducted,
    decimal StudentLoanDeducted);

public sealed record OtherIncomeResponse(
    int OtherIncomeId,
    short TaxYearId,
    OtherIncomeType Type,
    string? Description,
    decimal GrossAmount,
    decimal TaxDeducted,
    decimal StudentLoanDeducted);

public sealed record PensionContributionRequest(short TaxYearId, string? ProviderName, decimal NetAmountPaid);

public sealed record PensionContributionResponse(int PensionContributionId, short TaxYearId, string? ProviderName, decimal NetAmountPaid);
