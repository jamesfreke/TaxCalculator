import { monthRange, monthRangeFromInput, taxYearRange, taxYearStartFor, toIsoDate } from './date-ranges';

describe('date ranges', () => {
  it('formats local dates without shifting to UTC', () => {
    expect(toIsoDate(new Date(2026, 0, 5, 23, 59))).toBe('2026-01-05');
  });

  it.each([
    [2026, 1, { from: '2026-02-01', to: '2026-02-28' }],
    [2028, 1, { from: '2028-02-01', to: '2028-02-29' }],
    [2026, 11, { from: '2026-12-01', to: '2026-12-31' }],
  ])('month range %i/%i', (year, month, expected) => {
    expect(monthRange(year, month)).toEqual(expected);
  });

  it('reads month input values', () => {
    expect(monthRangeFromInput('2026-05')).toEqual({ from: '2026-05-01', to: '2026-05-31' });
    expect(monthRangeFromInput('nonsense')).toBeNull();
  });

  it('tax years run 6 April to 5 April', () => {
    expect(taxYearRange(2026)).toEqual({ from: '2026-04-06', to: '2027-04-05' });
  });

  it.each([
    [new Date(2026, 3, 5), 2025],
    [new Date(2026, 3, 6), 2026],
    [new Date(2026, 11, 4), 2026],
    [new Date(2027, 0, 15), 2026],
  ])('tax year for %s starts in %i', (date, expected) => {
    expect(taxYearStartFor(date)).toBe(expected);
  });
});
