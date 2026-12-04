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

/** Headline figures for the current tax year with links to the detail pages. */
@Component({
  selector: 'app-dashboard',
  imports: [CurrencyPipe, DatePipe, RouterLink, MatButtonModule, MatCardModule],
  template: `
    <h1>Hello {{ auth.profile()?.firstName }}</h1>
    @if (taxYear(); as year) {
      <p class="muted">Tax year {{ year.label }} ({{ year.startDate | date: 'd MMM y' }} to {{ year.endDate | date: 'd MMM y' }})</p>
    }

    @if (summary(); as s) {
      <div class="tiles">
        <mat-card appearance="outlined">
          <mat-card-content>
            <div class="label">Invoiced this tax year</div>
            <div class="value">{{ s.invoiced | currency }}</div>
            <a mat-button [routerLink]="['/invoices']" [queryParams]="{ preset: 'taxYear', taxYear: s.taxYearId }">View invoices</a>
          </mat-card-content>
        </mat-card>
        <mat-card appearance="outlined">
          <mat-card-content>
            <div class="label">Unpaid invoices</div>
            <div class="value">{{ s.unpaid | currency }}</div>
            <a mat-button [routerLink]="['/invoices']" [queryParams]="{ isPaid: false }">Chase payments</a>
          </mat-card-content>
        </mat-card>
        <mat-card appearance="outlined">
          <mat-card-content>
            <div class="label">Expenses this tax year</div>
            <div class="value">{{ s.expenses | currency }}</div>
            <a mat-button [routerLink]="['/expenses']" [queryParams]="{ preset: 'taxYear', taxYear: s.taxYearId }">View expenses</a>
          </mat-card-content>
        </mat-card>
        <mat-card appearance="outlined">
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
    .tiles { display: grid; gap: 16px; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); }
    .label { color: var(--mat-sys-on-surface-variant); }
    .value { font: var(--mat-sys-headline-small); margin: 8px 0; font-variant-numeric: tabular-nums; }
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
