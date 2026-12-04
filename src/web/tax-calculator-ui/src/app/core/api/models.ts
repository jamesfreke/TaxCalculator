// Mirrors the API contracts in TaxCalculator.Core/Contracts. Dates are ISO strings (yyyy-MM-dd).

export type TaxRegion = 'RestOfUk' | 'Scotland';
export type OtherIncomeType = 'Employment' | 'Property' | 'SavingsInterest' | 'Dividends' | 'PensionIncome' | 'Other';
export type StudentLoanPlan = 'Plan1' | 'Plan2' | 'Plan4' | 'Plan5' | 'Postgraduate';
export type TaxLineType = 'NonSavingsIncome' | 'PropertyIncome' | 'SavingsIncome' | 'DividendIncome' | 'Class4NI' | 'StudentLoan';
export type SortDirection = 'asc' | 'desc';

export const TAX_REGIONS: { value: TaxRegion; label: string }[] = [
  { value: 'RestOfUk', label: 'England, Wales or Northern Ireland' },
  { value: 'Scotland', label: 'Scotland' },
];

export interface Profile {
  email: string;
  firstName: string;
  lastName: string;
  taxRegion: TaxRegion;
  studentLoanPlans: StudentLoanPlan[];
}

export interface AuthResponse {
  accessToken: string;
  accessTokenExpiresAt: string;
  profile: Profile;
}

export interface RegisterRequest {
  email: string;
  password: string;
  firstName: string;
  lastName: string;
  taxRegion: TaxRegion;
  studentLoanPlans: StudentLoanPlan[];
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface UpdateProfileRequest {
  firstName: string;
  lastName: string;
  taxRegion: TaxRegion;
  studentLoanPlans: StudentLoanPlan[];
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  /** Sum across every row matching the filter, not just this page. */
  totalAmount: number;
}

export interface Client {
  clientId: number;
  name: string;
  email: string | null;
}

export interface ClientRequest {
  name: string;
  email: string | null;
}

export interface Invoice {
  invoiceId: number;
  clientId: number | null;
  clientName: string | null;
  invoiceNumber: string;
  description: string | null;
  invoiceDate: string;
  dueDate: string | null;
  paidDate: string | null;
  amount: number;
  vatAmount: number;
}

export type InvoiceRequest = Omit<Invoice, 'invoiceId' | 'clientName'>;

export type InvoiceSortField = 'invoiceDate' | 'paidDate' | 'amount' | 'invoiceNumber' | 'client';

export interface InvoiceQuery {
  from?: string | null;
  to?: string | null;
  clientId?: number | null;
  isPaid?: boolean | null;
  sortBy: InvoiceSortField;
  sortDirection: SortDirection;
  page: number;
  pageSize: number;
}

export interface Expense {
  expenseId: number;
  expenseCategoryId: number;
  categoryName: string;
  isAllowable: boolean;
  expenseDate: string;
  supplier: string | null;
  description: string | null;
  amount: number;
  businessUsePercent: number;
  allowableAmount: number;
}

export type ExpenseRequest = Pick<
  Expense,
  'expenseCategoryId' | 'expenseDate' | 'supplier' | 'description' | 'amount' | 'businessUsePercent'
>;

export type ExpenseSortField = 'expenseDate' | 'amount' | 'category' | 'supplier';

export interface ExpenseQuery {
  from?: string | null;
  to?: string | null;
  categoryId?: number | null;
  sortBy: ExpenseSortField;
  sortDirection: SortDirection;
  page: number;
  pageSize: number;
}

export interface OtherIncome {
  otherIncomeId: number;
  taxYearId: number;
  type: OtherIncomeType;
  description: string | null;
  grossAmount: number;
  taxDeducted: number;
  studentLoanDeducted: number;
}

export type OtherIncomeRequest = Omit<OtherIncome, 'otherIncomeId'>;

export interface PensionContribution {
  pensionContributionId: number;
  taxYearId: number;
  providerName: string | null;
  netAmountPaid: number;
}

export type PensionContributionRequest = Omit<PensionContribution, 'pensionContributionId'>;

export interface TaxYear {
  taxYearId: number;
  label: string;
  startDate: string;
  endDate: string;
}

export interface ExpenseCategory {
  expenseCategoryId: number;
  code: string;
  name: string;
  description: string | null;
  isAllowable: boolean;
}

export interface OtherIncomeTypeInfo {
  type: OtherIncomeType;
  name: string;
  allowsTaxDeducted: boolean;
  allowsStudentLoanDeducted: boolean;
}

export interface StudentLoanPlanInfo {
  plan: StudentLoanPlan;
  name: string;
  isPostgraduate: boolean;
}

export interface EstimateOtherIncome {
  type: OtherIncomeType;
  grossAmount: number;
  taxDeducted: number;
  studentLoanDeducted: number;
}

export interface EstimateRequest {
  taxYearId: number;
  region: TaxRegion;
  tradingIncome: number;
  allowableExpenses: number;
  otherIncome: EstimateOtherIncome[];
  pensionContributionsNet: number;
  studentLoanPlans: StudentLoanPlan[];
}

export interface TaxLine {
  type: TaxLineType;
  bandName: string;
  amount: number;
  rate: number;
  tax: number;
}

export interface TaxWarning {
  code: string;
  message: string;
}

export interface TaxCalculation {
  taxCalculationId: number | null;
  taxYearId: number;
  taxYearLabel: string;
  region: TaxRegion;
  calculatedAt: string | null;
  usedTradingAllowance: boolean;
  tradingIncome: number;
  allowableExpenses: number;
  tradingProfit: number;
  otherNonSavingsIncome: number;
  propertyIncome: number;
  savingsIncome: number;
  dividendIncome: number;
  totalIncome: number;
  pensionContributionsGross: number;
  personalAllowance: number;
  taxableIncome: number;
  incomeTax: number;
  class4NI: number;
  class2NIVoluntary: number;
  studentLoanRepayment: number;
  totalLiability: number;
  taxDeductedAtSource: number;
  studentLoanDeductedAtSource: number;
  amountDue: number;
  paymentOnAccount: number;
  lines: TaxLine[];
  warnings: TaxWarning[];
}

export interface TaxCalculationSummary {
  taxCalculationId: number;
  taxYearId: number;
  taxYearLabel: string;
  region: TaxRegion;
  calculatedAt: string;
  totalIncome: number;
  totalLiability: number;
  amountDue: number;
}
