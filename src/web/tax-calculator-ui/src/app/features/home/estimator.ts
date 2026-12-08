import { DOCUMENT } from '@angular/common';
import { afterNextRender, Component, DestroyRef, ElementRef, inject, Injector, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormArray, FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatRadioModule } from '@angular/material/radio';
import { MatSelectModule } from '@angular/material/select';
import { applyServerErrors } from '../../core/api/api-error';
import {
  EstimateRequest,
  OtherIncomeType,
  StudentLoanPlan,
  TAX_REGIONS,
  TaxCalculation,
  TaxRegion,
} from '../../core/api/models';
import { CalculationApi, ReferenceDataApi } from '../../core/api/record-apis';
import { AuthStore } from '../../core/auth/auth-store';
import { CalculationResult } from '../../shared/calculation-result/calculation-result';
import { FieldErrorPipe } from '../../shared/field-error';
import { prefersReducedMotion } from '../../shared/scroll/page-scroll';
import { money, notGreaterThan } from '../../shared/validators';

type OtherIncomeRow = FormGroup<{
  type: FormControl<OtherIncomeType>;
  grossAmount: FormControl<number | null>;
  taxDeducted: FormControl<number | null>;
  studentLoanDeducted: FormControl<number | null>;
}>;

@Component({
  selector: 'app-estimator',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    MatRadioModule,
    MatSelectModule,
    CalculationResult,
    FieldErrorPipe,
  ],
  templateUrl: './estimator.html',
  styleUrl: './estimator.scss',
})
export class Estimator {
  private readonly fb = inject(FormBuilder);
  private readonly calculationApi = inject(CalculationApi);
  private readonly referenceData = inject(ReferenceDataApi);
  private readonly injector = inject(Injector);
  private readonly view = inject(DOCUMENT).defaultView;
  private readonly resultSection = viewChild<ElementRef<HTMLElement>>('resultSection');

  protected readonly regions = TAX_REGIONS;
  protected readonly taxYears = toSignal(this.referenceData.taxYears$, { initialValue: [] });
  protected readonly plans = toSignal(this.referenceData.studentLoanPlans$, { initialValue: [] });
  protected readonly incomeTypes = toSignal(this.referenceData.incomeTypes$, { initialValue: [] });

  protected readonly result = signal<TaxCalculation | null>(null);
  protected readonly loading = signal(false);
  protected readonly formError = signal<string | null>(null);

  protected readonly form = this.fb.group({
    taxYearId: this.fb.control<number | null>(null, Validators.required),
    region: this.fb.control<TaxRegion | null>(null, Validators.required),
    tradingIncome: this.fb.control<number | null>(null, [Validators.required, money()]),
    allowableExpenses: this.fb.control<number | null>(null, money()),
    pensionContributionsNet: this.fb.control<number | null>(null, money()),
    studentLoanPlans: this.fb.nonNullable.control<StudentLoanPlan[]>([]),
    otherIncome: this.fb.array<OtherIncomeRow>([]),
  });

  constructor() {
    const destroyRef = inject(DestroyRef);
    this.referenceData.currentTaxYear$.pipe(takeUntilDestroyed(destroyRef)).subscribe((year) => {
      if (this.form.controls.taxYearId.value === null) {
        this.form.controls.taxYearId.setValue(year.taxYearId);
      }
    });

    // Signed-in users start from their own region and plans.
    const profile = inject(AuthStore).profile();
    if (profile) {
      this.form.patchValue({ region: profile.taxRegion, studentLoanPlans: profile.studentLoanPlans });
    }
  }

  protected get otherIncome(): FormArray<OtherIncomeRow> {
    return this.form.controls.otherIncome;
  }

  protected allowsTaxDeducted(type: OtherIncomeType): boolean {
    return this.incomeTypes().find((t) => t.type === type)?.allowsTaxDeducted ?? false;
  }

  protected allowsStudentLoanDeducted(type: OtherIncomeType): boolean {
    return this.incomeTypes().find((t) => t.type === type)?.allowsStudentLoanDeducted ?? false;
  }

  protected addOtherIncome(): void {
    this.otherIncome.push(
      this.fb.group(
        {
          type: this.fb.nonNullable.control<OtherIncomeType>('Employment'),
          grossAmount: this.fb.control<number | null>(null, [Validators.required, money()]),
          taxDeducted: this.fb.control<number | null>(null, money()),
          studentLoanDeducted: this.fb.control<number | null>(null, money()),
        },
        { validators: [notGreaterThan('taxDeducted', 'grossAmount', 'aboveGross')] },
      ),
    );
  }

  protected removeOtherIncome(index: number): void {
    this.otherIncome.removeAt(index);
  }

  /** Deductions that do not apply to the chosen type are cleared so they are not sent. */
  protected typeChanged(row: OtherIncomeRow): void {
    const type = row.controls.type.value;
    if (!this.allowsTaxDeducted(type)) row.controls.taxDeducted.setValue(null);
    if (!this.allowsStudentLoanDeducted(type)) row.controls.studentLoanDeducted.setValue(null);
  }

  protected togglePlan(plan: StudentLoanPlan, checked: boolean): void {
    const plans = this.form.controls.studentLoanPlans.value.filter((p) => p !== plan);
    this.form.controls.studentLoanPlans.setValue(checked ? [...plans, plan] : plans);
  }

  protected submit(): void {
    this.formError.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const request: EstimateRequest = {
      taxYearId: value.taxYearId!,
      region: value.region!,
      tradingIncome: Number(value.tradingIncome ?? 0),
      allowableExpenses: Number(value.allowableExpenses ?? 0),
      pensionContributionsNet: Number(value.pensionContributionsNet ?? 0),
      studentLoanPlans: value.studentLoanPlans,
      otherIncome: value.otherIncome.map((row) => ({
        type: row.type,
        grossAmount: Number(row.grossAmount ?? 0),
        taxDeducted: Number(row.taxDeducted ?? 0),
        studentLoanDeducted: Number(row.studentLoanDeducted ?? 0),
      })),
    };

    this.loading.set(true);
    this.calculationApi.estimate(request).subscribe({
      next: (result) => {
        this.result.set(result);
        this.loading.set(false);
        // The result renders below the form, which on a phone is well off screen.
        afterNextRender(() => this.showResult(), { injector: this.injector });
      },
      error: (error: unknown) => {
        this.formError.set(applyServerErrors(this.form, error));
        this.loading.set(false);
      },
    });
  }

  private showResult(): void {
    this.resultSection()?.nativeElement.scrollIntoView?.({
      behavior: prefersReducedMotion(this.view) ? 'auto' : 'smooth',
      block: 'start',
    });
  }
}
