import { CurrencyPipe, PercentPipe } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { TaxCalculation, TaxLine, TaxLineType } from '../../core/api/models';
import { Reveal } from '../scroll/reveal';

const SECTION_TITLES: Record<TaxLineType, string> = {
  NonSavingsIncome: 'Income tax: earnings',
  PropertyIncome: 'Income tax: rental income',
  SavingsIncome: 'Income tax: savings',
  DividendIncome: 'Income tax: dividends',
  Class4NI: 'Class 4 National Insurance',
  StudentLoan: 'Student loan',
};

/** Shows a calculation result: headline figures, a band-by-band breakdown and any warnings. */
@Component({
  selector: 'app-calculation-result',
  imports: [CurrencyPipe, PercentPipe, Reveal],
  templateUrl: './calculation-result.html',
  styleUrl: './calculation-result.scss',
})
export class CalculationResult {
  readonly calculation = input.required<TaxCalculation>();

  protected readonly sections = computed(() => {
    const groups = new Map<TaxLineType, TaxLine[]>();
    for (const line of this.calculation().lines) {
      groups.set(line.type, [...(groups.get(line.type) ?? []), line]);
    }
    return [...groups.entries()].map(([type, lines]) => ({
      title: SECTION_TITLES[type],
      lines,
      total: lines.reduce((sum, line) => sum + line.tax, 0),
    }));
  });

  /** How the total income divides between what is left and each deduction, for the split bar. */
  protected readonly split = computed(() => {
    const c = this.calculation();
    const parts = [
      { key: 'keep', label: 'Left after tax', amount: c.totalIncome - c.totalLiability },
      { key: 'tax', label: 'Income tax', amount: c.incomeTax },
      { key: 'ni', label: 'National Insurance', amount: c.class4NI },
      { key: 'loan', label: 'Student loan', amount: c.studentLoanRepayment },
    ].filter((part) => part.amount > 0);
    const total = parts.reduce((sum, part) => sum + part.amount, 0);

    // With nothing kept (or no income) there is no whole to divide.
    return c.totalIncome > 0 && parts[0]?.key === 'keep' ? parts.map((part) => ({ ...part, share: part.amount / total })) : [];
  });

  protected readonly isRefund = computed(() => this.calculation().amountDue < 0);
}
