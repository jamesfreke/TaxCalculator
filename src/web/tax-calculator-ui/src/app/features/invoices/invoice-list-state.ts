import { ParamMap, Params } from '@angular/router';
import { InvoiceQuery, InvoiceSortField, SortDirection } from '../../core/api/models';
import { DateFilterValue, dateFilterFromParams, dateFilterToParams, resolveDateRange } from '../../shared/date-filter/date-filter-state';

export const INVOICE_SORT_FIELDS: InvoiceSortField[] = ['invoiceDate', 'paidDate', 'amount', 'invoiceNumber', 'client'];
export const PAGE_SIZES = [10, 25, 50, 100];

export interface InvoiceListState {
  dates: DateFilterValue;
  isPaid: boolean | null;
  sortBy: InvoiceSortField;
  sortDirection: SortDirection;
  page: number;
  pageSize: number;
}

function positiveInt(value: string | null, fallback: number): number {
  const parsed = Number(value);
  return Number.isInteger(parsed) && parsed > 0 ? parsed : fallback;
}

/** Reads the list state from the URL, falling back to defaults for anything missing or invalid. */
export function invoiceStateFromParams(params: ParamMap): InvoiceListState {
  const sortBy = params.get('sortBy') as InvoiceSortField;
  const pageSize = positiveInt(params.get('pageSize'), 25);
  const isPaid = params.get('isPaid');

  return {
    dates: dateFilterFromParams(params),
    isPaid: isPaid === 'true' ? true : isPaid === 'false' ? false : null,
    sortBy: INVOICE_SORT_FIELDS.includes(sortBy) ? sortBy : 'invoiceDate',
    sortDirection: params.get('sortDirection') === 'asc' ? 'asc' : 'desc',
    page: positiveInt(params.get('page'), 1),
    pageSize: PAGE_SIZES.includes(pageSize) ? pageSize : 25,
  };
}

export function invoiceStateToParams(state: Partial<InvoiceListState>): Params {
  const { dates, ...rest } = state;
  return { ...(dates ? dateFilterToParams(dates) : {}), ...rest };
}

export function toInvoiceQuery(state: InvoiceListState): InvoiceQuery {
  const { from, to } = resolveDateRange(state.dates);
  return {
    from,
    to,
    isPaid: state.isPaid,
    sortBy: state.sortBy,
    sortDirection: state.sortDirection,
    page: state.page,
    pageSize: state.pageSize,
  };
}
