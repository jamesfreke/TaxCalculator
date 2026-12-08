import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { MatTableModule } from '@angular/material/table';
import { applyServerErrors, errorMessage } from '../../core/api/api-error';
import { Client } from '../../core/api/models';
import { ClientApi } from '../../core/api/record-apis';
import { FieldErrorPipe } from '../../shared/field-error';

@Component({
  selector: 'app-client-list',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSnackBarModule, MatTableModule, FieldErrorPipe],
  template: `
    <h1>Clients</h1>

    <mat-card appearance="outlined">
      <mat-card-content>
        <h2>{{ editing() ? 'Edit client' : 'Add a client' }}</h2>
        <form [formGroup]="form" (ngSubmit)="save()" class="form-grid" novalidate>
          <mat-form-field>
            <mat-label>Name</mat-label>
            <input matInput formControlName="name" />
            <mat-error>{{ form.controls.name | fieldError }}</mat-error>
          </mat-form-field>
          <mat-form-field>
            <mat-label>Email (optional)</mat-label>
            <input matInput type="email" formControlName="email" />
            <mat-error>{{ form.controls.email | fieldError }}</mat-error>
          </mat-form-field>
          @if (formError()) {
            <p class="form-error full" role="alert">{{ formError() }}</p>
          }
          <div class="form-actions full">
            <button mat-flat-button type="submit">{{ editing() ? 'Save changes' : 'Add client' }}</button>
            @if (editing()) {
              <button mat-button type="button" (click)="cancelEdit()">Cancel</button>
            }
          </div>
        </form>
      </mat-card-content>
    </mat-card>

    <div class="table-scroll">
      <table mat-table [dataSource]="clients()">
        <ng-container matColumnDef="name">
          <th mat-header-cell *matHeaderCellDef>Name</th>
          <td mat-cell *matCellDef="let client" data-label="Name">{{ client.name }}</td>
        </ng-container>
        <ng-container matColumnDef="email">
          <th mat-header-cell *matHeaderCellDef>Email</th>
          <td mat-cell *matCellDef="let client" data-label="Email">{{ client.email ?? '—' }}</td>
        </ng-container>
        <ng-container matColumnDef="actions">
          <th mat-header-cell *matHeaderCellDef><span class="cdk-visually-hidden">Actions</span></th>
          <td mat-cell *matCellDef="let client" class="num">
            <button mat-button type="button" (click)="edit(client)">Edit</button>
            <button mat-button type="button" (click)="delete(client)">Delete</button>
          </td>
        </ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let row; columns: columns"></tr>
        <tr class="mat-row" *matNoDataRow>
          <td class="mat-cell muted" [attr.colspan]="columns.length">No clients yet.</td>
        </tr>
      </table>
    </div>
  `,
  styles: `
    mat-card { margin-bottom: 24px; }
    h2 { margin-top: 0; }
  `,
})
export class ClientList {
  private readonly clientApi = inject(ClientApi);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly columns = ['name', 'email', 'actions'];
  protected readonly clients = signal<Client[]>([]);
  protected readonly editing = signal<Client | null>(null);
  protected readonly formError = signal<string | null>(null);

  protected readonly form = inject(FormBuilder).group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    email: ['', [Validators.email, Validators.maxLength(256)]],
  });

  constructor() {
    this.load();
  }

  protected edit(client: Client): void {
    this.editing.set(client);
    this.form.setValue({ name: client.name, email: client.email ?? '' });
  }

  protected cancelEdit(): void {
    this.editing.set(null);
    this.form.reset({ name: '', email: '' });
  }

  protected save(): void {
    this.formError.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const request = { name: this.form.value.name!, email: this.form.value.email || null };
    const editing = this.editing();
    const save$ = editing ? this.clientApi.update(editing.clientId, request) : this.clientApi.create(request);
    save$.subscribe({
      next: () => {
        this.cancelEdit();
        this.load();
      },
      error: (error: unknown) => this.formError.set(applyServerErrors(this.form, error)),
    });
  }

  protected delete(client: Client): void {
    if (!confirm(`Delete ${client.name}? Existing invoices keep the client's name.`)) {
      return;
    }
    this.clientApi.delete(client.clientId).subscribe({
      next: () => this.load(),
      error: (error: unknown) => this.snackBar.open(errorMessage(error), 'Dismiss'),
    });
  }

  private load(): void {
    this.clientApi.list().subscribe({
      next: (clients) => this.clients.set(clients),
      error: (error: unknown) => this.snackBar.open(errorMessage(error), 'Dismiss'),
    });
  }
}
