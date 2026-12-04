import { convertToParamMap } from '@angular/router';
import { expenseStateFromParams, toExpenseQuery } from './expense-list-state';

describe('expense list state', () => {
  it('builds a tax year query filtered by category', () => {
    const state = expenseStateFromParams(convertToParamMap({ preset: 'taxYear', taxYear: '2026', categoryId: '4' }));
    expect(toExpenseQuery(state)).toEqual({
      from: '2026-04-06',
      to: '2027-04-05',
      categoryId: 4,
      sortBy: 'expenseDate',
      sortDirection: 'desc',
      page: 1,
      pageSize: 25,
    });
  });

  it('ignores an invalid category', () => {
    expect(expenseStateFromParams(convertToParamMap({ categoryId: 'abc' })).categoryId).toBeNull();
  });
});
