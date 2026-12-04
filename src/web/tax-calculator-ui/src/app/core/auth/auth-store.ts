import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, finalize, map, Observable, of, shareReplay, tap } from 'rxjs';
import { AuthResponse, LoginRequest, Profile, RegisterRequest } from '../api/models';

interface Session {
  accessToken: string;
  profile: Profile;
}

/**
 * Holds the signed-in session. The access token lives only in memory; the refresh token is an HttpOnly
 * cookie the browser sends to /api/auth automatically, so a page reload restores the session via refresh().
 */
@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly session = signal<Session | null>(null);
  private refreshInFlight: Observable<string | null> | null = null;

  readonly profile = computed(() => this.session()?.profile ?? null);
  readonly isAuthenticated = computed(() => this.session() !== null);

  accessToken(): string | null {
    return this.session()?.accessToken ?? null;
  }

  login(request: LoginRequest): Observable<Profile> {
    return this.http.post<AuthResponse>('/api/auth/login', request).pipe(map((response) => this.start(response)));
  }

  register(request: RegisterRequest): Observable<Profile> {
    return this.http.post<AuthResponse>('/api/auth/register', request).pipe(map((response) => this.start(response)));
  }

  /** Swaps the refresh cookie for a new access token. Concurrent callers share one request. */
  refresh(): Observable<string | null> {
    this.refreshInFlight ??= this.http.post<AuthResponse>('/api/auth/refresh', null).pipe(
      map((response) => {
        this.start(response);
        return response.accessToken;
      }),
      catchError(() => {
        this.session.set(null);
        return of(null);
      }),
      finalize(() => (this.refreshInFlight = null)),
      shareReplay(1),
    );
    return this.refreshInFlight;
  }

  /** Called once at start-up so a reload keeps the user signed in. */
  restoreSession(): Observable<unknown> {
    return this.refresh();
  }

  logout(): Observable<unknown> {
    return this.http.post('/api/auth/logout', null).pipe(
      catchError(() => of(null)),
      tap(() => {
        this.session.set(null);
        void this.router.navigateByUrl('/');
      }),
    );
  }

  /** The session could not be renewed: send the user to sign in, then back to where they were. */
  sessionExpired(): void {
    this.session.set(null);
    void this.router.navigate(['/login'], { queryParams: { returnUrl: this.router.url } });
  }

  updateProfile(profile: Profile): void {
    this.session.update((session) => (session ? { ...session, profile } : session));
  }

  private start(response: AuthResponse): Profile {
    this.session.set({ accessToken: response.accessToken, profile: response.profile });
    return response.profile;
  }
}
