import { Component, inject, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { I18nService } from '../../i18n/i18n.service';
import { TemplateSummary } from '../../models/template';
import { Language } from '../../models/user';

@Component({
  selector: 'app-template-card',
  imports: [RouterLink],
  template: `
    @let item = template();
    <img [src]="'images/' + item.imageKey + '.webp'" alt="" width="1000" height="747" loading="lazy" />
    <div class="body" [lang]="language()">
      <div class="row">
        <span class="category">{{ item.categoryName }}</span>
        <span class="languages" dir="ltr">{{ item.languages.join(' / ') }}</span>
      </div>
      <h2 [id]="item.id">{{ i18n.number(number()) }}. <bdi>{{ item.name }}</bdi></h2>
      <p dir="auto">{{ item.summary }}</p>
      <div class="row counts">
        <span>{{ i18n.count('goal', item.goalCount) }}</span>
        <span>{{ i18n.count('stage', item.stageCount) }} • {{ i18n.count('task', item.taskCount) }}</span>
      </div>
      <div class="actions">
        <a
          class="secondary"
          [routerLink]="['/templates', item.id]"
          [queryParams]="{ lang: language() }"
          [id]="'preview-' + item.id"
          [attr.aria-labelledby]="'preview-' + item.id + ' ' + item.id"
        >{{ i18n.t().preview }}</a>
        <button
          class="primary"
          type="button"
          [disabled]="busy()"
          [id]="'use-' + item.id"
          [attr.aria-labelledby]="'use-' + item.id + ' ' + item.id"
          (click)="used.emit()"
        >{{ i18n.t().useTemplate }}</button>
      </div>
    </div>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      padding: 0.5rem;
      border: 1px solid var(--outline-variant);
      border-radius: 14px;
      background: var(--surface-container-low);
    }
    img {
      inline-size: 100%;
      block-size: auto;
      aspect-ratio: 4 / 3;
      object-fit: cover;
      border: 1px solid var(--outline-variant);
      border-radius: 10px;
    }
    .body {
      display: flex;
      flex: 1;
      flex-direction: column;
      gap: 0.375rem;
      padding: 1rem 0.5rem 0.5rem;
    }
    .row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 0.5rem;
      font-size: 0.75rem;
    }
    .category,
    .languages {
      padding: 0.0625rem 0.5rem;
      border-radius: 999px;
      background: var(--primary-tint);
      color: var(--on-primary-tint);
      font-weight: 600;
    }
    .languages {
      border: 1px solid var(--outline-variant);
      background: var(--surface);
      color: var(--on-surface-variant);
      text-transform: uppercase;
    }
    h2 {
      font: 700 1.375rem/1.875rem var(--font-display);
    }
    p {
      flex: 1;
      color: var(--on-surface-variant);
      font-size: 0.875rem;
      text-align: var(--page-start);
    }
    .counts {
      padding-block-start: 0.5rem;
      border-block-start: 1px solid var(--outline-variant);
      color: var(--on-surface-variant);
      font-weight: 600;
    }
    .actions {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 0.5rem;
      margin-block-start: 0.375rem;
    }
    .actions > * {
      padding-inline: 0.5rem;
    }
  `,
})
export class TemplateCard {
  readonly template = input.required<TemplateSummary>();
  readonly number = input.required<number>();
  /** The language of the template's text. */
  readonly language = input.required<Language>();
  readonly busy = input(false);
  readonly used = output<void>();
  protected readonly i18n = inject(I18nService);
}
