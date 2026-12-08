import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { BehaviorSubject, catchError, combineLatest, map, of, switchMap, tap } from 'rxjs';
import { errorMessage } from '../../core/api/api-error';
import { Invoice, InvoiceSortField, PagedResult, SortDirection } from '../../core/api/models';
import { InvoiceApi, ReferenceDataApi } from '../../core/api/record-apis';
import { DateFilter } from '../../shared/date-filter/date-filter';
import { DateFilterValue } from '../../shared/date-filter/date-filter-state';
import { InvoiceListState, invoiceStateFromParams, invoiceStateToParams, PAGE_SIZES, toInvoiceQuery } from './invoice-list-state';

@Component({
  selector: 'app-invoice-list',
  imports: [
    CurrencyPipe,
    DatePipe,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatPaginatorModule,
    MatProgressBarModule,
    MatSelectModule,
    MatSnackBarModule,
    MatSortModule,
    MatTableModule,
    DateFilter,
  ],
  templateUrl: './invoice-list.html',
  styles: `
    .summary { margin: 8px 0; }
  `,
})
export class InvoiceList {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly invoiceApi = inject(InvoiceApi);
  private readonly snackBar = inject(MatSnackBar);
  private readonly reload$ = new BehaviorSubject<void>(undefined);

  protected readonly columns = ['invoiceNumber', 'client', 'invoiceDate', 'paidDate', 'amount', 'actions'];
  protected readonly pageSizes = PAGE_SIZES;
  protected readonly sortOptions = [
    { value: 'invoiceDate:desc', label: 'Newest first' },
    { value: 'invoiceDate:asc', label: 'Oldest first' },
    { value: 'amount:desc', label: 'Largest first' },
    { value: 'amount:asc', label: 'Smallest first' },
    { value: 'paidDate:desc', label: 'Most recently paid' },
    { value: 'paidDate:asc', label: 'Earliest paid' },
    { value: 'client:asc', label: 'Client A to Z' },
    { value: 'client:desc', label: 'Client Z to A' },
    { value: 'invoiceNumber:asc', label: 'Number, low to high' },
    { value: 'invoiceNumber:desc', label: 'Number, high to low' },
  ];
  protected readonly taxYears = toSignal(inject(ReferenceDataApi).taxYears$, { initialValue: [] });

  private readonly state$ = this.route.queryParamMap.pipe(map(invoiceStateFromParams));
  protected readonly state = toSignal(this.state$, { requireSync: true });

  protected readonly loading = signal(true);
  protected readonly page = toSignal(
    combineLatest([this.state$, this.reload$]).pipe(
      tap(() => this.loading.set(true)),
      switchMap(([state]) =>
        this.invoiceApi.list(toInvoiceQuery(state)).pipe(
          catchError((error: unknown) => {
            this.snackBar.open(errorMessage(error), 'Dismiss');
            return of(null);
          }),
        ),
      ),
      tap(() => this.loading.set(false)),
    ),
    { initialValue: null as PagedResult<Invoice> | null },
  );

  protected changeDates(dates: DateFilterValue): void {
    this.update({ dates, page: 1 });
  }

  protected changePaid(isPaid: boolean | null): void {
    this.update({ isPaid, page: 1 });
  }

  protected largestFirst(): void {
    this.update({ sortBy: 'amount', sortDirection: 'desc', page: 1 });
  }

  protected sort(sort: Sort): void {
    this.update({
      sortBy: (sort.direction ? sort.active : 'invoiceDate') as InvoiceSortField,
      sortDirection: sort.direction || 'desc',
      page: 1,
    });
  }

  /** From the phone-sized sort list, whose values are "field:direction". */
  protected sortFromOption(option: string): void {
    const [sortBy, sortDirection] = option.split(':') as [InvoiceSortField, SortDirection];
    this.update({ sortBy, sortDirection, page: 1 });
  }

  protected changePage(event: PageEvent): void {
    this.update({ page: event.pageIndex + 1, pageSize: event.pageSize });
  }

  protected delete(invoice: Invoice): void {
    if (!confirm(`Delete invoice ${invoice.invoiceNumber}?`)) {
      return;
    }
    this.invoiceApi.delete(invoice.invoiceId).subscribe({
      next: () => {
        this.snackBar.open(`Invoice ${invoice.invoiceNumber} deleted`, undefined, { duration: 3000 });
        this.reload$.next();
      },
      error: (error: unknown) => this.snackBar.open(errorMessage(error), 'Dismiss'),
    });
  }

  private update(patch: Partial<InvoiceListState>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: invoiceStateToParams(patch),
      queryParamsHandling: 'merge',
    });
  }
}
