import { Component, computed, inject, input } from '@angular/core';
import { UserClock } from '../../core/time/user-clock';
import { I18nService } from '../../i18n/i18n.service';
import { StageContent } from '../../models/board';
import { focusStage } from './plan-rules';
import { TaskItem } from './task-item';

/** The stages of a goal. The current or next one is highlighted and open. */
@Component({
  selector: 'app-stage-timeline',
  imports: [TaskItem],
  template: `
    <ol>
      @for (stage of stages(); track $index) {
        @let isFocus = $index === focus()?.index;
        <li [class.focus]="isFocus">
          <div class="heading">
            <h3><bdi>{{ stage.title }}</bdi></h3>
            @if (stage.isCompleted) {
              <span class="badge">{{ t().stageDone }}</span>
            } @else if (isFocus) {
              <span class="badge">{{ focus()?.isCurrent ? t().currentStage : t().upcomingStage }}</span>
            }
            <span class="dates">{{ i18n.monthRange(stage.startMonth, stage.endMonth, year()) }}</span>
          </div>
          @if (stage.description) {
            <p dir="auto">{{ stage.description }}</p>
          }
          @if (stage.expectedOutcome) {
            <p>{{ t().outcome }}<bdi>{{ stage.expectedOutcome }}</bdi></p>
          }
          @if (stage.tasks.length) {
            <details [open]="isFocus || expandAll()">
              <summary>{{ i18n.count('task', stage.tasks.length) }}</summary>
              <ul>
                @for (task of stage.tasks; track $index) {
                  <li><app-task-item [task]="task" /></li>
                }
              </ul>
            </details>
          }
        </li>
      } @empty {
        <li>{{ t().noStages }}</li>
      }
    </ol>
  `,
  styles: `
    ol,
    ul {
      display: grid;
      gap: 0.5rem;
      margin: 0;
      padding: 0;
      list-style: none;
    }
    ol > li {
      display: grid;
      gap: 0.5rem;
      padding: 1rem;
      border: 1px solid var(--outline-variant);
      border-radius: 14px;
      background: var(--surface-container-lowest);
      font-size: 0.875rem;
    }
    ol > li.focus {
      border-color: var(--primary);
      background: var(--primary-tint);
      color: var(--on-primary-tint);
    }
    .heading {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 0.25rem 0.5rem;
    }
    h3 {
      font-size: 1rem;
      overflow-wrap: anywhere;
    }
    p {
      overflow-wrap: anywhere;
      text-align: var(--page-start);
    }
    .dates {
      margin-inline-start: auto;
      font-size: 0.75rem;
    }
    summary {
      padding-block: 0.8125rem;
      border-block-start: 1px solid var(--outline-variant);
      font-size: 0.75rem;
      font-weight: 600;
      cursor: pointer;
    }
    ol > li:not(.focus) :is(p, .dates, summary) {
      color: var(--on-surface-variant);
    }
  `,
})
export class StageTimeline {
  readonly stages = input.required<StageContent[]>();
  readonly year = input.required<number>();
  readonly expandAll = input(false);

  protected readonly i18n = inject(I18nService);
  protected readonly t = this.i18n.t;
  private readonly clock = inject(UserClock);
  protected readonly focus = computed(() => focusStage(this.stages(), this.year(), this.clock.now()));
}
