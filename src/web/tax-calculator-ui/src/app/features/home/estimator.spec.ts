import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { LOCALE_ID, DEFAULT_CURRENCY_CODE } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeEnGb from '@angular/common/locales/en-GB';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CALCULATION, flushReferenceData } from '../../testing/test-data';
import { Estimator } from './estimator';

registerLocaleData(localeEnGb);

describe('Estimator', () => {
  let fixture: ComponentFixture<Estimator>;
  let component: Estimator;
  let http: HttpTestingController;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [Estimator],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: LOCALE_ID, useValue: 'en-GB' },
        { provide: DEFAULT_CURRENCY_CODE, useValue: 'GBP' },
      ],
    });
    fixture = TestBed.createComponent(Estimator);
    component = fixture.componentInstance;
    http = TestBed.inject(HttpTestingController);
    flushReferenceData(http);
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  const form = () => component['form'];

  it('defaults to the current tax year', () => {
    expect(form().controls.taxYearId.value).toBe(2026);
  });

  it('does not call the API when the form is invalid', () => {
    component['submit']();

    http.expectNone('/api/estimate');
    expect(form().controls.region.touched).toBe(true);
    expect(form().controls.tradingIncome.hasError('required')).toBe(true);
  });

  it('rejects fractional pence and negative amounts before sending', () => {
    form().patchValue({ region: 'RestOfUk', tradingIncome: 100.005, allowableExpenses: -1 });

    expect(form().controls.tradingIncome.hasError('wholePence')).toBe(true);
    expect(form().controls.allowableExpenses.hasError('min')).toBe(true);
  });

  it('sends the estimate and shows the result', async () => {
    form().patchValue({ region: 'Scotland', tradingIncome: 50000, allowableExpenses: 10000 });
    component['togglePlan']('Plan2', true);
    component['addOtherIncome']();
    component['otherIncome'].at(0).patchValue({ type: 'Employment', grossAmount: 5000, taxDeducted: 100 });

    component['submit']();

    const request = http.expectOne('/api/estimate');
    expect(request.request.body).toEqual({
      taxYearId: 2026,
      region: 'Scotland',
      tradingIncome: 50000,
      allowableExpenses: 10000,
      pensionContributionsNet: 0,
      studentLoanPlans: ['Plan2'],
      otherIncome: [{ type: 'Employment', grossAmount: 5000, taxDeducted: 100, studentLoanDeducted: 0 }],
    });
    request.flush(CALCULATION);
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('[data-testid="amount-due"]')?.textContent).toContain('£7,131.80');
    expect(element.querySelector('[data-testid="income-tax"]')?.textContent).toContain('£5,486.00');
  });

  it('clears deductions that do not apply when the income type changes', () => {
    component['addOtherIncome']();
    const row = component['otherIncome'].at(0);
    row.patchValue({ type: 'Dividends', grossAmount: 1000, taxDeducted: 50 });

    component['typeChanged'](row);

    expect(row.controls.taxDeducted.value).toBeNull();
  });

  it('flags tax deducted above the gross amount', () => {
    component['addOtherIncome']();
    const row = component['otherIncome'].at(0);
    row.patchValue({ grossAmount: 100, taxDeducted: 150 });

    expect(row.controls.taxDeducted.hasError('aboveGross')).toBe(true);
  });

  it('shows server validation errors on the matching fields', async () => {
    form().patchValue({ region: 'RestOfUk', tradingIncome: 1000 });
    component['submit']();

    http.expectOne('/api/estimate').flush(
      { status: 400, errors: { tradingIncome: ['Trading Income must be less than or equal to 10000000.'] } },
      { status: 400, statusText: 'Bad Request' },
    );

    expect(form().controls.tradingIncome.getError('server')).toBe('Trading Income must be less than or equal to 10000000.');
  });
});
