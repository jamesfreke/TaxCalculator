import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable, shareReplay } from 'rxjs';
import { toHttpParams } from './http-params';
import {
  Client,
  ClientRequest,
  EstimateRequest,
  Expense,
  ExpenseCategory,
  ExpenseQuery,
  ExpenseRequest,
  Invoice,
  InvoiceQuery,
  InvoiceRequest,
  OtherIncome,
  OtherIncomeRequest,
  OtherIncomeTypeInfo,
  PagedResult,
  PensionContribution,
  PensionContributionRequest,
  Profile,
  StudentLoanPlanInfo,
  TaxCalculation,
  TaxCalculationSummary,
  TaxYear,
  UpdateProfileRequest,
} from './models';

@Injectable({ providedIn: 'root' })
export class ReferenceDataApi {
  private readonly http = inject(HttpClient);

  // Reference data only changes with a deployment, so each list is fetched once per session.
  readonly taxYears$ = this.http.get<TaxYear[]>('/api/reference/tax-years').pipe(shareReplay(1));
  readonly currentTaxYear$ = this.http.get<TaxYear>('/api/reference/tax-years/current').pipe(shareReplay(1));
  readonly expenseCategories$ = this.http.get<ExpenseCategory[]>('/api/reference/expense-categories').pipe(shareReplay(1));
  readonly incomeTypes$ = this.http.get<OtherIncomeTypeInfo[]>('/api/reference/income-types').pipe(shareReplay(1));
  readonly studentLoanPlans$ = this.http.get<StudentLoanPlanInfo[]>('/api/reference/student-loan-plans').pipe(shareReplay(1));
}

@Injectable({ providedIn: 'root' })
export class ProfileApi {
  private readonly http = inject(HttpClient);

  get(): Observable<Profile> {
    return this.http.get<Profile>('/api/profile');
  }

  update(request: UpdateProfileRequest): Observable<Profile> {
    return this.http.put<Profile>('/api/profile', request);
  }
}

@Injectable({ providedIn: 'root' })
export class ClientApi {
  private readonly http = inject(HttpClient);

  list(): Observable<Client[]> {
    return this.http.get<Client[]>('/api/clients');
  }

  create(request: ClientRequest): Observable<Client> {
    return this.http.post<Client>('/api/clients', request);
  }

  update(id: number, request: ClientRequest): Observable<Client> {
    return this.http.put<Client>(`/api/clients/${id}`, request);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`/api/clients/${id}`);
  }
}

@Injectable({ providedIn: 'root' })
export class InvoiceApi {
  private readonly http = inject(HttpClient);

  list(query: InvoiceQuery): Observable<PagedResult<Invoice>> {
    return this.http.get<PagedResult<Invoice>>('/api/invoices', { params: toHttpParams(query) });
  }

  get(id: number): Observable<Invoice> {
    return this.http.get<Invoice>(`/api/invoices/${id}`);
  }

  create(request: InvoiceRequest): Observable<Invoice> {
    return this.http.post<Invoice>('/api/invoices', request);
  }

  update(id: number, request: InvoiceRequest): Observable<Invoice> {
    return this.http.put<Invoice>(`/api/invoices/${id}`, request);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`/api/invoices/${id}`);
  }
}

@Injectable({ providedIn: 'root' })
export class ExpenseApi {
  private readonly http = inject(HttpClient);

  list(query: ExpenseQuery): Observable<PagedResult<Expense>> {
    return this.http.get<PagedResult<Expense>>('/api/expenses', { params: toHttpParams(query) });
  }

  get(id: number): Observable<Expense> {
    return this.http.get<Expense>(`/api/expenses/${id}`);
  }

  create(request: ExpenseRequest): Observable<Expense> {
    return this.http.post<Expense>('/api/expenses', request);
  }

  update(id: number, request: ExpenseRequest): Observable<Expense> {
    return this.http.put<Expense>(`/api/expenses/${id}`, request);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`/api/expenses/${id}`);
  }
}

@Injectable({ providedIn: 'root' })
export class OtherIncomeApi {
  private readonly http = inject(HttpClient);

  list(taxYearId: number): Observable<OtherIncome[]> {
    return this.http.get<OtherIncome[]>('/api/other-income', { params: toHttpParams({ taxYearId }) });
  }

  create(request: OtherIncomeRequest): Observable<OtherIncome> {
    return this.http.post<OtherIncome>('/api/other-income', request);
  }

  update(id: number, request: OtherIncomeRequest): Observable<OtherIncome> {
    return this.http.put<OtherIncome>(`/api/other-income/${id}`, request);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`/api/other-income/${id}`);
  }
}

@Injectable({ providedIn: 'root' })
export class PensionApi {
  private readonly http = inject(HttpClient);

  list(taxYearId: number): Observable<PensionContribution[]> {
    return this.http.get<PensionContribution[]>('/api/pension-contributions', { params: toHttpParams({ taxYearId }) });
  }

  create(request: PensionContributionRequest): Observable<PensionContribution> {
    return this.http.post<PensionContribution>('/api/pension-contributions', request);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`/api/pension-contributions/${id}`);
  }
}

@Injectable({ providedIn: 'root' })
export class CalculationApi {
  private readonly http = inject(HttpClient);

  estimate(request: EstimateRequest): Observable<TaxCalculation> {
    return this.http.post<TaxCalculation>('/api/estimate', request);
  }

  calculate(taxYearId: number): Observable<TaxCalculation> {
    return this.http.post<TaxCalculation>('/api/calculations', { taxYearId });
  }

  list(taxYearId?: number): Observable<TaxCalculationSummary[]> {
    return this.http.get<TaxCalculationSummary[]>('/api/calculations', { params: toHttpParams({ taxYearId }) });
  }

  get(id: number): Observable<TaxCalculation> {
    return this.http.get<TaxCalculation>(`/api/calculations/${id}`);
  }
}
