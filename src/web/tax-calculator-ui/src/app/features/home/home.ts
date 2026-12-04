import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { AuthStore } from '../../core/auth/auth-store';
import { Estimator } from './estimator';

@Component({
  selector: 'app-home',
  imports: [Estimator, RouterLink, MatButtonModule],
  template: `
    <section class="intro">
      <h1>Estimate your self-employed tax bill</h1>
      <p class="muted">
        Income tax, Class 4 National Insurance and student loan repayments for England, Wales, Northern Ireland and
        Scotland. Nothing you enter here is saved.
      </p>
      @if (!auth.isAuthenticated()) {
        <p>
          <a mat-flat-button routerLink="/register">Create a free account</a>
          to record invoices and expenses and get a full calculation for the tax year.
        </p>
      }
    </section>
    <app-estimator />
  `,
  styles: `
    .intro {
      margin-bottom: 24px;
    }
  `,
})
export class Home {
  protected readonly auth = inject(AuthStore);
}
