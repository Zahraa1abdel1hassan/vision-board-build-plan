import { Component, computed, inject, input } from '@angular/core';
import { I18nService } from '../../i18n/i18n.service';
import { TaskContent } from '../../models/board';

@Component({
  selector: 'app-task-item',
  template: `
    <span class="ring" aria-hidden="true"></span>
    <span class="title"><bdi>{{ task().title }}</bdi></span>
    <span class="details">{{ i18n.count('minute', task().durationMinutes) }} • {{ recurrence() }}</span>
  `,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 0.125rem 0.5rem;
      font-size: 0.875rem;
    }
    .ring {
      flex-shrink: 0;
      inline-size: 0.875rem;
      block-size: 0.875rem;
      border: 2px solid var(--primary);
      border-radius: 50%;
    }
    .title {
      flex: 1 1 10rem;
      min-inline-size: 0;
      overflow-wrap: anywhere;
    }
    .details {
      padding-inline-start: 1.375rem;
      font-size: 0.75rem;
      font-weight: 600;
    }
  `,
})
export class TaskItem {
  readonly task = input.required<TaskContent>();
  protected readonly i18n = inject(I18nService);

  protected readonly recurrence = computed(() => recurrenceText(this.i18n, this.task()));
}

type Recurrence = Pick<TaskContent, 'frequency' | 'timesPerPeriod'>;

export const isDaily = (task: Recurrence) => task.frequency === 'Weekly' && task.timesPerPeriod === 7;

export function recurrenceText(i18n: I18nService, task: Recurrence): string {
  if (task.frequency === 'Once') return i18n.t().once;
  if (isDaily(task)) return i18n.t().daily;
  return i18n.count(task.frequency === 'Weekly' ? 'weekly' : 'monthly', task.timesPerPeriod);
}
