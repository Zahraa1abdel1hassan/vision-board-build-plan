import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, computed, inject, signal, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { EMPTY, firstValueFrom } from 'rxjs';
import { I18nService } from '../../i18n/i18n.service';
import { TranslationKey } from '../../i18n/en';
import { Completion, DueTask } from '../../models/tracking';
import { BoardStore } from '../../services/board.store';
import { TrackingService } from '../../services/tracking.service';
import { Icon } from '../../shared/icon';
import { load } from '../../shared/load';
import { TodayTask } from '../../shared/notebook/today-task';

/** The shortest time a tick stays visible on a task that is due again. Also absorbs double clicks. */
const TICK_MS = 700;

@Component({
  selector: 'app-today-page',
  imports: [Icon, RouterLink, TodayTask],
  host: { '(document:visibilitychange)': 'refreshWhenVisible()' },
  templateUrl: './today-page.html',
  styleUrl: './today-page.scss',
})
export class TodayPage {
  private readonly tracking = inject(TrackingService);
  protected readonly store = inject(BoardStore);
  protected readonly i18n = inject(I18nService);
  protected readonly t = this.i18n.t;

  /** Undefined for a moment while logging out. */
  private readonly boardId = computed(() => this.store.board()?.id);
  protected readonly today = load(this.boardId, (id) => (id ? this.tracking.today(id) : EMPTY));
  protected readonly minutes = computed(() =>
    this.today.data()!.due.reduce((sum, task) => sum + task.durationMinutes, 0),
  );
  /** Why the list is empty. */
  protected readonly emptyMessage = computed(() => {
    const { date, completed } = this.today.data()!;
    const board = this.store.board()!;
    const year = Number(date.slice(0, 4));
    if (year > board.year) return this.i18n.text('todayYearOver', { year: this.i18n.number(board.year, false) });
    if (year < board.year) {
      const months = board.goals.flatMap((goal) => goal.stages.map((stage) => stage.startMonth));
      const start = this.i18n.monthYear(Math.min(...months, 12), board.year);
      return months.length ? this.i18n.text('todayNotStarted', { date: start }) : this.t().todayNothing;
    }
    return completed.length ? this.t().todayAllDone : this.t().todayNothing;
  });

  /** Tasks and completions with a request on its way. */
  protected readonly busy = signal<ReadonlySet<string>>(new Set());
  protected readonly message = signal<{ key: TranslationKey; title: string; undo?: Completion } | null>(null);
  protected readonly failure = signal<TranslationKey | null>(null);
  private readonly banner = viewChild.required<ElementRef<HTMLElement>>('banner');

  protected goalNumber(goalId: string): number {
    return this.store.board()!.goals.findIndex((goal) => goal.id === goalId) + 1;
  }

  protected complete(task: DueTask): Promise<void> {
    return this.change(task.taskId, async () => {
      const completion = await firstValueFrom(this.tracking.complete(task));
      this.message.set({ key: 'taskCompleted', title: completion.taskTitle, undo: completion });
      await new Promise((resolve) => setTimeout(resolve, TICK_MS));
    });
  }

  protected undo(completion: Completion): Promise<void> {
    return this.change(completion.id, async () => {
      await firstValueFrom(this.tracking.undo(completion.id));
      this.message.set({ key: 'taskUndone', title: completion.taskTitle });
    });
  }

  protected refreshWhenVisible(): void {
    if (document.visibilityState === 'visible') void this.refresh(); // the day may have changed
  }

  private async change(id: string, request: () => Promise<void>): Promise<void> {
    if (this.busy().has(id)) return;
    const origin = document.activeElement;
    this.setBusy(id, true);
    this.failure.set(null);
    try {
      await request();
      // The button that was used is about to move or disappear. Leaves the focus alone if the user moved on.
      if (document.activeElement === origin || document.activeElement === document.body) {
        this.banner().nativeElement.focus({ preventScroll: true });
      }
    } catch (error) {
      this.message.set(null);
      const isConflict = error instanceof HttpErrorResponse && error.status === 409;
      this.failure.set(isConflict ? 'outOfDate' : 'saveFailed');
    }
    // Stays ticked until the list is up to date, or the row would look undone for a moment.
    await this.refresh();
    this.setBusy(id, false);
  }

  private refresh(): Promise<void> {
    void this.store.refresh();
    return this.today.retry();
  }

  private setBusy(id: string, isBusy: boolean): void {
    this.busy.update((ids) => {
      const next = new Set(ids);
      if (isBusy) next.add(id);
      else next.delete(id);
      return next;
    });
  }
}
