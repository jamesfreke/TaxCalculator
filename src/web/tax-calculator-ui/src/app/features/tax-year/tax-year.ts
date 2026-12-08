import { CurrencyPipe } from '@angular/common';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Router } from '@angular/router';
import { applyServerErrors, errorMessage } from '../../core/api/api-error';
import { OtherIncome, OtherIncomeType, PensionContribution } from '../../core/api/models';
import { CalculationApi, OtherIncomeApi, PensionApi, ReferenceDataApi } from '../../core/api/record-apis';
import { FieldErrorPipe } from '../../shared/field-error';
import { Reveal } from '../../shared/scroll/reveal';
import { money, notGreaterThan } from '../../shared/validators';

/** Everything for one tax year besides invoices and expenses: other income, pensions, and running the calculation. */
@Component({
  selector: 'app-tax-year',
  imports: [
    CurrencyPipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatSnackBarModule,
    FieldErrorPipe,
    Reveal,
  ],
  templateUrl: './tax-year.html',
  styleUrl: './tax-year.scss',
})
export class TaxYearPage {
  private readonly fb = inject(FormBuilder);
  private readonly referenceData = inject(ReferenceDataApi);
  private readonly otherIncomeApi = inject(OtherIncomeApi);
  private readonly pensionApi = inject(PensionApi);
  private readonly calculationApi = inject(CalculationApi);
  private readonly router = inject(Router);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly taxYears = toSignal(this.referenceData.taxYears$, { initialValue: [] });
  protected readonly incomeTypes = toSignal(this.referenceData.incomeTypes$, { initialValue: [] });
  private readonly currentTaxYear = toSignal(this.referenceData.currentTaxYear$);

  protected readonly selectedYear = signal<number | null>(null);
  protected readonly otherIncome = signal<OtherIncome[]>([]);
  protected readonly pensions = signal<PensionContribution[]>([]);
  protected readonly calculating = signal(false);
  protected readonly incomeError = signal<string | null>(null);
  protected readonly pensionError = signal<string | null>(null);

  protected readonly incomeByType = computed(() =>
    this.incomeTypes()
      .map((type) => ({ type, items: this.otherIncome().filter((i) => i.type === type.type) }))
      .filter((group) => group.items.length > 0),
  );
  protected readonly pensionTotal = computed(() => this.pensions().reduce((sum, p) => sum + p.netAmountPaid, 0));

  protected readonly incomeForm = this.fb.group(
    {
      type: this.fb.nonNullable.control<OtherIncomeType>('Employment'),
      description: this.fb.control<string | null>(null, Validators.maxLength(200)),
      grossAmount: this.fb.control<number | null>(null, [Validators.required, money()]),
      taxDeducted: this.fb.control<number | null>(null, money()),
      studentLoanDeducted: this.fb.control<number | null>(null, money()),
    },
    { validators: [notGreaterThan('taxDeducted', 'grossAmount', 'aboveGross')] },
  );

  protected readonly pensionForm = this.fb.group({
    providerName: this.fb.control<string | null>(null, Validators.maxLength(200)),
    netAmountPaid: this.fb.control<number | null>(null, [Validators.required, money({ minExclusive: true })]),
  });

  private readonly selectedType = toSignal(this.incomeForm.controls.type.valueChanges, { initialValue: this.incomeForm.controls.type.value });
  protected readonly typeInfo = computed(() => this.incomeTypes().find((t) => t.type === this.selectedType()));

  constructor() {
    effect(() => {
      const current = this.currentTaxYear();
      if (current && this.selectedYear() === null) {
        this.selectYear(current.taxYearId);
      }
    });
  }

  protected selectYear(taxYearId: number): void {
    this.selectedYear.set(taxYearId);
    this.loadOtherIncome();
    this.loadPensions();
  }

  protected addIncome(): void {
    this.incomeError.set(null);
    const taxYearId = this.selectedYear();
    if (this.incomeForm.invalid || taxYearId === null) {
      this.incomeForm.markAllAsTouched();
      return;
    }

    const value = this.incomeForm.getRawValue();
    const info = this.typeInfo();
    this.otherIncomeApi
      .create({
        taxYearId,
        type: value.type,
        description: value.description || null,
        grossAmount: Number(value.grossAmount),
        taxDeducted: info?.allowsTaxDeducted ? Number(value.taxDeducted ?? 0) : 0,
        studentLoanDeducted: info?.allowsStudentLoanDeducted ? Number(value.studentLoanDeducted ?? 0) : 0,
      })
      .subscribe({
        next: () => {
          this.incomeForm.reset({ type: value.type });
          this.loadOtherIncome();
        },
        error: (error: unknown) => this.incomeError.set(applyServerErrors(this.incomeForm, error)),
      });
  }

  protected deleteIncome(income: OtherIncome): void {
    this.otherIncomeApi.delete(income.otherIncomeId).subscribe({
      next: () => this.loadOtherIncome(),
      error: (error: unknown) => this.snackBar.open(errorMessage(error), 'Dismiss'),
    });
  }

  protected addPension(): void {
    this.pensionError.set(null);
    const taxYearId = this.selectedYear();
    if (this.pensionForm.invalid || taxYearId === null) {
      this.pensionForm.markAllAsTouched();
      return;
    }

    const value = this.pensionForm.getRawValue();
    this.pensionApi
      .create({ taxYearId, providerName: value.providerName || null, netAmountPaid: Number(value.netAmountPaid) })
      .subscribe({
        next: () => {
          this.pensionForm.reset();
          this.loadPensions();
        },
        error: (error: unknown) => this.pensionError.set(applyServerErrors(this.pensionForm, error)),
      });
  }

  protected deletePension(pension: PensionContribution): void {
    this.pensionApi.delete(pension.pensionContributionId).subscribe({
      next: () => this.loadPensions(),
      error: (error: unknown) => this.snackBar.open(errorMessage(error), 'Dismiss'),
    });
  }

  protected calculate(): void {
    const taxYearId = this.selectedYear();
    if (taxYearId === null) {
      return;
    }
    this.calculating.set(true);
    this.calculationApi.calculate(taxYearId).subscribe({
      next: (calculation) => void this.router.navigate(['/calculations', calculation.taxCalculationId]),
      error: (error: unknown) => {
        this.snackBar.open(errorMessage(error), 'Dismiss');
        this.calculating.set(false);
      },
    });
  }

  private loadOtherIncome(): void {
    this.otherIncomeApi.list(this.selectedYear()!).subscribe({
      next: (items) => this.otherIncome.set(items),
      error: (error: unknown) => this.snackBar.open(errorMessage(error), 'Dismiss'),
    });
  }

  private loadPensions(): void {
    this.pensionApi.list(this.selectedYear()!).subscribe({
      next: (items) => this.pensions.set(items),
      error: (error: unknown) => this.snackBar.open(errorMessage(error), 'Dismiss'),
    });
  }
}
