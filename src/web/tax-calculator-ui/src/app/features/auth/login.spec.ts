import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AUTH_RESPONSE } from '../../core/auth/auth-store.spec';
import { Login, safeReturnUrl } from './login';

describe('Login', () => {
  it.each([
    [undefined, '/dashboard'],
    ['/invoices?page=2', '/invoices?page=2'],
    ['https://evil.example', '/dashboard'],
    ['//evil.example', '/dashboard'],
  ])('safeReturnUrl(%s) is %s', (input, expected) => {
    expect(safeReturnUrl(input)).toBe(expected);
  });

  it('signs in and follows the return URL', async () => {
    TestBed.configureTestingModule({
      imports: [Login],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const fixture = TestBed.createComponent(Login);
    fixture.componentRef.setInput('returnUrl', '/expenses');
    await fixture.whenStable();

    fixture.componentInstance['form'].setValue({ email: 'jo@example.com', password: 'correct horse battery' });
    fixture.componentInstance['submit']();
    TestBed.inject(HttpTestingController).expectOne('/api/auth/login').flush(AUTH_RESPONSE);

    expect(navigate).toHaveBeenCalledWith('/expenses');
  });

  it('shows a failed sign-in message', async () => {
    TestBed.configureTestingModule({
      imports: [Login],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    const fixture = TestBed.createComponent(Login);
    await fixture.whenStable();

    fixture.componentInstance['form'].setValue({ email: 'jo@example.com', password: 'wrong' });
    fixture.componentInstance['submit']();
    TestBed.inject(HttpTestingController)
      .expectOne('/api/auth/login')
      .flush({ status: 401, detail: 'Email or password is incorrect.' }, { status: 401, statusText: 'Unauthorized' });

    expect(fixture.componentInstance['formError']()).toBe('Email or password is incorrect.');
  });
});
