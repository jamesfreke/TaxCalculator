using Microsoft.AspNetCore.Mvc;
using TaxCalculator.Api.Infrastructure;
using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Services;

namespace TaxCalculator.Api.Controllers;

[Route("api/expenses")]
public sealed class ExpensesController(IExpenseService expenseService) : ApiControllerBase
{
    [HttpGet]
    public async Task<PagedResult<ExpenseResponse>> List([FromQuery] ExpenseQuery query, CancellationToken ct) =>
        await expenseService.ListAsync(UserId, query, ct);

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct) =>
        this.ToActionResult(await expenseService.GetAsync(UserId, id, ct));

    [HttpPost]
    public async Task<IActionResult> Create(ExpenseRequest request, CancellationToken ct) =>
        this.ToActionResult(await expenseService.CreateAsync(UserId, request, ct),
            expense => CreatedAtAction(nameof(Get), new { id = expense.ExpenseId }, expense));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ExpenseRequest request, CancellationToken ct) =>
        this.ToActionResult(await expenseService.UpdateAsync(UserId, id, request, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        this.ToActionResult(await expenseService.DeleteAsync(UserId, id, ct));
}
