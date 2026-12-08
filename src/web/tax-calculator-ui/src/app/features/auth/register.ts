import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatRadioModule } from '@angular/material/radio';
import { Router, RouterLink } from '@angular/router';
import { applyServerErrors } from '../../core/api/api-error';
import { StudentLoanPlan, TAX_REGIONS, TaxRegion } from '../../core/api/models';
import { ReferenceDataApi } from '../../core/api/record-apis';
import { AuthStore } from '../../core/auth/auth-store';
import { FieldErrorPipe } from '../../shared/field-error';
import { MIN_PASSWORD_LENGTH } from '../../shared/validators';

@Component({
  selector: 'app-register',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
    MatRadioModule,
    FieldErrorPipe,
  ],
  templateUrl: './register.html',
  styles: `
    .auth-card { max-width: 560px; margin: 8px auto; }
    @media (min-width: 768px) { .auth-card { margin-top: 48px; } }
    .stacked { display: flex; flex-direction: column; }
    .group-label { display: block; margin: 8px 0 4px; color: var(--mat-sys-on-surface-variant); }
    fieldset { border: 0; padding: 0; margin: 8px 0 0; display: flex; flex-wrap: wrap; gap: 0 8px; }
  `,
})
export class Register {
  private readonly auth = inject(AuthStore);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);

  protected readonly regions = TAX_REGIONS;
  protected readonly plans = toSignal(inject(ReferenceDataApi).studentLoanPlans$, { initialValue: [] });
  protected readonly minPasswordLength = MIN_PASSWORD_LENGTH;
  protected readonly loading = signal(false);
  protected readonly formError = signal<string | null>(null);

  protected readonly form = this.fb.group({
    firstName: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(100)]),
    lastName: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(100)]),
    email: this.fb.nonNullable.control('', [Validators.required, Validators.email, Validators.maxLength(256)]),
    password: this.fb.nonNullable.control('', [
      Validators.required,
      Validators.minLength(MIN_PASSWORD_LENGTH),
      Validators.maxLength(128),
    ]),
    taxRegion: this.fb.control<TaxRegion | null>(null, Validators.required),
    studentLoanPlans: this.fb.nonNullable.control<StudentLoanPlan[]>([]),
  });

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
    this.loading.set(true);
    this.auth.register({ ...value, taxRegion: value.taxRegion! }).subscribe({
      next: () => void this.router.navigateByUrl('/dashboard'),
      error: (error: unknown) => {
        this.formError.set(applyServerErrors(this.form, error));
        this.loading.set(false);
      },
    });
  }
}
