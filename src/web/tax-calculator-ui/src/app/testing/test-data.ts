import { HttpTestingController } from '@angular/common/http/testing';
import { TaxCalculation } from '../core/api/models';

/** Answers the reference-data requests components make on start-up. */
export function flushReferenceData(http: HttpTestingController): void {
  const respond = (url: string, body: object) => http.match(url).forEach((request) => request.flush(body));

  respond('/api/reference/tax-years', [
    { taxYearId: 2026, label: '2026/27', startDate: '2026-04-06', endDate: '2027-04-05' },
    { taxYearId: 2025, label: '2025/26', startDate: '2025-04-06', endDate: '2026-04-05' },
  ]);
  respond('/api/reference/tax-years/current', { taxYearId: 2026, label: '2026/27', startDate: '2026-04-06', endDate: '2027-04-05' });
  respond('/api/reference/student-loan-plans', [
    { plan: 'Plan1', name: 'Plan 1', isPostgraduate: false },
    { plan: 'Plan2', name: 'Plan 2', isPostgraduate: false },
    { plan: 'Postgraduate', name: 'Postgraduate', isPostgraduate: true },
  ]);
  respond('/api/reference/income-types', [
    { type: 'Employment', name: 'Employment (PAYE)', allowsTaxDeducted: true, allowsStudentLoanDeducted: true },
    { type: 'Dividends', name: 'Dividends', allowsTaxDeducted: false, allowsStudentLoanDeducted: false },
  ]);
  respond('/api/reference/expense-categories', [
    { expenseCategoryId: 4, code: 'TRAVEL', name: 'Car, van and travel', description: null, isAllowable: true },
  ]);
}

export const CALCULATION: TaxCalculation = {
  taxCalculationId: null,
  taxYearId: 2026,
  taxYearLabel: '2026/27',
  region: 'RestOfUk',
  calculatedAt: null,
  usedTradingAllowance: false,
  tradingIncome: 50000,
  allowableExpenses: 10000,
  tradingProfit: 40000,
  otherNonSavingsIncome: 0,
  propertyIncome: 0,
  savingsIncome: 0,
  dividendIncome: 0,
  totalIncome: 40000,
  pensionContributionsGross: 0,
  personalAllowance: 12570,
  taxableIncome: 27430,
  incomeTax: 5486,
  class4NI: 1645.8,
  class2NIVoluntary: 0,
  studentLoanRepayment: 0,
  totalLiability: 7131.8,
  taxDeductedAtSource: 0,
  studentLoanDeductedAtSource: 0,
  amountDue: 7131.8,
  paymentOnAccount: 3565.9,
  lines: [
    { type: 'NonSavingsIncome', bandName: 'Basic rate', amount: 27430, rate: 0.2, tax: 5486 },
    { type: 'Class4NI', bandName: 'Class 4 main rate', amount: 27430, rate: 0.06, tax: 1645.8 },
  ],
  warnings: [],
};
