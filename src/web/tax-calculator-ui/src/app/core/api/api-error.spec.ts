import { HttpErrorResponse } from '@angular/common/http';
import { FormArray, FormControl, FormGroup } from '@angular/forms';
import { applyServerErrors, errorMessage, toControlPath } from './api-error';
import { toHttpParams } from './http-params';

const validationError = (errors: Record<string, string[]>, status = 400) =>
  new HttpErrorResponse({ status, error: { title: 'One or more validation errors occurred.', status, errors } });

describe('api errors', () => {
  it('converts indexed API paths to form paths', () => {
    expect(toControlPath('otherIncome[0].taxDeducted')).toBe('otherIncome.0.taxDeducted');
    expect(toControlPath('amount')).toBe('amount');
  });

  it('places field errors on the matching controls', () => {
    const form = new FormGroup({
      invoiceNumber: new FormControl('INV-1'),
      otherIncome: new FormArray([new FormGroup({ taxDeducted: new FormControl(5) })]),
    });

    const unplaced = applyServerErrors(
      form,
      validationError({
        invoiceNumber: ['You already have an invoice with this number.'],
        'otherIncome[0].taxDeducted': ['Tax deducted only applies to employment, pension or other income.'],
      }, 409),
    );

    expect(unplaced).toBeNull();
    expect(form.get('invoiceNumber')!.errors).toEqual({ server: 'You already have an invoice with this number.' });
    expect(form.get('invoiceNumber')!.touched).toBe(true);
    expect(form.get('otherIncome.0.taxDeducted')!.hasError('server')).toBe(true);
  });

  it('returns messages for fields the form does not have', () => {
    const form = new FormGroup({ amount: new FormControl(1) });
    expect(applyServerErrors(form, validationError({ taxYearId: ['Tax year not supported.'] }))).toBe('Tax year not supported.');
  });

  it('returns the detail of a non-validation problem', () => {
    const error = new HttpErrorResponse({ status: 401, error: { title: 'Unauthorized', detail: 'Email or password is incorrect.' } });
    expect(applyServerErrors(new FormGroup({}), error)).toBe('Email or password is incorrect.');
  });

  it('explains a network failure', () => {
    expect(applyServerErrors(new FormGroup({}), new HttpErrorResponse({ status: 0 }))).toContain('Cannot reach the server');
  });

  it('errorMessage picks the first field message', () => {
    expect(errorMessage(validationError({ name: ['Taken'] }))).toBe('Taken');
  });

  it('toHttpParams drops empty values', () => {
    const params = toHttpParams({ from: '2026-05-01', to: null, clientId: undefined, isPaid: false, sortBy: '' });
    expect(params.keys()).toEqual(['from', 'isPaid']);
    expect(params.get('isPaid')).toBe('false');
  });
});
