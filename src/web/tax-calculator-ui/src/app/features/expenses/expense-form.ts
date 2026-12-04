import { CurrencyPipe } from '@angular/common';
import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import { applyServerErrors, errorMessage } from '../../core/api/api-error';
import { ExpenseRequest } from '../../core/api/models';
import { ExpenseApi, ReferenceDataApi } from '../../core/api/record-apis';
import { toIsoDate } from '../../shared/date-ranges';
import { FieldErrorPipe } from '../../shared/field-error';
import { money, notInFuture, wholePence } from '../../shared/validators';

@Component({
  selector: 'app-expense-form',
  imports: [
    CurrencyPipe,
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    FieldErrorPipe,
  ],
  templateUrl: './expense-form.html',
})
export class ExpenseForm implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly expenseApi = inject(ExpenseApi);
  private readonly router = inject(Router);

  readonly id = input<string>();

  protected readonly categories = toSignal(inject(ReferenceDataApi).expenseCategories$, { initialValue: [] });
  protected readonly saving = signal(false);
  protected readonly formError = signal<string | null>(null);

  protected readonly form = this.fb.group({
    expenseCategoryId: this.fb.control<number | null>(null, Validators.required),
    expenseDate: this.fb.nonNullable.control(toIsoDate(new Date()), [Validators.required, notInFuture()]),
    supplier: this.fb.control<string | null>(null, Validators.maxLength(200)),
    description: this.fb.control<string | null>(null, Validators.maxLength(500)),
    amount: this.fb.control<number | null>(null, [Validators.required, money({ minExclusive: true })]),
    businessUsePercent: this.fb.control<number | null>(100, [Validators.required, Validators.min(0), Validators.max(100), wholePence]),
  });

  private readonly value = toSignal(this.form.valueChanges, { initialValue: this.form.value });

  protected readonly selectedCategory = computed(() =>
    this.categories().find((c) => c.expenseCategoryId === this.value().expenseCategoryId),
  );

  /** Live preview of what will count towards the tax calculation. */
  protected readonly allowablePreview = computed(() => {
    const { amount, businessUsePercent } = this.value();
    const allowable = this.selectedCategory()?.isAllowable ?? true;
    return allowable ? (Number(amount) || 0) * (Number(businessUsePercent) || 0) / 100 : 0;
  });

  protected get isEdit(): boolean {
    return !!this.id();
  }

  ngOnInit(): void {
    const id = Number(this.id());
    if (id) {
      this.expenseApi.get(id).subscribe({
        next: (expense) => this.form.patchValue(expense),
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
    const request: ExpenseRequest = {
      ...value,
      expenseCategoryId: value.expenseCategoryId!,
      amount: Number(value.amount),
      businessUsePercent: Number(value.businessUsePercent),
    };

    this.saving.set(true);
    const save$ = this.isEdit ? this.expenseApi.update(Number(this.id()), request) : this.expenseApi.create(request);
    save$.subscribe({
      next: () => void this.router.navigateByUrl('/expenses'),
      error: (error: unknown) => {
        this.formError.set(applyServerErrors(this.form, error));
        this.saving.set(false);
      },
    });
  }
}
