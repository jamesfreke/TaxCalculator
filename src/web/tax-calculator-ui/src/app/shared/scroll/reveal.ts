import { DOCUMENT } from '@angular/common';
import { afterNextRender, DestroyRef, Directive, ElementRef, inject, input, numberAttribute } from '@angular/core';
import { prefersReducedMotion } from './page-scroll';

/**
 * Fades the element up into place the first time it scrolls into view. The styling lives in
 * styles.scss (.reveal / .revealed). Where it cannot work, or the reader prefers reduced motion,
 * the element is left visible and untouched.
 */
@Directive({ selector: '[appReveal]' })
export class Reveal {
  /** Milliseconds to wait before animating, for staggering siblings that appear together. */
  readonly revealDelay = input(0, { transform: numberAttribute });

  constructor() {
    const element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const view = inject(DOCUMENT).defaultView;
    const destroyRef = inject(DestroyRef);

    afterNextRender(() => {
      if (!view || typeof IntersectionObserver !== 'function' || prefersReducedMotion(view)) {
        return;
      }

      if (this.revealDelay() > 0) {
        element.style.setProperty('--reveal-delay', `${this.revealDelay()}ms`);
      }
      element.classList.add('reveal');
      const observer = new IntersectionObserver(
        (entries) => {
          if (entries.some((entry) => entry.isIntersecting)) {
            element.classList.add('revealed');
            observer.disconnect();
          }
        },
        // Wait until the element is a little way into the screen, not just touching its edge.
        { rootMargin: '0px 0px -8% 0px' },
      );
      observer.observe(element);
      destroyRef.onDestroy(() => observer.disconnect());
    });
  }
}
