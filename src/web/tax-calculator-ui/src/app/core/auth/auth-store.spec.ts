import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthResponse } from '../api/models';
import { AuthStore } from './auth-store';

export const AUTH_RESPONSE: AuthResponse = {
  accessToken: 'access-1',
  accessTokenExpiresAt: '2026-12-04T12:15:00Z',
  profile: { email: 'jo@example.com', firstName: 'Jo', lastName: 'Bloggs', taxRegion: 'Scotland', studentLoanPlans: ['Plan4'] },
};

describe('AuthStore', () => {
  let store: AuthStore;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    store = TestBed.inject(AuthStore);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('starts signed out', () => {
    expect(store.isAuthenticated()).toBe(false);
    expect(store.accessToken()).toBeNull();
  });

  it('login stores the session', () => {
    let profileName = '';
    store.login({ email: 'jo@example.com', password: 'secret' }).subscribe((p) => (profileName = p.firstName));

    const request = http.expectOne('/api/auth/login');
    expect(request.request.method).toBe('POST');
    request.flush(AUTH_RESPONSE);

    expect(profileName).toBe('Jo');
    expect(store.isAuthenticated()).toBe(true);
    expect(store.accessToken()).toBe('access-1');
    expect(store.profile()?.taxRegion).toBe('Scotland');
  });

  it('refresh replaces the access token', () => {
    let token: string | null = null;
    store.refresh().subscribe((t) => (token = t));
    http.expectOne('/api/auth/refresh').flush({ ...AUTH_RESPONSE, accessToken: 'access-2' });

    expect(token).toBe('access-2');
    expect(store.accessToken()).toBe('access-2');
  });

  it('concurrent refreshes share one request', () => {
    const tokens: (string | null)[] = [];
    store.refresh().subscribe((t) => tokens.push(t));
    store.refresh().subscribe((t) => tokens.push(t));

    http.expectOne('/api/auth/refresh').flush(AUTH_RESPONSE);

    expect(tokens).toEqual(['access-1', 'access-1']);
  });

  it('a failed refresh ends the session without erroring', () => {
    let token: string | null = 'unset';
    store.refresh().subscribe((t) => (token = t));
    http.expectOne('/api/auth/refresh').flush({ detail: 'expired' }, { status: 401, statusText: 'Unauthorized' });

    expect(token).toBeNull();
    expect(store.isAuthenticated()).toBe(false);
  });

  it('logout clears the session and returns home', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    store.login({ email: 'jo@example.com', password: 'secret' }).subscribe();
    http.expectOne('/api/auth/login').flush(AUTH_RESPONSE);

    store.logout().subscribe();
    http.expectOne('/api/auth/logout').flush(null, { status: 204, statusText: 'No Content' });

    expect(store.isAuthenticated()).toBe(false);
    expect(navigate).toHaveBeenCalledWith('/');
  });

  it('updateProfile changes the signed-in profile', () => {
    store.login({ email: 'jo@example.com', password: 'secret' }).subscribe();
    http.expectOne('/api/auth/login').flush(AUTH_RESPONSE);

    store.updateProfile({ ...AUTH_RESPONSE.profile, firstName: 'Joanne' });

    expect(store.profile()?.firstName).toBe('Joanne');
  });
});
