import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { I18nService } from '../../i18n/i18n.service';

/** Says plainly that a section is not built yet. Phase 5 replaces it. */
@Component({
  selector: 'app-coming-page',
  imports: [RouterLink],
  template: `
    <h2>{{ t().edit }}</h2>
    <p>{{ t().comingEdit }}</p>
    <a class="primary" routerLink="/templates">{{ t().templates }}</a>
  `,
  styles: `
    :host {
      display: grid;
      justify-items: start;
      gap: 1rem;
    }
  `,
})
export class ComingPage {
  protected readonly t = inject(I18nService).t;
}
