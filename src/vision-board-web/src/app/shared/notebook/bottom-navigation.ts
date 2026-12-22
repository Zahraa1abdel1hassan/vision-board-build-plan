import { Component, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { I18nService } from '../../i18n/i18n.service';
import { Icon } from '../icon';
import { Section, sections } from './sections';

/** Small screens: a fixed bar. It includes the cover, because only one page is visible at a time. */
@Component({
  selector: 'app-bottom-navigation',
  imports: [Icon, RouterLink],
  template: `
    <nav [attr.aria-label]="t().sections">
      @for (item of items; track item.name) {
        <a [routerLink]="item.path" [attr.aria-current]="item.name === active() ? 'page' : null">
          <span><app-icon [name]="item.name" /></span>{{ t()[item.name] }}
        </a>
      }
    </nav>
  `,
  styles: `
    nav {
      position: fixed;
      inset-inline: 0;
      inset-block-end: 0;
      z-index: 10;
      display: grid;
      grid-template-columns: repeat(5, 1fr);
      padding: 0.375rem 0.25rem calc(0.375rem + env(safe-area-inset-bottom));
      border-block-start: 1px solid var(--outline-variant);
      background: var(--surface-container-low);
      box-shadow: 0 -4px 16px rgb(32 26 24 / 6%);
    }
    a {
      display: grid;
      justify-items: center;
      gap: 0.125rem;
      min-block-size: 3rem;
      border-radius: 10px;
      color: var(--on-surface-variant);
      font-size: 0.75rem;
      font-weight: 600;
      text-decoration: none;
      touch-action: manipulation;
    }
    span {
      display: grid;
      place-items: center;
      inline-size: 3.25rem;
      block-size: 1.75rem;
      border-radius: 999px;
      transition: background-color 140ms ease-out;
    }
    a[aria-current] {
      color: var(--primary);
    }
    a[aria-current] span {
      background: var(--primary);
      color: var(--on-primary);
    }
    @media (min-width: 60rem) {
      nav {
        display: none;
      }
    }
  `,
})
export class BottomNavigation {
  readonly active = input.required<Section>();
  protected readonly t = inject(I18nService).t;
  protected readonly items = sections;
}
