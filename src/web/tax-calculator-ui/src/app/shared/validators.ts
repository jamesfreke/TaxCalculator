import { AbstractControl, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { toIsoDate } from './date-ranges';

// Simple client-side checks that mirror the API's FluentValidation rules. The API always validates again.

export const MAX_AMOUNT = 10_000_000;
export const MIN_PASSWORD_LENGTH = 12;

const isEmpty = (value: unknown) => value === null || value === undefined || value === '';

/** At most two decimal places, i.e. whole pence. */
export const wholePence: ValidatorFn = (control) => {
  if (isEmpty(control.value)) {
    return null;
  }
  const pence = Number(control.value) * 100;
  // Tolerance absorbs floating point noise such as 0.29 * 100 = 28.999999999999996.
  return Number.isFinite(pence) && Math.abs(pence - Math.round(pence)) < 1e-6 ? null : { wholePence: true };
};

/** Money: a number of whole pence between the bounds. Use minExclusive for "must be more than £0". */
export function money(options: { min?: number; minExclusive?: boolean } = {}): ValidatorFn {
  const min = options.min ?? 0;
  return Validators.compose([
    wholePence,
    Validators.max(MAX_AMOUNT),
    options.minExclusive
      ? (control: AbstractControl) => (isEmpty(control.value) || Number(control.value) > min ? null : { moreThan: { min } })
      : Validators.min(min),
  ])!;
}

/** For yyyy-MM-dd values from date inputs. */
export function notInFuture(today: () => Date = () => new Date()): ValidatorFn {
  return (control) => (isEmpty(control.value) || control.value <= toIsoDate(today()) ? null : { future: true });
}

/**
 * Group-level check that one field is not greater than another (e.g. VAT vs amount). The error is placed on the
 * smaller field so it shows next to it, and cleared again once the values are valid.
 */
export function notGreaterThan(field: string, limitField: string, errorKey: string): ValidatorFn {
  return (group) => {
    const control = group.get(field);
    const value = group.get(field)?.value;
    const limit = group.get(limitField)?.value;
    const invalid = !isEmpty(value) && !isEmpty(limit) && Number(limit) > 0 && Number(value) > Number(limit);
    setOrClear(control, errorKey, invalid);
    return null;
  };
}

/** Group-level check that a date is on or after another (e.g. due date vs invoice date, "to" vs "from"). */
export function notBefore(field: string, earliestField: string, errorKey: string): ValidatorFn {
  return (group) => {
    const control = group.get(field);
    const value = control?.value;
    const earliest = group.get(earliestField)?.value;
    setOrClear(control, errorKey, !isEmpty(value) && !isEmpty(earliest) && value < earliest);
    return null;
  };
}

function setOrClear(control: AbstractControl | null, key: string, invalid: boolean): void {
  if (!control) {
    return;
  }
  const { [key]: _existing, ...others } = control.errors ?? {};
  if (invalid) {
    control.setErrors({ ...others, [key]: true });
  } else if (_existing !== undefined) {
    control.setErrors(Object.keys(others).length ? others : null);
  }
}

const MESSAGES: Record<string, (error: any) => string> = {
  required: () => 'Required',
  email: () => 'Enter a valid email address',
  minlength: (e) => `Must be at least ${e.requiredLength} characters`,
  maxlength: (e) => `Must be ${e.requiredLength} characters or fewer`,
  min: (e) => `Must be at least ${e.min}`,
  max: (e) => `Must be no more than ${e.max.toLocaleString('en-GB')}`,
  moreThan: (e) => `Must be more than ${e.min}`,
  wholePence: () => 'Use no more than 2 decimal places',
  future: () => 'Cannot be in the future',
  vatAboveAmount: () => 'VAT cannot be more than the amount',
  dueBeforeInvoice: () => 'Cannot be before the invoice date',
  toBeforeFrom: () => "Must be on or after the 'from' date",
  aboveGross: () => 'Cannot be more than the gross amount',
  server: (message: string) => message,
};

/** The message to show for a control's first error, or null when it is valid. */
export function errorMessage(control: AbstractControl | null): string | null {
  if (!control?.errors) {
    return null;
  }
  // Prefer the API's own wording when it rejected the value.
  const key = 'server' in control.errors ? 'server' : Object.keys(control.errors)[0];
  return MESSAGES[key]?.(control.errors[key]) ?? 'Invalid value';
}
