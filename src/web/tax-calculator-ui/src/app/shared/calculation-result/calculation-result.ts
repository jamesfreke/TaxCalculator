import { CurrencyPipe, PercentPipe } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { TaxCalculation, TaxLine, TaxLineType } from '../../core/api/models';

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
  imports: [CurrencyPipe, PercentPipe, MatCardModule],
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

  protected readonly isRefund = computed(() => this.calculation().amountDue < 0);
}
