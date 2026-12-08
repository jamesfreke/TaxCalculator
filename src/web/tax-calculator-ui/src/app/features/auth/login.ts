import { Component, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router, RouterLink } from '@angular/router';
import { applyServerErrors } from '../../core/api/api-error';
import { AuthStore } from '../../core/auth/auth-store';
import { FieldErrorPipe } from '../../shared/field-error';

/** Only same-site paths are followed after sign-in, so a crafted link cannot redirect elsewhere. */
export function safeReturnUrl(url: string | undefined): string {
  return url && url.startsWith('/') && !url.startsWith('//') ? url : '/dashboard';
}

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, RouterLink, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, FieldErrorPipe],
  template: `
    <mat-card appearance="outlined" class="auth-card">
      <mat-card-content>
        <h1>Sign in</h1>
        <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
          <mat-form-field class="full-width">
            <mat-label>Email</mat-label>
            <input matInput type="email" autocomplete="email" formControlName="email" />
            <mat-error>{{ form.controls.email | fieldError }}</mat-error>
          </mat-form-field>
          <mat-form-field class="full-width">
            <mat-label>Password</mat-label>
            <input matInput type="password" autocomplete="current-password" formControlName="password" />
            <mat-error>{{ form.controls.password | fieldError }}</mat-error>
          </mat-form-field>
          @if (formError()) {
            <p class="form-error" role="alert">{{ formError() }}</p>
          }
          <div class="form-actions">
            <button mat-flat-button type="submit" [disabled]="loading()">Sign in</button>
            <a mat-button routerLink="/register">Create an account</a>
          </div>
        </form>
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .auth-card { max-width: 440px; margin: 8px auto; }
    @media (min-width: 768px) { .auth-card { margin-top: 48px; } }
    .full-width { width: 100%; margin-bottom: 12px; }
  `,
})
export class Login {
  private readonly auth = inject(AuthStore);
  private readonly router = inject(Router);

  /** Bound from the ?returnUrl= query parameter. */
  readonly returnUrl = input<string>();

  protected readonly loading = signal(false);
  protected readonly formError = signal<string | null>(null);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  protected submit(): void {
    this.formError.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => void this.router.navigateByUrl(safeReturnUrl(this.returnUrl())),
      error: (error: unknown) => {
        this.formError.set(applyServerErrors(this.form, error));
        this.loading.set(false);
      },
    });
  }
}
