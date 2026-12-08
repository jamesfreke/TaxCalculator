import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { CalculationApi } from '../../core/api/record-apis';

@Component({
  selector: 'app-calculation-list',
  imports: [CurrencyPipe, DatePipe, RouterLink, MatButtonModule, MatTableModule],
  template: `
    <div class="page-header">
      <h1>Calculations</h1>
      <a mat-flat-button routerLink="/tax-year">Run a new calculation</a>
    </div>
    <p class="muted">Each calculation is a snapshot. Changing invoices or expenses later does not alter it.</p>

    <div class="table-scroll">
      <table mat-table [dataSource]="calculations() ?? []">
        <ng-container matColumnDef="calculatedAt">
          <th mat-header-cell *matHeaderCellDef>Calculated</th>
          <td mat-cell *matCellDef="let c" data-label="Calculated">{{ c.calculatedAt | date: 'd MMM y, HH:mm' }}</td>
        </ng-container>
        <ng-container matColumnDef="taxYear">
          <th mat-header-cell *matHeaderCellDef>Tax year</th>
          <td mat-cell *matCellDef="let c" data-label="Tax year">{{ c.taxYearLabel }}</td>
        </ng-container>
        <ng-container matColumnDef="totalIncome">
          <th mat-header-cell *matHeaderCellDef class="num">Income</th>
          <td mat-cell *matCellDef="let c" class="num" data-label="Income">{{ c.totalIncome | currency }}</td>
        </ng-container>
        <ng-container matColumnDef="totalLiability">
          <th mat-header-cell *matHeaderCellDef class="num">Tax bill</th>
          <td mat-cell *matCellDef="let c" class="num" data-label="Tax bill">{{ c.totalLiability | currency }}</td>
        </ng-container>
        <ng-container matColumnDef="amountDue">
          <th mat-header-cell *matHeaderCellDef class="num">To pay</th>
          <td mat-cell *matCellDef="let c" class="num" data-label="To pay">{{ c.amountDue | currency }}</td>
        </ng-container>
        <ng-container matColumnDef="actions">
          <th mat-header-cell *matHeaderCellDef><span class="cdk-visually-hidden">Actions</span></th>
          <td mat-cell *matCellDef="let c" class="num"><a mat-button [routerLink]="['/calculations', c.taxCalculationId]">View</a></td>
        </ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let row; columns: columns"></tr>
        <tr class="mat-row" *matNoDataRow>
          <td class="mat-cell muted" [attr.colspan]="columns.length">No calculations yet.</td>
        </tr>
      </table>
    </div>
  `,
})
export class CalculationList {
  protected readonly columns = ['calculatedAt', 'taxYear', 'totalIncome', 'totalLiability', 'amountDue', 'actions'];
  protected readonly calculations = toSignal(inject(CalculationApi).list());
}
