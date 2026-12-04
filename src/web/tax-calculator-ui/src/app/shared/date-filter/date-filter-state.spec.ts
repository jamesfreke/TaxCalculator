import { convertToParamMap } from '@angular/router';
import { ALL_DATES, dateFilterFromParams, dateFilterToParams, resolveDateRange } from './date-filter-state';

describe('date filter state', () => {
  it('defaults to all dates', () => {
    expect(dateFilterFromParams(convertToParamMap({}))).toEqual(ALL_DATES);
  });

  it('ignores invalid values from the URL', () => {
    const value = dateFilterFromParams(convertToParamMap({ preset: 'weekly', taxYear: 'abc', from: '01/05/2026' }));
    expect(value).toEqual(ALL_DATES);
  });

  it('resolves a month to its first and last day', () => {
    expect(resolveDateRange({ ...ALL_DATES, preset: 'month', month: '2026-02' })).toEqual({ from: '2026-02-01', to: '2026-02-28' });
  });

  it('resolves a tax year', () => {
    expect(resolveDateRange({ ...ALL_DATES, preset: 'taxYear', taxYear: 2025 })).toEqual({ from: '2025-04-06', to: '2026-04-05' });
  });

  it('passes a custom range through, open-ended if needed', () => {
    expect(resolveDateRange({ ...ALL_DATES, preset: 'custom', from: '2026-01-01', to: null })).toEqual({ from: '2026-01-01', to: null });
  });

  it('all dates has no bounds', () => {
    expect(resolveDateRange({ ...ALL_DATES, month: '2026-02' })).toEqual({ from: null, to: null });
  });

  it('only writes params that apply to the preset', () => {
    expect(dateFilterToParams({ preset: 'month', month: '2026-05', taxYear: 2026, from: '2026-01-01', to: '2026-02-01' })).toEqual({
      preset: 'month',
      month: '2026-05',
      taxYear: null,
      from: null,
      to: null,
    });
  });

  it('round-trips through the URL', () => {
    const value = { preset: 'custom' as const, month: null, taxYear: null, from: '2026-01-01', to: '2026-03-31' };
    expect(dateFilterFromParams(convertToParamMap(dateFilterToParams(value)))).toEqual(value);
  });
});
