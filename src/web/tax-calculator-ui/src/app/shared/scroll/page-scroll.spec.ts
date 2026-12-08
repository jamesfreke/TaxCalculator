import { TestBed } from '@angular/core/testing';
import { PageScroll, scrollMetrics } from './page-scroll';

describe('scrollMetrics', () => {
  it('reports a page that fits on screen as not scrollable', () => {
    expect(scrollMetrics(0, 800, 800)).toEqual({ progress: 0, scrolled: false, scrollable: false, pastFirstScreen: false });
  });

  it('ignores a few pixels of overflow', () => {
    expect(scrollMetrics(0, 850, 800).scrollable).toBe(false);
  });

  it('measures progress through a long page', () => {
    const metrics = scrollMetrics(600, 2000, 800);

    expect(metrics.progress).toBe(0.5);
    expect(metrics.scrolled).toBe(true);
    expect(metrics.scrollable).toBe(true);
    expect(metrics.pastFirstScreen).toBe(true);
  });

  it('is not past the first screen after a small scroll', () => {
    const metrics = scrollMetrics(100, 2000, 800);

    expect(metrics.scrolled).toBe(true);
    expect(metrics.pastFirstScreen).toBe(false);
  });

  it('keeps progress between 0 and 1 when the browser overscrolls', () => {
    expect(scrollMetrics(-50, 2000, 800).progress).toBe(0);
    expect(scrollMetrics(5000, 2000, 800).progress).toBe(1);
  });
});

describe('PageScroll', () => {
  function setPage(scrollY: number, scrollHeight: number, innerHeight: number): void {
    Object.defineProperty(window, 'scrollY', { configurable: true, value: scrollY });
    Object.defineProperty(window, 'innerHeight', { configurable: true, value: innerHeight });
    Object.defineProperty(document.documentElement, 'scrollHeight', { configurable: true, value: scrollHeight });
  }

  afterEach(() => setPage(0, 0, 768));

  it('starts at the top of a short page', () => {
    setPage(0, 600, 800);
    const scroll = TestBed.inject(PageScroll);

    expect(scroll.scrolled()).toBe(false);
    expect(scroll.scrollable()).toBe(false);
    expect(scroll.pastFirstScreen()).toBe(false);
  });

  it('updates its state and tracked elements when measured', () => {
    setPage(0, 2000, 800);
    const scroll = TestBed.inject(PageScroll);
    const element = document.createElement('div');
    const stop = scroll.trackProgress(element);
    expect(element.style.getPropertyValue('--scroll-progress')).toBe('0.0000');

    setPage(900, 2000, 800);
    scroll.measure();

    expect(scroll.scrolled()).toBe(true);
    expect(scroll.scrollable()).toBe(true);
    expect(scroll.pastFirstScreen()).toBe(true);
    expect(element.style.getPropertyValue('--scroll-progress')).toBe('0.7500');

    stop();
    setPage(1200, 2000, 800);
    scroll.measure();
    expect(element.style.getPropertyValue('--scroll-progress')).toBe('0.7500');
  });

  it('scrolls back to the top', () => {
    const scrollTo = vi.spyOn(window, 'scrollTo').mockImplementation(() => undefined);

    TestBed.inject(PageScroll).scrollToTop(false);

    expect(scrollTo).toHaveBeenCalledWith({ top: 0, behavior: 'auto' });
    scrollTo.mockRestore();
  });
});
