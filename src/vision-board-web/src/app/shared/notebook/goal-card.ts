import { Component, computed, inject, input, output } from '@angular/core';
import { I18nService } from '../../i18n/i18n.service';
import { GoalContent } from '../../models/board';
import { ProgressIndicator } from './progress-indicator';

@Component({
  selector: 'app-goal-card',
  imports: [ProgressIndicator],
  template: `
    @let g = goal();
    <div class="summary">
      <h3 [id]="'goal-' + number()">{{ i18n.number(number()) }}. <bdi>{{ g.title }}</bdi></h3>
      <span class="date">{{ i18n.monthYear(g.targetMonth, year()) }}</span>
      <app-progress-indicator [percent]="(g.progress?.ratio ?? 0) * 100" [label]="label()" />
    </div>
    <button
      class="primary"
      type="button"
      [id]="'open-' + number()"
      [attr.aria-labelledby]="'open-' + number() + ' goal-' + number()"
      (click)="opened.emit()"
    >
      {{ i18n.t().plan }}
    </button>
  `,
  styles: `
    :host {
      display: flex;
      align-items: center;
      gap: 1rem;
      padding: 0.5rem;
      border: 1px solid var(--outline-variant);
      border-radius: 14px;
      background: var(--surface-container-low);
    }
    .summary {
      display: grid;
      flex: 1;
      grid-template-columns: 1fr auto;
      gap: 0.25rem 0.5rem;
      min-inline-size: 0;
      padding-inline-start: 0.25rem;
    }
    h3 {
      font-size: 1rem;
      overflow-wrap: anywhere;
    }
    .date {
      color: var(--on-surface-variant);
      font-size: 0.75rem;
      line-height: 1.5rem;
    }
    app-progress-indicator {
      grid-column: 1 / -1;
    }
    button {
      padding-inline: 1rem;
      font-size: 0.75rem;
    }
  `,
})
export class GoalCard {
  readonly goal = input.required<GoalContent>();
  readonly number = input.required<number>();
  readonly year = input.required<number>();
  readonly opened = output<void>();

  protected readonly i18n = inject(I18nService);
  protected readonly label = computed(() => progressText(this.i18n, this.goal()));
}

/** "١٠٥ / ٣٥٠ صفحة" for numeric goals, otherwise a percentage. */
export function progressText(i18n: I18nService, goal: GoalContent): string {
  return goal.numericTarget === null
    ? i18n.percent(goal.progress?.ratio ?? 0)
    : `${i18n.number(goal.progress?.done ?? 0)} / ${i18n.number(goal.numericTarget)} ${goal.unit ?? ''}`;
}
