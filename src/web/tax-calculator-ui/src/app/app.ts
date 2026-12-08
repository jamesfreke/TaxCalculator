import { Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatToolbarModule } from '@angular/material/toolbar';
import { NavigationEnd, NavigationStart, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthStore } from './core/auth/auth-store';
import { PageScroll } from './shared/scroll/page-scroll';
import { ScrollProgress } from './shared/scroll/scroll-progress';

/** The route without its query string or fragment. */
function pathOf(url: string): string {
  return url.split(/[?#]/)[0];
}

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, MatToolbarModule, MatButtonModule, ScrollProgress],
  templateUrl: './app.html',
  styleUrl: './app.scss',
  host: {
    '(document:keydown.escape)': 'closeMenu(true)',
    '(document:click)': 'closeIfOutside($event)',
  },
})
export class App {
  protected readonly auth = inject(AuthStore);
  protected readonly scroll = inject(PageScroll);

  protected readonly links = [
    { path: '/dashboard', label: 'Dashboard' },
    { path: '/invoices', label: 'Invoices' },
    { path: '/expenses', label: 'Expenses' },
    { path: '/clients', label: 'Clients' },
    { path: '/tax-year', label: 'Tax year' },
    { path: '/calculations', label: 'Calculations' },
  ];

  /** The small-screen menu; on wider screens the links sit in the toolbar and this stays closed. */
  protected readonly menuOpen = signal(false);

  private readonly header = viewChild.required<ElementRef<HTMLElement>>('header');
  private readonly menuToggle = viewChild.required<ElementRef<HTMLButtonElement>>('menuToggle');

  constructor() {
    let path: string | null = null;
    let viaHistory = false;

    inject(Router)
      .events.pipe(takeUntilDestroyed())
      .subscribe((event) => {
        if (event instanceof NavigationStart) {
          viaHistory = event.navigationTrigger === 'popstate';
        } else if (event instanceof NavigationEnd) {
          this.menuOpen.set(false);

          // A new page starts at the top. Filtering or paging a list only changes the query string,
          // so it stays put, and back/forward is left to the browser, which restores the old position.
          const next = pathOf(event.urlAfterRedirects);
          if (path !== null && next !== path && !viaHistory) {
            this.scroll.scrollToTop(false);
          }
          path = next;
        }
      });
  }

  protected toggleMenu(): void {
    this.menuOpen.update((open) => !open);
  }

  /** Escape returns focus to the toggle so keyboard users are not left on a hidden link. */
  protected closeMenu(restoreFocus = false): void {
    if (!this.menuOpen()) {
      return;
    }
    this.menuOpen.set(false);
    if (restoreFocus) {
      this.menuToggle().nativeElement.focus();
    }
  }

  protected closeIfOutside(event: MouseEvent): void {
    if (this.menuOpen() && !this.header().nativeElement.contains(event.target as Node)) {
      this.menuOpen.set(false);
    }
  }

  protected logout(): void {
    this.menuOpen.set(false);
    this.auth.logout().subscribe();
  }
}
