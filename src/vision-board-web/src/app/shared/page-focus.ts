import { Directive, ElementRef, afterNextRender, inject } from '@angular/core';

/** Moves focus into a newly opened page, so keyboard and screen reader users do not start over. */
@Directive({ selector: 'main[appPageFocus]', host: { tabindex: '-1' } })
export class PageFocus {
  constructor() {
    const main = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    afterNextRender(() => {
      if (document.activeElement === document.body) main.focus({ preventScroll: true });
    });
  }
}
