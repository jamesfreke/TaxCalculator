import { Component, effect, inject, input, output } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { TaxYear } from '../../core/api/models';
import { taxYearStartFor, toIsoDate } from '../date-ranges';
import { FieldErrorPipe } from '../field-error';
import { notBefore } from '../validators';
import { DateFilterValue, DatePreset } from './date-filter-state';

/** Presets for filtering lists by date: everything, one month, one tax year or a custom range. */
@Component({
  selector: 'app-date-filter',
  imports: [ReactiveFormsModule, MatButtonModule, MatButtonToggleModule, MatFormFieldModule, MatInputModule, MatSelectModule, FieldErrorPipe],
  templateUrl: './date-filter.html',
  styles: `
    /* One control per row on phones, with the range buttons sharing the full width. */
    :host { display: grid; gap: 12px; }
    mat-button-toggle-group { display: flex; }
    mat-button-toggle { flex: 1; }
    .custom { display: grid; gap: 12px; }

    @media (min-width: 768px) {
      :host { display: flex; flex-wrap: wrap; align-items: center; gap: 8px 16px; }
      mat-button-toggle { flex: none; }
      .custom { display: flex; flex-wrap: wrap; align-items: center; }
    }
  `,
})
export class DateFilter {
  readonly value = input.required<DateFilterValue>();
  readonly taxYears = input<TaxYear[]>([]);
  readonly valueChange = output<DateFilterValue>();

  protected readonly custom = inject(FormBuilder).group(
    { from: [''], to: [''] },
    { validators: [notBefore('to', 'from', 'toBeforeFrom')] },
  );

  constructor() {
    // Keep the custom range inputs in step with the URL (e.g. after back/forward navigation).
    effect(() => {
      const { from, to } = this.value();
      this.custom.setValue({ from: from ?? '', to: to ?? '' }, { emitEvent: false });
    });
  }

  protected choosePreset(preset: DatePreset): void {
    const today = new Date();
    const current = this.value();
    this.valueChange.emit({
      ...current,
      preset,
      month: current.month ?? toIsoDate(today).slice(0, 7),
      taxYear: current.taxYear ?? taxYearStartFor(today),
    });
  }

  protected chooseMonth(month: string): void {
    if (month) {
      this.valueChange.emit({ ...this.value(), month });
    }
  }

  protected chooseTaxYear(taxYear: number): void {
    this.valueChange.emit({ ...this.value(), taxYear });
  }

  protected applyCustom(): void {
    if (this.custom.invalid) {
      this.custom.markAllAsTouched();
      return;
    }
    const { from, to } = this.custom.getRawValue();
    this.valueChange.emit({ ...this.value(), from: from || null, to: to || null });
  }
}
