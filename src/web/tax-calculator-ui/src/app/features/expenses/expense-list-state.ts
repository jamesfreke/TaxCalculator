import { ParamMap, Params } from '@angular/router';
import { ExpenseQuery, ExpenseSortField, SortDirection } from '../../core/api/models';
import { DateFilterValue, dateFilterFromParams, dateFilterToParams, resolveDateRange } from '../../shared/date-filter/date-filter-state';
import { PAGE_SIZES } from '../invoices/invoice-list-state';

export const EXPENSE_SORT_FIELDS: ExpenseSortField[] = ['expenseDate', 'amount', 'category', 'supplier'];

export interface ExpenseListState {
  dates: DateFilterValue;
  categoryId: number | null;
  sortBy: ExpenseSortField;
  sortDirection: SortDirection;
  page: number;
  pageSize: number;
}

export function expenseStateFromParams(params: ParamMap): ExpenseListState {
  const sortBy = params.get('sortBy') as ExpenseSortField;
  const categoryId = Number(params.get('categoryId'));
  const page = Number(params.get('page'));
  const pageSize = Number(params.get('pageSize'));

  return {
    dates: dateFilterFromParams(params),
    categoryId: Number.isInteger(categoryId) && categoryId > 0 ? categoryId : null,
    sortBy: EXPENSE_SORT_FIELDS.includes(sortBy) ? sortBy : 'expenseDate',
    sortDirection: params.get('sortDirection') === 'asc' ? 'asc' : 'desc',
    page: Number.isInteger(page) && page > 0 ? page : 1,
    pageSize: PAGE_SIZES.includes(pageSize) ? pageSize : 25,
  };
}

export function expenseStateToParams(state: Partial<ExpenseListState>): Params {
  const { dates, ...rest } = state;
  return { ...(dates ? dateFilterToParams(dates) : {}), ...rest };
}

export function toExpenseQuery(state: ExpenseListState): ExpenseQuery {
  const { from, to } = resolveDateRange(state.dates);
  return {
    from,
    to,
    categoryId: state.categoryId,
    sortBy: state.sortBy,
    sortDirection: state.sortDirection,
    page: state.page,
    pageSize: state.pageSize,
  };
}
