import { FormControl, FormGroup } from '@angular/forms';
import { errorMessage, money, notBefore, notGreaterThan, notInFuture, wholePence } from './validators';

describe('validators', () => {
  describe('wholePence', () => {
    it.each([null, '', 0, 10, 10.5, 10.99, 0.29, 1234567.89])('accepts %s', (value) => {
      expect(wholePence(new FormControl(value))).toBeNull();
    });

    it.each([10.001, 0.123, 'abc'])('rejects %s', (value) => {
      expect(wholePence(new FormControl(value))).toEqual({ wholePence: true });
    });
  });

  describe('money', () => {
    it('allows zero by default', () => {
      expect(money()(new FormControl(0))).toBeNull();
    });

    it('rejects negatives', () => {
      expect(money()(new FormControl(-1))).toHaveProperty('min');
    });

    it('rejects zero when the minimum is exclusive', () => {
      expect(money({ minExclusive: true })(new FormControl(0))).toHaveProperty('moreThan');
      expect(money({ minExclusive: true })(new FormControl(0.01))).toBeNull();
    });

    it('rejects amounts over £10m', () => {
      expect(money()(new FormControl(10_000_000.01))).toHaveProperty('max');
    });

    it('leaves empty values to Validators.required', () => {
      expect(money({ minExclusive: true })(new FormControl(null))).toBeNull();
    });
  });

  describe('notInFuture', () => {
    const today = () => new Date(2026, 11, 4);

    it.each(['2026-12-04', '2026-01-01', '', null])('accepts %s', (value) => {
      expect(notInFuture(today)(new FormControl(value))).toBeNull();
    });

    it('rejects tomorrow', () => {
      expect(notInFuture(today)(new FormControl('2026-12-05'))).toEqual({ future: true });
    });
  });

  describe('notGreaterThan', () => {
    const group = (vat: number | null, amount: number | null) =>
      new FormGroup(
        { vat: new FormControl(vat), amount: new FormControl(amount) },
        { validators: notGreaterThan('vat', 'amount', 'vatAboveAmount') },
      );

    it('flags the smaller field when it exceeds the limit', () => {
      expect(group(200, 100).controls.vat.errors).toEqual({ vatAboveAmount: true });
    });

    it('clears the error once fixed, keeping other errors', () => {
      const form = group(200, 100);
      form.controls.vat.setErrors({ ...form.controls.vat.errors, server: 'x' });
      form.controls.amount.setValue(300);
      expect(form.controls.vat.errors).toEqual({ server: 'x' });
    });

    it('ignores the check when the limit is not a positive amount', () => {
      expect(group(200, 0).controls.vat.errors).toBeNull();
    });
  });

  describe('notBefore', () => {
    it('flags a date before the earliest date', () => {
      const form = new FormGroup(
        { from: new FormControl('2026-05-10'), to: new FormControl('2026-05-01') },
        { validators: notBefore('to', 'from', 'toBeforeFrom') },
      );
      expect(form.controls.to.errors).toEqual({ toBeforeFrom: true });
    });
  });

  describe('errorMessage', () => {
    it('returns null for a valid control', () => {
      expect(errorMessage(new FormControl('x'))).toBeNull();
    });

    it('prefers the server message', () => {
      const control = new FormControl('');
      control.setErrors({ required: true, server: 'You already have an invoice with this number.' });
      expect(errorMessage(control)).toBe('You already have an invoice with this number.');
    });

    it('describes standard errors', () => {
      const control = new FormControl('');
      control.setErrors({ minlength: { requiredLength: 12, actualLength: 3 } });
      expect(errorMessage(control)).toBe('Must be at least 12 characters');
    });
  });
});
