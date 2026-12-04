import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { authInterceptor } from './auth-interceptor';
import { AuthStore } from './auth-store';
import { AUTH_RESPONSE } from './auth-store.spec';

describe('authInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let store: AuthStore;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    store = TestBed.inject(AuthStore);
  });

  afterEach(() => backend.verify());

  function signIn(): void {
    store.login({ email: 'jo@example.com', password: 'secret' }).subscribe();
    backend.expectOne('/api/auth/login').flush(AUTH_RESPONSE);
  }

  it('adds the bearer token to API calls', () => {
    signIn();
    http.get('/api/invoices').subscribe();

    expect(backend.expectOne('/api/invoices').request.headers.get('Authorization')).toBe('Bearer access-1');
  });

  it('does not add a token to auth endpoints or other origins', () => {
    signIn();
    http.post('/api/auth/refresh', null).subscribe();
    http.get('https://example.com/data').subscribe();

    expect(backend.expectOne('/api/auth/refresh').request.headers.has('Authorization')).toBe(false);
    expect(backend.expectOne('https://example.com/data').request.headers.has('Authorization')).toBe(false);
  });

  it('refreshes once on 401 and retries with the new token', () => {
    signIn();
    let body: unknown;
    http.get('/api/invoices').subscribe((b) => (body = b));

    backend.expectOne('/api/invoices').flush(null, { status: 401, statusText: 'Unauthorized' });
    backend.expectOne('/api/auth/refresh').flush({ ...AUTH_RESPONSE, accessToken: 'access-2' });
    const retry = backend.expectOne('/api/invoices');
    expect(retry.request.headers.get('Authorization')).toBe('Bearer access-2');
    retry.flush({ items: [] });

    expect(body).toEqual({ items: [] });
  });

  it('ends the session when the refresh fails', () => {
    signIn();
    const expired = vi.spyOn(store, 'sessionExpired').mockImplementation(() => undefined);
    let status = 0;
    http.get('/api/invoices').subscribe({ error: (e) => (status = e.status) });

    backend.expectOne('/api/invoices').flush(null, { status: 401, statusText: 'Unauthorized' });
    backend.expectOne('/api/auth/refresh').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(status).toBe(401);
    expect(expired).toHaveBeenCalled();
  });

  it('passes other errors straight through', () => {
    signIn();
    let status = 0;
    http.get('/api/invoices/1').subscribe({ error: (e) => (status = e.status) });

    backend.expectOne('/api/invoices/1').flush(null, { status: 404, statusText: 'Not Found' });

    expect(status).toBe(404);
  });
});
