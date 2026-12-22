import { Component, computed, inject, input, output } from '@angular/core';
import { I18nService } from '../../i18n/i18n.service';
import { DueTask } from '../../models/tracking';
import { Icon } from '../icon';
import { isDaily, recurrenceText } from './task-item';

/** A task to do. The whole row is the button. */
@Component({
  selector: 'app-today-task',
  imports: [Icon],
  template: `
    @let item = task();
    <!-- aria-disabled instead of disabled keeps the keyboard focus on the row while saving. -->
    <button type="button" [attr.aria-disabled]="busy()" (click)="busy() || completed.emit()">
      <span class="ring" aria-hidden="true"><app-icon name="check" /></span>
      <span class="text">
        <span class="title"><span class="visually-hidden">{{ i18n.t().complete }}</span><bdi>{{ item.title }}</bdi></span>
        <span class="details">
          @if (goalNumber()) {
            {{ i18n.number(goalNumber()) }}.
          }
          <bdi>{{ item.goalTitle }}</bdi> • {{ recurrence() }}
          @if (item.amount !== null) {
            • {{ i18n.number(item.amount) }} <bdi>{{ item.unit }}</bdi>
          }
        </span>
      </span>
      <span class="minutes">{{ i18n.count('minute', item.durationMinutes) }}</span>
    </button>
  `,
  styles: `
    button {
      display: flex;
      align-items: center;
      gap: 0.75rem 1rem;
      inline-size: 100%;
      min-block-size: 4.5rem;
      padding: 0.75rem 1rem;
      border: 1px solid var(--outline-variant);
      border-radius: 14px;
      background: var(--surface-container-low);
      color: inherit;
      text-align: start;
      touch-action: manipulation;
      transition: background-color 140ms ease-out;
    }
    button:is(:hover, :active) {
      background: var(--surface-container);
    }
    button[aria-disabled='true'] {
      cursor: default;
    }
    .ring {
      display: grid;
      flex-shrink: 0;
      place-items: center;
      inline-size: 1.625rem;
      block-size: 1.625rem;
      border: 2px solid var(--primary);
      border-radius: 50%;
      color: transparent;
      transition:
        background-color 140ms ease-out,
        color 140ms ease-out;
    }
    .ring app-icon {
      scale: 0.75;
    }
    [aria-disabled='true'] .ring {
      background: var(--primary);
      color: var(--on-primary);
    }
    .text {
      display: grid;
      flex: 1;
      gap: 0.125rem;
      min-inline-size: 0;
      overflow-wrap: anywhere;
    }
    .title {
      font-weight: 600;
    }
    .details {
      color: var(--on-surface-variant);
      font-size: 0.75rem;
    }
    .minutes {
      flex-shrink: 0;
      padding: 0.125rem 0.5rem;
      border: 1px solid var(--outline-variant);
      border-radius: 999px;
      background: var(--surface-container-lowest);
      font-size: 0.75rem;
      font-weight: 600;
    }
  `,
})
export class TodayTask {
  readonly task = input.required<DueTask>();
  /** 0 when unknown. */
  readonly goalNumber = input(0);
  /** Shows the task as ticked and ignores clicks. */
  readonly busy = input(false);
  readonly completed = output<void>();

  protected readonly i18n = inject(I18nService);
  /** "٣ مرات أسبوعيًا (١/٣)". The count is left out when one completion is all there is to do. */
  protected readonly recurrence = computed(() => {
    const task = this.task();
    const text = recurrenceText(this.i18n, task);
    return task.quota === 1 || isDaily(task)
      ? text
      : `${text} (${this.i18n.number(task.done)}/${this.i18n.number(task.quota)})`;
  });
}
