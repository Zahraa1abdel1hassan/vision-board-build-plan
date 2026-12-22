import { Component, ElementRef, computed, inject, linkedSignal, signal, viewChild } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { EMPTY, firstValueFrom, forkJoin, tap } from 'rxjs';
import { UserClock } from '../../core/time/user-clock';
import { TranslationKey } from '../../i18n/en';
import { I18nService } from '../../i18n/i18n.service';
import { Completion } from '../../models/tracking';
import { BoardStore } from '../../services/board.store';
import { TrackingService } from '../../services/tracking.service';
import { load } from '../../shared/load';
import { GoalChip } from '../../shared/notebook/goal-chip';
import { LogEntry } from '../../shared/notebook/log-entry';
import { withQuoteMarks } from '../../shared/notebook/quote-card';

/** Days shown at first and added by each "show earlier", because a year of daily tasks is long. */
const DAYS = 14;

interface LogDay {
  date: string;
  entries: Completion[];
  note?: string;
}

@Component({
  selector: 'app-log-page',
  imports: [GoalChip, LogEntry, ReactiveFormsModule],
  host: { '(document:visibilitychange)': 'refreshWhenVisible()' },
  templateUrl: './log-page.html',
  styleUrl: './log-page.scss',
})
export class LogPage {
  private readonly tracking = inject(TrackingService);
  private readonly clock = inject(UserClock);
  protected readonly store = inject(BoardStore);
  protected readonly i18n = inject(I18nService);
  protected readonly t = this.i18n.t;
  protected readonly quoted = withQuoteMarks;

  /** Undefined for a moment while logging out. */
  private readonly boardId = computed(() => this.store.board()?.id);
  protected readonly log = load(this.boardId, (id) => {
    if (!id) return EMPTY;
    return forkJoin({ entries: this.tracking.completions(id), notes: this.tracking.notes(id) }).pipe(
      tap(({ notes }) => {
        const today = this.clock.today();
        this.showNote(today, notes.find((note) => note.date === today)?.text ?? '');
      }),
    );
  });

  /** Goals in the order of the notebook, then archived goals that still have history. */
  protected readonly goals = computed(() => {
    const titles = new Map(this.log.data()?.entries.map((entry) => [entry.goalId, entry.goalTitle]));
    const current = this.store.board()!.goals.filter((goal) => titles.has(goal.id)).map((goal) => goal.id);
    return [...new Set([...current, ...titles.keys()])].map((id) => ({
      id, title: titles.get(id)!, number: this.goalNumber(id),
    }));
  });
  private readonly chosenGoal = signal<string | null>(null);
  /** Falls back to all goals when the last entry of the chosen one is undone. */
  protected readonly goalId = computed(() =>
    this.goals().some((goal) => goal.id === this.chosenGoal()) ? this.chosenGoal() : null,
  );
  protected readonly entries = computed(() =>
    (this.log.data()?.entries ?? []).filter((entry) => !this.goalId() || entry.goalId === this.goalId()),
  );
  protected readonly minutes = computed(() => this.entries().reduce((sum, entry) => sum + entry.durationMinutes, 0));

  protected readonly days = computed(() => {
    const days = new Map<string, LogDay>();
    const day = (date: string) => days.get(date) ?? days.set(date, { date, entries: [] }).get(date)!;
    for (const entry of this.entries()) day(entry.userLocalDate).entries.push(entry);
    // Notes are about the whole day, so they are hidden while looking at one goal.
    if (!this.goalId()) for (const note of this.log.data()?.notes ?? []) day(note.date).note = note.text;
    return [...days.values()].sort((a, b) => b.date.localeCompare(a.date));
  });
  protected readonly shownDays = linkedSignal({ source: this.goalId, computation: () => DAYS });

  private readonly note = new FormControl('', { nonNullable: true });
  protected readonly noteForm = new FormGroup({ text: this.note });
  private noteDate = '';
  protected readonly savingNote = signal(false);
  protected readonly noteFailed = signal(false);
  protected readonly noteSaved = signal(false);
  /** Read out by screen readers. */
  protected readonly status = signal<TranslationKey | null>(null);
  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');

  protected goalNumber(goalId: string): number {
    return this.store.board()!.goals.findIndex((goal) => goal.id === goalId) + 1;
  }

  protected isNumeric(goalId: string): boolean {
    return this.store.board()!.goals.some((goal) => goal.id === goalId && goal.numericTarget !== null);
  }

  protected chooseGoal(goalId: string | null): void {
    this.chosenGoal.set(goalId);
  }

  protected showEarlier(): void {
    this.shownDays.update((days) => days + DAYS);
  }

  protected async saveNote(): Promise<void> {
    if (this.savingNote()) return;
    this.savingNote.set(true);
    this.noteFailed.set(false);
    this.noteSaved.set(false);
    this.status.set(null);
    const text = this.note.value;
    try {
      // The date on screen, so that saving just after midnight does not move the note to the next day.
      await firstValueFrom(this.tracking.saveNote(this.boardId()!, this.noteDate, text));
      if (this.note.value === text) this.note.markAsPristine();
      this.noteSaved.set(true);
      this.status.set('saved');
      void this.log.retry();
    } catch {
      this.noteFailed.set(true);
    } finally {
      this.savingNote.set(false);
    }
  }

  protected entryChanged(status: TranslationKey): void {
    this.noteSaved.set(false);
    this.status.set(status);
    void this.log.retry();
    void this.store.refresh();
    // The button that was used is gone.
    this.heading().nativeElement.focus({ preventScroll: true });
  }

  protected refreshWhenVisible(): void {
    if (document.visibilityState === 'visible') void this.log.retry(); // the day may have changed
  }

  /** Never replaces text the user is still writing. */
  private showNote(date: string, text: string): void {
    if (this.note.dirty) return;
    this.noteDate = date;
    this.note.reset(text);
  }
}
