import { Component, input } from '@angular/core';

/** One paper page. The shadow falls on the side next to the spiral. */
@Component({
  selector: 'app-notebook-page',
  template: '<ng-content />',
  host: { '[class]': 'side()' },
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 1rem;
      min-inline-size: 0;
      padding: 1.25rem 1rem;
      background: var(--surface);
    }
    @media (min-width: 60rem) {
      :host {
        padding: 1.5rem;
      }
      :host(.start) {
        box-shadow: inset calc(-1.5rem * var(--inline-direction)) 0 1.5rem -1.5rem rgb(32 26 24 / 18%);
      }
      :host(.end) {
        box-shadow: inset calc(1.5rem * var(--inline-direction)) 0 1.5rem -1.5rem rgb(32 26 24 / 18%);
      }
    }
  `,
})
export class NotebookPage {
  readonly side = input.required<'start' | 'end'>();
}
