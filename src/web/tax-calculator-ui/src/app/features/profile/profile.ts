import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatRadioModule } from '@angular/material/radio';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { applyServerErrors } from '../../core/api/api-error';
import { StudentLoanPlan, TAX_REGIONS, TaxRegion } from '../../core/api/models';
import { ProfileApi, ReferenceDataApi } from '../../core/api/record-apis';
import { AuthStore } from '../../core/auth/auth-store';
import { FieldErrorPipe } from '../../shared/field-error';

@Component({
  selector: 'app-profile',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
    MatRadioModule,
    MatSnackBarModule,
    FieldErrorPipe,
  ],
  template: `
    <h1>Your profile</h1>
    <mat-card appearance="outlined">
      <mat-card-content>
        <p class="muted">{{ auth.profile()?.email }}</p>
        <form [formGroup]="form" (ngSubmit)="save()" novalidate>
          <div class="form-grid">
            <mat-form-field>
              <mat-label>First name</mat-label>
              <input matInput formControlName="firstName" />
              <mat-error>{{ form.controls.firstName | fieldError }}</mat-error>
            </mat-form-field>
            <mat-form-field>
              <mat-label>Last name</mat-label>
              <input matInput formControlName="lastName" />
              <mat-error>{{ form.controls.lastName | fieldError }}</mat-error>
            </mat-form-field>
          </div>

          <label id="profile-region" class="group-label">Where do you live for tax purposes?</label>
          <mat-radio-group formControlName="taxRegion" aria-labelledby="profile-region" class="stacked">
            @for (region of regions; track region.value) {
              <mat-radio-button [value]="region.value">{{ region.label }}</mat-radio-button>
            }
          </mat-radio-group>

          <fieldset>
            <legend class="group-label">Student loans you are repaying</legend>
            @for (plan of plans(); track plan.plan) {
              <mat-checkbox
                [checked]="form.controls.studentLoanPlans.value.includes(plan.plan)"
                (change)="togglePlan(plan.plan, $event.checked)">
                {{ plan.name }}
              </mat-checkbox>
            }
          </fieldset>

          @if (formError()) {
            <p class="form-error" role="alert">{{ formError() }}</p>
          }
          <div class="form-actions">
            <button mat-flat-button type="submit" [disabled]="saving()">Save profile</button>
          </div>
        </form>
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .stacked { display: flex; flex-direction: column; }
    .group-label { display: block; margin: 8px 0 4px; color: var(--mat-sys-on-surface-variant); }
    fieldset { border: 0; padding: 0; margin: 8px 0 0; display: flex; flex-wrap: wrap; gap: 0 8px; }
  `,
})
export class ProfilePage {
  private readonly fb = inject(FormBuilder);
  private readonly profileApi = inject(ProfileApi);
  private readonly snackBar = inject(MatSnackBar);
  protected readonly auth = inject(AuthStore);

  protected readonly regions = TAX_REGIONS;
  protected readonly plans = toSignal(inject(ReferenceDataApi).studentLoanPlans$, { initialValue: [] });
  protected readonly saving = signal(false);
  protected readonly formError = signal<string | null>(null);

  protected readonly form = this.fb.group({
    firstName: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(100)]),
    lastName: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(100)]),
    taxRegion: this.fb.nonNullable.control<TaxRegion>('RestOfUk', Validators.required),
    studentLoanPlans: this.fb.nonNullable.control<StudentLoanPlan[]>([]),
  });

  constructor() {
    const profile = this.auth.profile();
    if (profile) {
      this.form.patchValue(profile);
    }
  }

  protected togglePlan(plan: StudentLoanPlan, checked: boolean): void {
    const plans = this.form.controls.studentLoanPlans.value.filter((p) => p !== plan);
    this.form.controls.studentLoanPlans.setValue(checked ? [...plans, plan] : plans);
  }

  protected save(): void {
    this.formError.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.profileApi.update(this.form.getRawValue()).subscribe({
      next: (profile) => {
        this.auth.updateProfile(profile);
        this.saving.set(false);
        this.snackBar.open('Profile saved', undefined, { duration: 3000 });
      },
      error: (error: unknown) => {
        this.formError.set(applyServerErrors(this.form, error));
        this.saving.set(false);
      },
    });
  }
}
