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
import { Expense, ExpenseSortField, PagedResult, SortDirection } from '../../core/api/models';
import { ExpenseApi, ReferenceDataApi } from '../../core/api/record-apis';
import { DateFilter } from '../../shared/date-filter/date-filter';
import { DateFilterValue } from '../../shared/date-filter/date-filter-state';
import { PAGE_SIZES } from '../invoices/invoice-list-state';
import { ExpenseListState, expenseStateFromParams, expenseStateToParams, toExpenseQuery } from './expense-list-state';

@Component({
  selector: 'app-expense-list',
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
  templateUrl: './expense-list.html',
  styles: `
    .summary { margin: 8px 0; }
    .not-allowable { color: var(--mat-sys-error); }
  `,
})
export class ExpenseList {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly expenseApi = inject(ExpenseApi);
  private readonly snackBar = inject(MatSnackBar);
  private readonly referenceData = inject(ReferenceDataApi);
  private readonly reload$ = new BehaviorSubject<void>(undefined);

  protected readonly columns = ['expenseDate', 'category', 'supplier', 'amount', 'allowable', 'actions'];
  protected readonly pageSizes = PAGE_SIZES;
  protected readonly sortOptions = [
    { value: 'expenseDate:desc', label: 'Newest first' },
    { value: 'expenseDate:asc', label: 'Oldest first' },
    { value: 'amount:desc', label: 'Largest first' },
    { value: 'amount:asc', label: 'Smallest first' },
    { value: 'category:asc', label: 'Category A to Z' },
    { value: 'category:desc', label: 'Category Z to A' },
    { value: 'supplier:asc', label: 'Supplier A to Z' },
    { value: 'supplier:desc', label: 'Supplier Z to A' },
  ];
  protected readonly taxYears = toSignal(this.referenceData.taxYears$, { initialValue: [] });
  protected readonly categories = toSignal(this.referenceData.expenseCategories$, { initialValue: [] });

  private readonly state$ = this.route.queryParamMap.pipe(map(expenseStateFromParams));
  protected readonly state = toSignal(this.state$, { requireSync: true });

  protected readonly loading = signal(true);
  protected readonly page = toSignal(
    combineLatest([this.state$, this.reload$]).pipe(
      tap(() => this.loading.set(true)),
      switchMap(([state]) =>
        this.expenseApi.list(toExpenseQuery(state)).pipe(
          catchError((error: unknown) => {
            this.snackBar.open(errorMessage(error), 'Dismiss');
            return of(null);
          }),
        ),
      ),
      tap(() => this.loading.set(false)),
    ),
    { initialValue: null as PagedResult<Expense> | null },
  );

  protected changeDates(dates: DateFilterValue): void {
    this.update({ dates, page: 1 });
  }

  protected changeCategory(categoryId: number | null): void {
    this.update({ categoryId, page: 1 });
  }

  protected largestFirst(): void {
    this.update({ sortBy: 'amount', sortDirection: 'desc', page: 1 });
  }

  protected sort(sort: Sort): void {
    this.update({
      sortBy: (sort.direction ? sort.active : 'expenseDate') as ExpenseSortField,
      sortDirection: sort.direction || 'desc',
      page: 1,
    });
  }

  /** From the phone-sized sort list, whose values are "field:direction". */
  protected sortFromOption(option: string): void {
    const [sortBy, sortDirection] = option.split(':') as [ExpenseSortField, SortDirection];
    this.update({ sortBy, sortDirection, page: 1 });
  }

  protected changePage(event: PageEvent): void {
    this.update({ page: event.pageIndex + 1, pageSize: event.pageSize });
  }

  protected delete(expense: Expense): void {
    if (!confirm('Delete this expense?')) {
      return;
    }
    this.expenseApi.delete(expense.expenseId).subscribe({
      next: () => this.reload$.next(),
      error: (error: unknown) => this.snackBar.open(errorMessage(error), 'Dismiss'),
    });
  }

  private update(patch: Partial<ExpenseListState>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: expenseStateToParams(patch),
      queryParamsHandling: 'merge',
    });
  }
}
