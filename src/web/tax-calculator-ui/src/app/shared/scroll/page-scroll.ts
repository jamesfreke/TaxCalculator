import { DOCUMENT } from '@angular/common';
import { DestroyRef, inject, Injectable, signal } from '@angular/core';

export interface ScrollMetrics {
  /** How far down the page the reader is, from 0 (top) to 1 (bottom). */
  progress: number;
  /** The page has moved off the very top. */
  scrolled: boolean;
  /** The content is meaningfully taller than the screen. */
  scrollable: boolean;
  /** The reader is at least most of a screen down, far enough to want a way back up. */
  pastFirstScreen: boolean;
}

/** Below this many pixels of overflow a page counts as fitting on one screen. */
const MIN_SCROLL_DISTANCE = 120;

export function scrollMetrics(scrollTop: number, scrollHeight: number, viewportHeight: number): ScrollMetrics {
  const distance = Math.max(0, scrollHeight - viewportHeight);
  const top = Math.min(Math.max(0, scrollTop), distance);
  return {
    progress: distance > 0 ? top / distance : 0,
    scrolled: top > 8,
    scrollable: distance >= MIN_SCROLL_DISTANCE,
    pastFirstScreen: top > viewportHeight * 0.6,
  };
}

export function prefersReducedMotion(view: Window | null): boolean {
  return view?.matchMedia?.('(prefers-reduced-motion: reduce)').matches ?? false;
}

/**
 * Tracks how far the page is scrolled. The yes/no states are signals; the continuous progress is
 * written straight to registered elements as --scroll-progress so scrolling never triggers change detection.
 */
@Injectable({ providedIn: 'root' })
export class PageScroll {
  private readonly document = inject(DOCUMENT);
  private readonly view = this.document.defaultView;
  private readonly progressElements = new Set<HTMLElement>();
  private frame: number | null = null;
  private progress = 0;

  private readonly scrolledState = signal(false);
  private readonly scrollableState = signal(false);
  private readonly pastFirstScreenState = signal(false);

  readonly scrolled = this.scrolledState.asReadonly();
  readonly scrollable = this.scrollableState.asReadonly();
  readonly pastFirstScreen = this.pastFirstScreenState.asReadonly();

  constructor() {
    const view = this.view;
    if (!view) {
      return;
    }

    const schedule = () => this.schedule();
    view.addEventListener('scroll', schedule, { passive: true });
    view.addEventListener('resize', schedule, { passive: true });

    // The page gets taller or shorter as data loads and routes change, without any scroll event.
    const resizeObserver = typeof ResizeObserver === 'function' ? new ResizeObserver(schedule) : null;
    resizeObserver?.observe(this.document.body);

    inject(DestroyRef).onDestroy(() => {
      view.removeEventListener('scroll', schedule);
      view.removeEventListener('resize', schedule);
      resizeObserver?.disconnect();
      if (this.frame !== null) {
        view.cancelAnimationFrame(this.frame);
      }
    });

    this.measure();
  }

  /** Keeps --scroll-progress up to date on the element. Returns a function that stops doing so. */
  trackProgress(element: HTMLElement): () => void {
    this.progressElements.add(element);
    element.style.setProperty('--scroll-progress', this.progress.toFixed(4));
    return () => this.progressElements.delete(element);
  }

  measure(): void {
    if (!this.view) {
      return;
    }
    const root = this.document.documentElement;
    const metrics = scrollMetrics(this.view.scrollY, root.scrollHeight, this.view.innerHeight);

    this.scrolledState.set(metrics.scrolled);
    this.scrollableState.set(metrics.scrollable);
    this.pastFirstScreenState.set(metrics.pastFirstScreen);

    this.progress = metrics.progress;
    const value = metrics.progress.toFixed(4);
    for (const element of this.progressElements) {
      element.style.setProperty('--scroll-progress', value);
    }
  }

  scrollToTop(smooth = true): void {
    this.view?.scrollTo({ top: 0, behavior: smooth && !prefersReducedMotion(this.view) ? 'smooth' : 'auto' });
  }

  /** At most one measurement per frame, however many scroll events arrive. */
  private schedule(): void {
    if (this.frame !== null || !this.view) {
      return;
    }
    this.frame = this.view.requestAnimationFrame(() => {
      this.frame = null;
      this.measure();
    });
  }
}
