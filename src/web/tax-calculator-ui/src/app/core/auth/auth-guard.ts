import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthStore } from './auth-store';

/** Routes for signed-in users. The API enforces this too; the guard only avoids showing pages that would fail. */
export const authGuard: CanActivateFn = (_route, state) =>
  inject(AuthStore).isAuthenticated()
    ? true
    : inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });

/** Login and register pages: a signed-in user goes straight to the dashboard. */
export const guestGuard: CanActivateFn = () =>
  inject(AuthStore).isAuthenticated() ? inject(Router).createUrlTree(['/dashboard']) : true;
