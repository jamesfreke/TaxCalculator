import { ParamMap, Params } from '@angular/router';
import { DateRange, monthRangeFromInput, taxYearRange } from '../date-ranges';

export type DatePreset = 'all' | 'month' | 'taxYear' | 'custom';

/** Filter state as it appears in the URL, so a filtered view can be bookmarked and survives a reload. */
export interface DateFilterValue {
  preset: DatePreset;
  /** yyyy-MM, for the month preset. */
  month: string | null;
  /** Start year, for the tax year preset. */
  taxYear: number | null;
  from: string | null;
  to: string | null;
}

export const ALL_DATES: DateFilterValue = { preset: 'all', month: null, taxYear: null, from: null, to: null };

const PRESETS: DatePreset[] = ['all', 'month', 'taxYear', 'custom'];
const ISO_DATE = /^\d{4}-\d{2}-\d{2}$/;

export function dateFilterFromParams(params: ParamMap): DateFilterValue {
  const preset = params.get('preset') as DatePreset;
  const taxYear = Number(params.get('taxYear'));
  const from = params.get('from');
  const to = params.get('to');

  return {
    preset: PRESETS.includes(preset) ? preset : 'all',
    month: params.get('month'),
    taxYear: Number.isInteger(taxYear) && taxYear > 2000 ? taxYear : null,
    from: from && ISO_DATE.test(from) ? from : null,
    to: to && ISO_DATE.test(to) ? to : null,
  };
}

/** Query params for the filter; values that do not apply to the preset are nulled so they leave the URL. */
export function dateFilterToParams(value: DateFilterValue): Params {
  return {
    preset: value.preset === 'all' ? null : value.preset,
    month: value.preset === 'month' ? value.month : null,
    taxYear: value.preset === 'taxYear' ? value.taxYear : null,
    from: value.preset === 'custom' ? value.from : null,
    to: value.preset === 'custom' ? value.to : null,
  };
}

/** The date range the API should filter by; nulls mean unbounded. */
export function resolveDateRange(value: DateFilterValue): { from: string | null; to: string | null } {
  let range: DateRange | null = null;
  switch (value.preset) {
    case 'month':
      range = value.month ? monthRangeFromInput(value.month) : null;
      break;
    case 'taxYear':
      range = value.taxYear ? taxYearRange(value.taxYear) : null;
      break;
    case 'custom':
      return { from: value.from, to: value.to };
  }
  return { from: range?.from ?? null, to: range?.to ?? null };
}
