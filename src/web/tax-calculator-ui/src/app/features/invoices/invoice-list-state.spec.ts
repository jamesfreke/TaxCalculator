import { convertToParamMap } from '@angular/router';
import { invoiceStateFromParams, invoiceStateToParams, toInvoiceQuery } from './invoice-list-state';

describe('invoice list state', () => {
  it('uses newest-first defaults', () => {
    const state = invoiceStateFromParams(convertToParamMap({}));
    expect(toInvoiceQuery(state)).toEqual({
      from: null,
      to: null,
      isPaid: null,
      sortBy: 'invoiceDate',
      sortDirection: 'desc',
      page: 1,
      pageSize: 25,
    });
  });

  it('builds a month query sorted by largest amount', () => {
    const state = invoiceStateFromParams(
      convertToParamMap({ preset: 'month', month: '2026-05', sortBy: 'amount', sortDirection: 'desc' }),
    );
    expect(toInvoiceQuery(state)).toMatchObject({ from: '2026-05-01', to: '2026-05-31', sortBy: 'amount', sortDirection: 'desc' });
  });

  it('builds a custom range query', () => {
    const state = invoiceStateFromParams(convertToParamMap({ preset: 'custom', from: '2026-04-06', to: '2026-06-30' }));
    expect(toInvoiceQuery(state)).toMatchObject({ from: '2026-04-06', to: '2026-06-30' });
  });

  it('reads the paid filter', () => {
    expect(invoiceStateFromParams(convertToParamMap({ isPaid: 'false' })).isPaid).toBe(false);
    expect(invoiceStateFromParams(convertToParamMap({ isPaid: 'true' })).isPaid).toBe(true);
    expect(invoiceStateFromParams(convertToParamMap({ isPaid: 'maybe' })).isPaid).toBeNull();
  });

  it('falls back to defaults for tampered values', () => {
    const state = invoiceStateFromParams(convertToParamMap({ sortBy: 'InvoiceId; DROP TABLE', page: '-3', pageSize: '5000' }));
    expect(state).toMatchObject({ sortBy: 'invoiceDate', page: 1, pageSize: 25 });
  });

  it('writes date filters and other state as query params', () => {
    expect(
      invoiceStateToParams({
        dates: { preset: 'taxYear', taxYear: 2026, month: null, from: null, to: null },
        page: 1,
      }),
    ).toEqual({ preset: 'taxYear', taxYear: 2026, month: null, from: null, to: null, page: 1 });
  });
});
