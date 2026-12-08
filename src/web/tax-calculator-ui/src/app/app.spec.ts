import { Component, computed, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { App } from './app';
import { Profile } from './core/api/models';
import { AuthStore } from './core/auth/auth-store';

@Component({ template: '' })
class Blank {}

describe('App shell menu', () => {
  const profile = signal<Profile | null>(null);

  async function render() {
    TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter([{ path: '**', component: Blank }]),
        {
          provide: AuthStore,
          useValue: {
            profile,
            isAuthenticated: computed(() => profile() !== null),
            logout: () => of(null),
          },
        },
      ],
    });
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const toggle = element.querySelector<HTMLButtonElement>('.menu-toggle')!;
    const menu = element.querySelector<HTMLElement>('#mobile-menu')!;
    return { fixture, element, toggle, menu };
  }

  // jsdom has no scrolling, so stand in for it and watch what the shell asks for.
  let scrollTo: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    profile.set(null);
    scrollTo = vi.spyOn(window, 'scrollTo').mockImplementation(() => undefined);
  });

  afterEach(() => scrollTo.mockRestore());

  it('starts closed and inert', async () => {
    const { toggle, menu } = await render();

    expect(toggle.getAttribute('aria-expanded')).toBe('false');
    expect(toggle.getAttribute('aria-label')).toBe('Open menu');
    expect(menu.classList).not.toContain('open');
    expect(menu.inert).toBe(true);
  });

  it('opens and closes from the toggle, switching to the close icon', async () => {
    const { fixture, toggle, menu } = await render();

    toggle.click();
    await fixture.whenStable();
    expect(toggle.getAttribute('aria-expanded')).toBe('true');
    expect(toggle.getAttribute('aria-label')).toBe('Close menu');
    expect(toggle.classList).toContain('open');
    expect(menu.classList).toContain('open');
    expect(menu.inert).toBe(false);

    toggle.click();
    await fixture.whenStable();
    expect(menu.classList).not.toContain('open');
  });

  it('closes after navigating', async () => {
    const { fixture, toggle, menu } = await render();
    toggle.click();
    await fixture.whenStable();

    await TestBed.inject(Router).navigateByUrl('/invoices');
    await fixture.whenStable();

    expect(menu.classList).not.toContain('open');
  });

  it('starts a new page at the top but stays put when only the query changes', async () => {
    const { fixture } = await render();
    const router = TestBed.inject(Router);

    await router.navigateByUrl('/invoices');
    await fixture.whenStable();
    scrollTo.mockClear();

    await router.navigateByUrl('/invoices?page=2');
    await fixture.whenStable();
    expect(scrollTo).not.toHaveBeenCalled();

    await router.navigateByUrl('/expenses');
    await fixture.whenStable();
    expect(scrollTo).toHaveBeenCalledWith({ top: 0, behavior: 'auto' });
  });

  it('has a back-to-top button that stays out of the way at the top of the page', async () => {
    const { element } = await render();
    const button = element.querySelector<HTMLButtonElement>('.back-to-top')!;

    expect(button.getAttribute('aria-label')).toBe('Back to top');
    expect(button.classList).not.toContain('visible');
    expect(button.inert).toBe(true);

    button.click();
    expect(scrollTo).toHaveBeenCalledWith({ top: 0, behavior: 'smooth' });
  });

  it('closes on Escape and returns focus to the toggle', async () => {
    const { fixture, toggle, menu } = await render();
    // jsdom's window is desktop width, where the toggle is hidden and cannot take real focus.
    const focus = vi.spyOn(toggle, 'focus');
    toggle.click();
    await fixture.whenStable();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    await fixture.whenStable();

    expect(menu.classList).not.toContain('open');
    expect(focus).toHaveBeenCalled();
  });

  it('closes when clicking outside the header', async () => {
    const { fixture, toggle, menu } = await render();
    toggle.click();
    await fixture.whenStable();

    document.body.click();
    await fixture.whenStable();

    expect(menu.classList).not.toContain('open');
  });

  it('shows sign-in options to visitors', async () => {
    const { menu } = await render();

    expect([...menu.querySelectorAll('.menu-item')].map((i) => i.textContent?.trim())).toEqual([
      'Tax estimator',
      'Sign in',
      'Create account',
    ]);
  });

  it('shows the app pages to signed-in users', async () => {
    profile.set({ email: 'jo@example.com', firstName: 'Jo', lastName: 'Bloggs', taxRegion: 'RestOfUk', studentLoanPlans: [] });
    const { menu } = await render();

    const items = [...menu.querySelectorAll('.menu-item')].map((i) => i.textContent?.trim());
    expect(items).toContain('Invoices');
    expect(items).toContain('Profile (Jo)');
    expect(items.at(-1)).toBe('Sign out');
  });
});
