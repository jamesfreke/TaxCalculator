import { registerLocaleData } from '@angular/common';
import localeEnGb from '@angular/common/locales/en-GB';
import { DEFAULT_CURRENCY_CODE, LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { CALCULATION } from '../../testing/test-data';
import { CalculationResult } from './calculation-result';

registerLocaleData(localeEnGb);

describe('CalculationResult', () => {
  async function render(calculation = CALCULATION): Promise<HTMLElement> {
    TestBed.configureTestingModule({
      imports: [CalculationResult],
      providers: [
        { provide: LOCALE_ID, useValue: 'en-GB' },
        { provide: DEFAULT_CURRENCY_CODE, useValue: 'GBP' },
      ],
    });
    const fixture = TestBed.createComponent(CalculationResult);
    fixture.componentRef.setInput('calculation', calculation);
    await fixture.whenStable();
    return fixture.nativeElement;
  }

  it('shows the amount due and payments on account', async () => {
    const element = await render();

    expect(element.querySelector('[data-testid="amount-due"]')?.textContent).toContain('£7,131.80');
    expect(element.textContent).toContain('two payments on account of £3,565.90');
  });

  it('groups the breakdown by tax', async () => {
    const element = await render();

    const headings = [...element.querySelectorAll('.breakdown h3')].map((h) => h.textContent?.trim());
    expect(headings).toEqual(['Income tax: earnings', 'Class 4 National Insurance']);
  });

  it('shows a repayment when PAYE covered more than the bill', async () => {
    const element = await render({ ...CALCULATION, amountDue: -250, paymentOnAccount: 0 });

    expect(element.textContent).toContain('Repayment due to you');
    expect(element.querySelector('[data-testid="amount-due"]')?.textContent).toContain('£250.00');
  });

  it('lists warnings', async () => {
    const element = await render({
      ...CALCULATION,
      warnings: [{ code: 'CLASS2_VOLUNTARY_AVAILABLE', message: 'You can choose to pay voluntary Class 2.' }],
    });

    expect(element.querySelector('.warnings')?.textContent).toContain('voluntary Class 2');
  });
});
