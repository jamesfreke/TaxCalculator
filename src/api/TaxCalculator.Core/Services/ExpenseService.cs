using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;

namespace TaxCalculator.Core.Services;

public sealed class ExpenseService(IExpenseRepository expenses, IReferenceDataRepository referenceData) : IExpenseService
{
    public async Task<PagedResult<ExpenseResponse>> ListAsync(int userId, ExpenseQuery query, CancellationToken ct = default)
    {
        var page = await expenses.QueryAsync(userId, query, ct);
        return new PagedResult<ExpenseResponse>(page.Items.Select(ToResponse).ToList(), page.Page, page.PageSize, page.TotalCount, page.TotalAmount);
    }

    public async Task<Result<ExpenseResponse>> GetAsync(int userId, int expenseId, CancellationToken ct = default) =>
        await expenses.GetAsync(userId, expenseId, ct) is { } expense
            ? ToResponse(expense)
            : Error.NotFound("Expense");

    public async Task<Result<ExpenseResponse>> CreateAsync(int userId, ExpenseRequest request, CancellationToken ct = default)
    {
        if (!await referenceData.ExpenseCategoryExistsAsync(request.ExpenseCategoryId, ct))
        {
            return UnknownCategory;
        }

        var expenseId = await expenses.CreateAsync(userId, Clean(request), ct);
        return await GetAsync(userId, expenseId, ct);
    }

    public async Task<Result<ExpenseResponse>> UpdateAsync(int userId, int expenseId, ExpenseRequest request, CancellationToken ct = default)
    {
        if (await expenses.GetAsync(userId, expenseId, ct) is null)
        {
            return Error.NotFound("Expense");
        }

        if (!await referenceData.ExpenseCategoryExistsAsync(request.ExpenseCategoryId, ct))
        {
            return UnknownCategory;
        }

        await expenses.UpdateAsync(userId, expenseId, Clean(request), ct);
        return await GetAsync(userId, expenseId, ct);
    }

    public async Task<Result> DeleteAsync(int userId, int expenseId, CancellationToken ct = default) =>
        await expenses.DeleteAsync(userId, expenseId, ct) ? Result.Success() : Error.NotFound("Expense");

    private static readonly Error UnknownCategory = Error.Invalid("expenseCategoryId", "Category not found.");

    private static ExpenseRequest Clean(ExpenseRequest request) => request with
    {
        Supplier = Text.Clean(request.Supplier),
        Description = Text.Clean(request.Description)
    };

    private static ExpenseResponse ToResponse(Expense e) => new(
        e.ExpenseId, e.ExpenseCategoryId, e.CategoryName, e.IsAllowable, e.ExpenseDate,
        e.Supplier, e.Description, e.Amount, e.BusinessUsePercent, e.AllowableAmount);
}
