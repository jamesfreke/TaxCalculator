import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Reveal } from './reveal';

@Component({
  imports: [Reveal],
  template: `<p appReveal revealDelay="120">Hello</p>`,
})
class Host {}

/** Stands in for the browser's observer so a test can say when the element comes into view. */
class FakeIntersectionObserver {
  static instances: FakeIntersectionObserver[] = [];
  readonly observed: Element[] = [];
  disconnected = false;

  constructor(private readonly callback: IntersectionObserverCallback) {
    FakeIntersectionObserver.instances.push(this);
  }

  observe(element: Element): void {
    this.observed.push(element);
  }

  disconnect(): void {
    this.disconnected = true;
  }

  enter(isIntersecting: boolean): void {
    this.callback([{ isIntersecting } as IntersectionObserverEntry], this as unknown as IntersectionObserver);
  }
}

describe('Reveal', () => {
  async function render(): Promise<HTMLElement> {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    return (fixture.nativeElement as HTMLElement).querySelector('p')!;
  }

  beforeEach(() => {
    FakeIntersectionObserver.instances = [];
  });

  afterEach(() => vi.unstubAllGlobals());

  it('leaves content visible where it cannot observe scrolling', async () => {
    vi.stubGlobal('IntersectionObserver', undefined);

    const element = await render();

    expect(element.classList).not.toContain('reveal');
  });

  it('leaves content visible for readers who prefer reduced motion', async () => {
    vi.stubGlobal('IntersectionObserver', FakeIntersectionObserver);
    vi.stubGlobal('matchMedia', () => ({ matches: true }));

    const element = await render();

    expect(element.classList).not.toContain('reveal');
    expect(FakeIntersectionObserver.instances).toHaveLength(0);
  });

  it('hides the element until it scrolls into view, then reveals it once', async () => {
    vi.stubGlobal('IntersectionObserver', FakeIntersectionObserver);
    vi.stubGlobal('matchMedia', () => ({ matches: false }));

    const element = await render();
    const observer = FakeIntersectionObserver.instances[0];

    expect(element.classList).toContain('reveal');
    expect(element.classList).not.toContain('revealed');
    expect(element.style.getPropertyValue('--reveal-delay')).toBe('120ms');
    expect(observer.observed).toEqual([element]);

    observer.enter(false);
    expect(element.classList).not.toContain('revealed');

    observer.enter(true);
    expect(element.classList).toContain('revealed');
    expect(observer.disconnected).toBe(true);
  });
});
