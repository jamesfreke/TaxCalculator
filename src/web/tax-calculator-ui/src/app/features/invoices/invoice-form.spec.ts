import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { InvoiceForm } from './invoice-form';

describe('InvoiceForm', () => {
  let fixture: ComponentFixture<InvoiceForm>;
  let http: HttpTestingController;
  let navigate: ReturnType<typeof vi.spyOn>;

  async function create(id?: string): Promise<InvoiceForm> {
    TestBed.configureTestingModule({
      imports: [InvoiceForm],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    fixture = TestBed.createComponent(InvoiceForm);
    if (id) {
      fixture.componentRef.setInput('id', id);
    }
    http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/clients').flush([{ clientId: 3, name: 'Acme', email: null }]);
    await fixture.whenStable();
    return fixture.componentInstance;
  }

  afterEach(() => http.verify());

  it('requires a number and a positive amount', async () => {
    const component = await create();
    component['submit']();

    http.expectNone('/api/invoices');
    expect(component['form'].controls.invoiceNumber.hasError('required')).toBe(true);
    expect(component['form'].controls.amount.hasError('required')).toBe(true);

    component['form'].controls.amount.setValue(0);
    expect(component['form'].controls.amount.hasError('moreThan')).toBe(true);
  });

  it('checks VAT against the amount and due date against the invoice date', async () => {
    const component = await create();
    component['form'].patchValue({ amount: 100, vatAmount: 120, invoiceDate: '2026-05-10', dueDate: '2026-05-01' });

    expect(component['form'].controls.vatAmount.hasError('vatAboveAmount')).toBe(true);
    expect(component['form'].controls.dueDate.hasError('dueBeforeInvoice')).toBe(true);
  });

  it('creates an invoice and returns to the list', async () => {
    const component = await create();
    component['form'].patchValue({ invoiceNumber: 'INV-1', clientId: 3, invoiceDate: '2026-05-01', amount: 1500, paidDate: '' });

    component['submit']();

    const request = http.expectOne('/api/invoices');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toMatchObject({ invoiceNumber: 'INV-1', clientId: 3, amount: 1500, vatAmount: 0, paidDate: null });
    request.flush({ invoiceId: 9 });
    expect(navigate).toHaveBeenCalledWith('/invoices');
  });

  it('loads and updates an existing invoice', async () => {
    const component = await create('9');
    http.expectOne('/api/invoices/9').flush({
      invoiceId: 9, clientId: null, clientName: null, invoiceNumber: 'INV-9', description: null,
      invoiceDate: '2026-05-01', dueDate: null, paidDate: null, amount: 250, vatAmount: 0,
    });
    expect(component['form'].controls.invoiceNumber.value).toBe('INV-9');

    component['submit']();

    expect(http.expectOne('/api/invoices/9').request.method).toBe('PUT');
  });

  it('shows a duplicate number conflict on the field', async () => {
    const component = await create();
    component['form'].patchValue({ invoiceNumber: 'INV-1', invoiceDate: '2026-05-01', amount: 100 });
    component['submit']();

    http.expectOne('/api/invoices').flush(
      { status: 409, errors: { invoiceNumber: ['You already have an invoice with this number.'] } },
      { status: 409, statusText: 'Conflict' },
    );

    expect(component['form'].controls.invoiceNumber.getError('server')).toBe('You already have an invoice with this number.');
    expect(navigate).not.toHaveBeenCalled();
  });
});
