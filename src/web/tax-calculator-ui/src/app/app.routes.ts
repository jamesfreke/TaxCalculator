import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/auth/auth-guard';

export const routes: Routes = [
  { path: '', title: 'Self-employed tax estimator', loadComponent: () => import('./features/home/home').then((m) => m.Home) },
  { path: 'login', title: 'Sign in', canActivate: [guestGuard], loadComponent: () => import('./features/auth/login').then((m) => m.Login) },
  { path: 'register', title: 'Create an account', canActivate: [guestGuard], loadComponent: () => import('./features/auth/register').then((m) => m.Register) },
  {
    path: '',
    canActivateChild: [authGuard],
    children: [
      { path: 'dashboard', title: 'Dashboard', loadComponent: () => import('./features/dashboard/dashboard').then((m) => m.Dashboard) },
      { path: 'invoices', title: 'Invoices', loadComponent: () => import('./features/invoices/invoice-list').then((m) => m.InvoiceList) },
      { path: 'invoices/new', title: 'New invoice', loadComponent: () => import('./features/invoices/invoice-form').then((m) => m.InvoiceForm) },
      { path: 'invoices/:id', title: 'Edit invoice', loadComponent: () => import('./features/invoices/invoice-form').then((m) => m.InvoiceForm) },
      { path: 'expenses', title: 'Expenses', loadComponent: () => import('./features/expenses/expense-list').then((m) => m.ExpenseList) },
      { path: 'expenses/new', title: 'New expense', loadComponent: () => import('./features/expenses/expense-form').then((m) => m.ExpenseForm) },
      { path: 'expenses/:id', title: 'Edit expense', loadComponent: () => import('./features/expenses/expense-form').then((m) => m.ExpenseForm) },
      { path: 'clients', title: 'Clients', loadComponent: () => import('./features/clients/client-list').then((m) => m.ClientList) },
      { path: 'tax-year', title: 'Tax year', loadComponent: () => import('./features/tax-year/tax-year').then((m) => m.TaxYearPage) },
      { path: 'calculations', title: 'Calculations', loadComponent: () => import('./features/calculations/calculation-list').then((m) => m.CalculationList) },
      { path: 'calculations/:id', title: 'Calculation', loadComponent: () => import('./features/calculations/calculation-detail').then((m) => m.CalculationDetail) },
      { path: 'profile', title: 'Your profile', loadComponent: () => import('./features/profile/profile').then((m) => m.ProfilePage) },
    ],
  },
  { path: '**', redirectTo: '' },
];
