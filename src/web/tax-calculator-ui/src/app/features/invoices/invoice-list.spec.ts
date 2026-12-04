import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { DEFAULT_CURRENCY_CODE, LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { flushReferenceData } from '../../testing/test-data';
import { InvoiceList } from './invoice-list';

describe('InvoiceList', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: 'invoices', component: InvoiceList }]),
        { provide: LOCALE_ID, useValue: 'en-GB' },
        { provide: DEFAULT_CURRENCY_CODE, useValue: 'GBP' },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create();
  });

  afterEach(() => http.verify());

  const page = (amounts: number[]) => ({
    items: amounts.map((amount, i) => ({
      invoiceId: i + 1, clientId: null, clientName: null, invoiceNumber: `INV-${i + 1}`, description: null,
      invoiceDate: '2026-05-01', dueDate: null, paidDate: null, amount, vatAmount: 0,
    })),
    page: 1, pageSize: 25, totalCount: amounts.length, totalAmount: amounts.reduce((a, b) => a + b, 0),
  });

  it('queries the API from the URL filters', async () => {
    await harness.navigateByUrl('/invoices?preset=month&month=2026-05&sortBy=amount&sortDirection=desc');
    flushReferenceData(http);

    const request = http.expectOne((r) => r.url === '/api/invoices');
    expect(request.request.params.get('from')).toBe('2026-05-01');
    expect(request.request.params.get('to')).toBe('2026-05-31');
    expect(request.request.params.get('sortBy')).toBe('amount');
    request.flush(page([1200, 300]));
    await harness.fixture.whenStable();

    expect(harness.routeNativeElement?.querySelector('[data-testid="summary"]')?.textContent).toContain('£1,500.00');
  });

  it('"Largest first" sorts by amount and goes back to page 1', async () => {
    const component = await harness.navigateByUrl('/invoices?page=3', InvoiceList);
    flushReferenceData(http);
    http.expectOne((r) => r.url === '/api/invoices').flush(page([]));

    component['largestFirst']();
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/invoices?page=1&sortBy=amount&sortDirection=desc');
    const request = http.expectOne((r) => r.url === '/api/invoices');
    expect(request.request.params.get('sortBy')).toBe('amount');
    request.flush(page([]));
  });
});
