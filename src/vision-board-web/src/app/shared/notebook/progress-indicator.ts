import { Component, inject, input } from '@angular/core';
import { I18nService } from '../../i18n/i18n.service';

@Component({
  selector: 'app-progress-indicator',
  template: `
    <div
      class="track"
      role="progressbar"
      aria-valuemin="0"
      aria-valuemax="100"
      [attr.aria-valuenow]="percent()"
      [attr.aria-valuetext]="label()"
      [attr.aria-label]="t().progressLabel"
    >
      <div class="fill" [style.inline-size.%]="percent()"></div>
    </div>
    <span aria-hidden="true"><bdi>{{ label() }}</bdi></span>
  `,
  styles: `
    :host {
      display: flex;
      align-items: center;
      gap: 0.5rem;
    }
    .track {
      flex: 1;
      block-size: 0.5rem;
      overflow: hidden;
      border-radius: 999px;
      background: var(--surface-container-highest);
    }
    .fill {
      block-size: 100%;
      border-radius: inherit;
      background: var(--primary);
      transition: inline-size 360ms cubic-bezier(0.22, 1, 0.36, 1);
    }
    span {
      color: var(--on-surface-variant);
      font-size: 0.75rem;
      font-variant-numeric: tabular-nums;
    }
  `,
})
export class ProgressIndicator {
  /** 0 to 100. */
  readonly percent = input.required<number>();
  readonly label = input.required<string>();
  protected readonly t = inject(I18nService).t;
}
