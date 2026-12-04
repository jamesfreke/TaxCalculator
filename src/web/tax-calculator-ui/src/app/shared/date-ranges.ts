export interface DateRange {
  from: string;
  to: string;
}

const pad = (value: number) => String(value).padStart(2, '0');

/** yyyy-MM-dd in local time (not UTC, which would shift dates near midnight). */
export function toIsoDate(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

/** First to last day of a month; monthIndex is 0-based like Date. */
export function monthRange(year: number, monthIndex: number): DateRange {
  const lastDay = new Date(year, monthIndex + 1, 0).getDate();
  return { from: `${year}-${pad(monthIndex + 1)}-01`, to: `${year}-${pad(monthIndex + 1)}-${pad(lastDay)}` };
}

/** "2026-05" from a month input. */
export function monthRangeFromInput(value: string): DateRange | null {
  const match = /^(\d{4})-(\d{2})$/.exec(value);
  return match ? monthRange(Number(match[1]), Number(match[2]) - 1) : null;
}

/** UK tax years run 6 April to 5 April. */
export function taxYearRange(startYear: number): DateRange {
  return { from: `${startYear}-04-06`, to: `${startYear + 1}-04-05` };
}

export function taxYearStartFor(date: Date): number {
  const year = date.getFullYear();
  const beforeSixthApril = date.getMonth() < 3 || (date.getMonth() === 3 && date.getDate() < 6);
  return beforeSixthApril ? year - 1 : year;
}
