import { Component } from '@angular/core';

@Component({
  selector: 'app-spiral-binding',
  template: `
    @for (ring of rings; track $index) {
      <span></span>
    }
  `,
  host: { 'aria-hidden': 'true' },
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: space-evenly;
      padding-block: 1.5rem;
      border-inline: 1px solid var(--outline-variant);
      background: var(--surface-container-high);
    }
    span {
      inline-size: 1.75rem;
      block-size: 0.75rem;
      border: 2px solid var(--spiral-metal);
      border-radius: 999px;
      background: var(--surface-container);
      box-shadow: inset 0 2px 4px rgb(32 26 24 / 12%);
    }
  `,
})
export class SpiralBinding {
  protected readonly rings = Array.from({ length: 12 });
}
