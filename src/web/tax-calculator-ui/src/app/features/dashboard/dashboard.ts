import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { combineLatest, filter, map, switchMap } from 'rxjs';
import { CalculationApi, ExpenseApi, InvoiceApi, ReferenceDataApi } from '../../core/api/record-apis';
import { AuthStore } from '../../core/auth/auth-store';
import { taxYearRange } from '../../shared/date-ranges';
import { Reveal } from '../../shared/scroll/reveal';

/** Headline figures for the current tax year with links to the detail pages. */
@Component({
  selector: 'app-dashboard',
  imports: [CurrencyPipe, DatePipe, RouterLink, MatButtonModule, MatCardModule, Reveal],
  template: `
    <header class="greeting" appReveal>
      <h1>Hello <span class="gradient-text">{{ auth.profile()?.firstName }}</span></h1>
      @if (taxYear(); as year) {
        <p class="muted">Tax year {{ year.label }} ({{ year.startDate | date: 'd MMM y' }} to {{ year.endDate | date: 'd MMM y' }})</p>
      }
    </header>

    <nav class="quick-actions" aria-label="Quick actions" appReveal revealDelay="60">
      <a mat-flat-button routerLink="/invoices/new">New invoice</a>
      <a mat-stroked-button routerLink="/expenses/new">New expense</a>
      <a mat-stroked-button routerLink="/tax-year">Run a calculation</a>
    </nav>

    @if (summary(); as s) {
      <div class="tiles">
        <mat-card appearance="outlined" class="tile" appReveal>
          <mat-card-content>
            <div class="label">Invoiced this tax year</div>
            <div class="value">{{ s.invoiced | currency }}</div>
            <a mat-button [routerLink]="['/invoices']" [queryParams]="{ preset: 'taxYear', taxYear: s.taxYearId }">View invoices</a>
          </mat-card-content>
        </mat-card>
        <mat-card appearance="outlined" class="tile" appReveal revealDelay="70">
          <mat-card-content>
            <div class="label">Unpaid invoices</div>
            <div class="value">{{ s.unpaid | currency }}</div>
            <a mat-button [routerLink]="['/invoices']" [queryParams]="{ isPaid: false }">Chase payments</a>
          </mat-card-content>
        </mat-card>
        <mat-card appearance="outlined" class="tile" appReveal revealDelay="140">
          <mat-card-content>
            <div class="label">Expenses this tax year</div>
            <div class="value">{{ s.expenses | currency }}</div>
            <a mat-button [routerLink]="['/expenses']" [queryParams]="{ preset: 'taxYear', taxYear: s.taxYearId }">View expenses</a>
          </mat-card-content>
        </mat-card>
        <mat-card appearance="outlined" class="tile latest" appReveal revealDelay="210">
          <mat-card-content>
            <div class="label">Latest calculation</div>
            @if (s.latest; as latest) {
              <div class="value">{{ latest.amountDue | currency }}</div>
              <a mat-button [routerLink]="['/calculations', latest.taxCalculationId]">
                From {{ latest.calculatedAt | date: 'd MMM' }}
              </a>
            } @else {
              <div class="value">—</div>
              <a mat-button routerLink="/tax-year">Calculate now</a>
            }
          </mat-card-content>
        </mat-card>
      </div>
    }
  `,
  styles: `
    .greeting h1 { margin-bottom: 4px; }
    .greeting p { margin: 0; }

    /* Stacked and full width on phones, where they are the main way into the app. */
    .quick-actions { display: grid; gap: 8px; margin: 20px 0 24px; }
    .quick-actions a { min-height: 48px; }

    .tiles { display: grid; gap: 12px; }
    .tile mat-card-content { display: flex; flex-direction: column; align-items: flex-start; height: 100%; box-sizing: border-box; }
    .tile a { margin: auto 0 0 -12px; }
    .label { color: var(--mat-sys-on-surface-variant); font: var(--mat-sys-label-large); }
    .value { margin: 8px 0 12px; font-size: clamp(1.5rem, 6vw, 2rem); font-weight: 700; letter-spacing: -0.02em; font-variant-numeric: tabular-nums; }
    .latest {
      border-color: transparent;
      background: linear-gradient(160deg, #171b33, #0f1a22) padding-box, var(--tc-accent-gradient) border-box;
    }

    @media (min-width: 560px) {
      .quick-actions { display: flex; flex-wrap: wrap; }
      .tiles { gap: 16px; grid-template-columns: repeat(2, minmax(0, 1fr)); }
    }
    @media (min-width: 1000px) {
      .tiles { grid-template-columns: repeat(4, minmax(0, 1fr)); }
    }
  `,
})
export class Dashboard {
  protected readonly auth = inject(AuthStore);
  private readonly invoiceApi = inject(InvoiceApi);
  private readonly expenseApi = inject(ExpenseApi);
  private readonly calculationApi = inject(CalculationApi);

  protected readonly taxYear = toSignal(inject(ReferenceDataApi).currentTaxYear$);

  // A page size of 1 is enough: the totals cover every matching row.
  protected readonly summary = toSignal(
    toObservable(this.taxYear).pipe(
      filter((year) => !!year),
      switchMap((year) => {
        const range = taxYearRange(year!.taxYearId);
        const page = { sortDirection: 'desc' as const, page: 1, pageSize: 1 };
        return combineLatest([
          this.invoiceApi.list({ ...page, ...range, sortBy: 'invoiceDate' }),
          this.invoiceApi.list({ ...page, isPaid: false, sortBy: 'invoiceDate' }),
          this.expenseApi.list({ ...page, ...range, sortBy: 'expenseDate' }),
          this.calculationApi.list(year!.taxYearId),
        ]).pipe(
          map(([invoiced, unpaid, expenses, calculations]) => ({
            taxYearId: year!.taxYearId,
            invoiced: invoiced.totalAmount,
            unpaid: unpaid.totalAmount,
            expenses: expenses.totalAmount,
            latest: calculations[0] ?? null,
          })),
        );
      }),
    ),
  );
}
