import { Component } from '@angular/core';
import { NotebookPage } from './notebook-page';
import { SpiralBinding } from './spiral-binding';

/**
 * The open notebook: `[startPage]` content, the spiral, then the rest. Small screens stack the pages
 * without the spiral; a parent can hide one of them to show a page at a time.
 */
@Component({
  selector: 'app-notebook-shell',
  imports: [NotebookPage, SpiralBinding],
  template: `
    <app-notebook-page side="start"><ng-content select="[startPage]" /></app-notebook-page>
    <app-spiral-binding />
    <app-notebook-page side="end"><ng-content /></app-notebook-page>
  `,
  styles: `
    :host {
      display: grid;
      align-content: start;
      inline-size: 100%;
      max-inline-size: 42rem;
      margin-inline: auto;
      background: var(--surface);
    }
    app-spiral-binding {
      display: none;
    }
    @media (max-width: 59.99rem) {
      :host(.show-start) app-notebook-page.end,
      :host(.show-end) app-notebook-page.start {
        display: none;
      }
    }
    @media (min-width: 60rem) {
      :host {
        grid-template-columns: minmax(0, 1fr) 36px minmax(0, 1fr);
        align-content: stretch;
        max-inline-size: 73.75rem;
        min-block-size: calc(100dvh - 3rem);
        overflow: clip;
        border: 1px solid var(--outline-variant);
        border-radius: 20px;
        box-shadow: var(--notebook-shadow);
      }
      app-spiral-binding {
        display: flex;
      }
    }
  `,
})
export class NotebookShell {}
