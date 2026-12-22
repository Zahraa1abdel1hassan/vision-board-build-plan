import { Component, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { I18nService } from '../../i18n/i18n.service';
import { Icon } from '../icon';
import { Section, sections } from './sections';

/** Large screens: tabs at the top of the page. The cover is always visible there, so it has no tab. */
@Component({
  selector: 'app-notebook-tabs',
  imports: [Icon, RouterLink],
  template: `
    <nav [attr.aria-label]="t().sections">
      @for (tab of tabs; track tab.name) {
        @let isActive = tab.name === active() || (tab.name === 'plan' && active() === 'cover');
        <a [routerLink]="tab.path" [class.active]="isActive" [attr.aria-current]="isActive ? 'page' : null">
          <app-icon [name]="tab.name" />{{ t()[tab.name] }}
        </a>
      }
    </nav>
  `,
  styles: `
    :host {
      display: none;
    }
    nav {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 0.25rem;
      padding: 0.25rem;
      border: 1px solid var(--outline-variant);
      border-radius: 999px;
      background: var(--surface-container);
    }
    a {
      display: flex;
      align-items: center;
      justify-content: center;
      gap: 0.375rem;
      min-block-size: 2.75rem;
      border-radius: 999px;
      color: var(--on-surface-variant);
      font-size: 0.875rem;
      font-weight: 600;
      text-decoration: none;
      transition: background-color 140ms ease-out;
    }
    a:hover {
      background: var(--surface-container-high);
      color: var(--on-surface);
    }
    a.active {
      background: var(--primary);
      color: var(--on-primary);
    }
    @media (min-width: 60rem) {
      :host {
        display: block;
      }
    }
  `,
})
export class NotebookTabs {
  readonly active = input.required<Section>();
  protected readonly t = inject(I18nService).t;
  protected readonly tabs = sections.filter((section) => section.name !== 'cover');
}
