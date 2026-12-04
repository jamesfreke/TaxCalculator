import { Component, inject, input, OnInit, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import { applyServerErrors, errorMessage } from '../../core/api/api-error';
import { InvoiceRequest } from '../../core/api/models';
import { ClientApi, InvoiceApi } from '../../core/api/record-apis';
import { toIsoDate } from '../../shared/date-ranges';
import { FieldErrorPipe } from '../../shared/field-error';
import { money, notBefore, notGreaterThan, notInFuture } from '../../shared/validators';

@Component({
  selector: 'app-invoice-form',
  imports: [ReactiveFormsModule, RouterLink, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, FieldErrorPipe],
  templateUrl: './invoice-form.html',
})
export class InvoiceForm implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly invoiceApi = inject(InvoiceApi);
  private readonly router = inject(Router);

  /** Route parameter; absent for a new invoice. */
  readonly id = input<string>();

  protected readonly clients = toSignal(inject(ClientApi).list(), { initialValue: [] });
  protected readonly saving = signal(false);
  protected readonly formError = signal<string | null>(null);

  protected readonly form = this.fb.group(
    {
      invoiceNumber: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(50)]),
      clientId: this.fb.control<number | null>(null),
      description: this.fb.control<string | null>(null, Validators.maxLength(500)),
      invoiceDate: this.fb.nonNullable.control(toIsoDate(new Date()), Validators.required),
      dueDate: this.fb.control<string | null>(null),
      paidDate: this.fb.control<string | null>(null, notInFuture()),
      amount: this.fb.control<number | null>(null, [Validators.required, money({ minExclusive: true })]),
      vatAmount: this.fb.control<number | null>(0, money()),
    },
    {
      validators: [
        notGreaterThan('vatAmount', 'amount', 'vatAboveAmount'),
        notBefore('dueDate', 'invoiceDate', 'dueBeforeInvoice'),
      ],
    },
  );

  protected get isEdit(): boolean {
    return !!this.id();
  }

  ngOnInit(): void {
    const id = Number(this.id());
    if (id) {
      this.invoiceApi.get(id).subscribe({
        next: (invoice) => this.form.patchValue(invoice),
        error: (error: unknown) => this.formError.set(errorMessage(error)),
      });
    }
  }

  protected submit(): void {
    this.formError.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const request: InvoiceRequest = {
      ...value,
      dueDate: value.dueDate || null,
      paidDate: value.paidDate || null,
      amount: Number(value.amount),
      vatAmount: Number(value.vatAmount ?? 0),
    };

    this.saving.set(true);
    const save$ = this.isEdit ? this.invoiceApi.update(Number(this.id()), request) : this.invoiceApi.create(request);
    save$.subscribe({
      next: () => void this.router.navigateByUrl('/invoices'),
      error: (error: unknown) => {
        this.formError.set(applyServerErrors(this.form, error));
        this.saving.set(false);
      },
    });
  }
}
