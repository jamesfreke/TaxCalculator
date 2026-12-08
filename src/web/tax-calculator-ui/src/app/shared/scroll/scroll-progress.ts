import { DestroyRef, Directive, ElementRef, inject } from '@angular/core';
import { PageScroll } from './page-scroll';

/** Gives the element a --scroll-progress custom property (0 to 1) that follows the page scroll. */
@Directive({ selector: '[appScrollProgress]' })
export class ScrollProgress {
  constructor() {
    const stop = inject(PageScroll).trackProgress(inject<ElementRef<HTMLElement>>(ElementRef).nativeElement);
    inject(DestroyRef).onDestroy(stop);
  }
}
