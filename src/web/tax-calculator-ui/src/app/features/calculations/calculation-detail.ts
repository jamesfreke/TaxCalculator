import { DatePipe } from '@angular/common';
import { Component, inject, input, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { errorMessage } from '../../core/api/api-error';
import { TaxCalculation } from '../../core/api/models';
import { CalculationApi } from '../../core/api/record-apis';
import { CalculationResult } from '../../shared/calculation-result/calculation-result';

@Component({
  selector: 'app-calculation-detail',
  imports: [DatePipe, RouterLink, MatButtonModule, CalculationResult],
  template: `
    <div class="page-header">
      <h1>Tax calculation</h1>
      <a mat-button routerLink="/calculations">All calculations</a>
    </div>
    @if (calculation(); as c) {
      <p class="muted">{{ c.taxYearLabel }}, calculated {{ c.calculatedAt | date: 'd MMM y, HH:mm' }}</p>
      <app-calculation-result [calculation]="c" />
    } @else if (error()) {
      <p class="form-error" role="alert">{{ error() }}</p>
    }
  `,
})
export class CalculationDetail implements OnInit {
  private readonly calculationApi = inject(CalculationApi);

  readonly id = input.required<string>();

  protected readonly calculation = signal<TaxCalculation | null>(null);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.calculationApi.get(Number(this.id())).subscribe({
      next: (calculation) => this.calculation.set(calculation),
      error: (error: unknown) => this.error.set(errorMessage(error)),
    });
  }
}
