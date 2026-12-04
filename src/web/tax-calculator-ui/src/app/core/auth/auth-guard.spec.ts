import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, provideRouter, RouterStateSnapshot, UrlTree } from '@angular/router';
import { authGuard, guestGuard } from './auth-guard';
import { AuthStore } from './auth-store';

describe('route guards', () => {
  const authenticated = signal(false);

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthStore, useValue: { isAuthenticated: authenticated } }],
    });
  });

  const run = (guard: typeof authGuard, url = '/invoices?page=2') =>
    TestBed.runInInjectionContext(() => guard({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot));

  it('authGuard lets signed-in users through', () => {
    authenticated.set(true);
    expect(run(authGuard)).toBe(true);
  });

  it('authGuard sends others to sign in, remembering where they were going', () => {
    authenticated.set(false);
    const result = run(authGuard) as UrlTree;
    expect(result.toString()).toBe('/login?returnUrl=%2Finvoices%3Fpage%3D2');
  });

  it('guestGuard sends signed-in users to the dashboard', () => {
    authenticated.set(true);
    expect((run(guestGuard) as UrlTree).toString()).toBe('/dashboard');
  });

  it('guestGuard lets anonymous users reach sign in', () => {
    authenticated.set(false);
    expect(run(guestGuard)).toBe(true);
  });
});
