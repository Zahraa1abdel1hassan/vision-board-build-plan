import { Component, computed, inject, input, output } from '@angular/core';
import { I18nService } from '../../i18n/i18n.service';
import { GoalContent } from '../../models/board';
import { progressText } from './goal-card';
import { GoalChip } from './goal-chip';
import { StageTimeline } from './stage-timeline';

/** The Plan page: goal chips, then the chosen goal and its stages. */
@Component({
  selector: 'app-goal-plan',
  imports: [GoalChip, StageTimeline],
  template: `
    @if (goal(); as goal) {
      <div class="chips" role="group" [attr.aria-label]="t().chooseGoal">
        @for (item of goals(); track $index) {
          <app-goal-chip
            [title]="item.title"
            [number]="$index + 1"
            [selected]="item === goal"
            (chosen)="selected.emit($index)"
          />
        }
      </div>
      <header>
        <div>
          <h2>{{ i18n.number(goals().indexOf(goal) + 1) }}. <bdi>{{ goal.title }}</bdi></h2>
          <p class="meta">
            {{ i18n.text('targetDate', { date: i18n.monthYear(goal.targetMonth, year()) }) }}
            @if (goal.numericTarget !== null) {
              • {{ i18n.text('progress', { value: progressText(i18n, goal) }) }}
            }
          </p>
          @if (goal.description) {
            <p dir="auto">{{ goal.description }}</p>
          }
        </div>
        <span class="percent">{{ i18n.percent(goal.progress?.ratio ?? 0) }}</span>
      </header>
      <app-stage-timeline [stages]="goal.stages" [year]="year()" [expandAll]="expandAll()" />
    } @else {
      <p>{{ t().noGoals }}</p>
    }
  `,
  styles: `
    :host {
      display: grid;
      gap: 1rem;
    }
    .chips {
      display: flex;
      flex-wrap: wrap;
      gap: 0.5rem;
    }
    header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 1rem;
      padding: 1rem;
      border: 1px solid var(--outline-variant);
      border-radius: 14px;
      background: var(--surface-container-low);
    }
    header div {
      display: grid;
      gap: 0.25rem;
      min-inline-size: 0;
    }
    h2 {
      overflow-wrap: anywhere;
    }
    p {
      font-size: 0.875rem;
      overflow-wrap: anywhere;
      text-align: var(--page-start);
    }
    .meta {
      color: var(--on-surface-variant);
      font-size: 0.75rem;
    }
    .percent {
      padding: 0.25rem 1rem;
      border-radius: 999px;
      background: var(--primary-tint);
      color: var(--on-primary-tint);
      font-size: 0.875rem;
      font-weight: 600;
    }
  `,
})
export class GoalPlan {
  readonly goals = input.required<GoalContent[]>();
  readonly index = input.required<number>();
  readonly year = input.required<number>();
  readonly expandAll = input(false);
  /** Emits the position of the goal. */
  readonly selected = output<number>();

  protected readonly i18n = inject(I18nService);
  protected readonly t = this.i18n.t;
  protected readonly goal = computed(() => this.goals()[this.index()] as GoalContent | undefined);
  protected readonly progressText = progressText;
}
