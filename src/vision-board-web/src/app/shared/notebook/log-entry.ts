import { Component, computed, inject, input, output, signal, viewChild } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { UserClock } from '../../core/time/user-clock';
import { I18nService } from '../../i18n/i18n.service';
import { Completion } from '../../models/tracking';
import { TrackingService } from '../../services/tracking.service';
import { ConfirmationDialog } from '../confirmation-dialog';
import { FieldError } from '../field-error';
import { Icon } from '../icon';
import { NumberInput, optionalAmount } from '../number-input';
import { withQuoteMarks } from './quote-card';

/** One completed task in the Log. Its note and amount can be changed, or the completion undone. */
@Component({
  selector: 'app-log-entry',
  imports: [ConfirmationDialog, FieldError, Icon, NumberInput, ReactiveFormsModule],
  template: `
    @let item = entry();
    <div class="heading">
      <app-icon name="done" />
      <h4 [id]="'entry-' + item.id"><bdi>{{ item.taskTitle }}</bdi></h4>
      <button
        class="edit"
        type="button"
        [attr.aria-label]="i18n.text('editEntry', { title: item.taskTitle })"
        [attr.aria-expanded]="editing()"
        (click)="toggle()"
      ><app-icon name="edit" /></button>
    </div>
    <p class="details">
      <span class="goal">{{ goalNumber() ? i18n.number(goalNumber()) + '. ' : '' }}<bdi>{{ item.goalTitle }}</bdi></span>
      <span>{{ i18n.time(item.completedAtUtc, clock.timeZone()) }} • {{ i18n.count('minute', item.durationMinutes) }}</span>
      @if (item.amount !== null) {
        <span>{{ i18n.number(item.amount) }} <bdi>{{ item.unit }}</bdi></span>
      }
    </p>
    @if (editing()) {
      <form [formGroup]="form" [attr.aria-labelledby]="'entry-' + item.id" (ngSubmit)="save()">
        <div class="field">
          <label [for]="'note-' + item.id">{{ t().note }}</label>
          <textarea [id]="'note-' + item.id" formControlName="note" dir="auto" rows="2" maxlength="1000"></textarea>
        </div>
        @if (hasAmount()) {
          <div class="field">
            <label [for]="'amount-' + item.id">{{ t().recordedAmount }} <bdi>{{ item.unit ? '(' + item.unit + ')' : '' }}</bdi></label>
            <input
              appNumber
              [id]="'amount-' + item.id"
              formControlName="amount"
              [attr.aria-invalid]="invalid()"
              [attr.aria-describedby]="'amount-error-' + item.id"
            />
            <app-field-error [id]="'amount-error-' + item.id" [errors]="invalid() ? form.controls.amount.errors : null" />
          </div>
        }
        @if (failed()) {
          <p class="error" role="alert">{{ t().saveFailed }}</p>
        }
        <div class="actions">
          <button class="primary" type="submit" [disabled]="busy()">{{ t().save }}</button>
          <button class="secondary" type="button" (click)="toggle()">{{ t().cancel }}</button>
          <button class="secondary undo" type="button" [disabled]="busy()" (click)="undo()">{{ t().undoCompletion }}</button>
        </div>
      </form>
    } @else if (item.note) {
      <p class="note" dir="auto">{{ quoted(item.note) }}</p>
    }
    <app-confirmation-dialog
      [heading]="t().undoTitle"
      [message]="t().undoMessage"
      [confirmLabel]="t().undoCompletion"
    />
  `,
  styles: `
    :host {
      display: grid;
      gap: 0.25rem;
      padding: 0.25rem 0.25rem 0.75rem;
      padding-inline-start: 1rem;
      border: 1px solid var(--outline-variant);
      border-radius: 14px;
      background: var(--surface-container-low);
    }
    .heading {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      color: var(--primary);
    }
    h4 {
      flex: 1;
      min-inline-size: 0;
      margin: 0;
      color: var(--on-surface);
      font-size: 1rem;
      font-weight: 600;
      overflow-wrap: anywhere;
    }
    .edit {
      display: grid;
      flex-shrink: 0;
      place-items: center;
      inline-size: 2.75rem;
      block-size: 2.75rem;
      border-radius: 50%;
      background: transparent;
      color: var(--on-surface-variant);
    }
    .edit:hover {
      background: var(--surface-container-high);
    }
    .details {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 0.25rem 0.75rem;
      padding-inline-end: 0.75rem;
      color: var(--on-surface-variant);
      font-size: 0.75rem;
      overflow-wrap: anywhere;
    }
    .goal {
      padding: 0.0625rem 0.5rem;
      border-radius: 999px;
      background: var(--primary-tint);
      color: var(--on-primary-tint);
      font-weight: 600;
    }
    .note {
      margin-block-start: 0.25rem;
      margin-inline-end: 0.75rem;
      padding-block-start: 0.5rem;
      border-block-start: 1px solid var(--outline-variant);
      color: var(--on-surface-variant);
      font-size: 0.875rem;
      overflow-wrap: anywhere;
      text-align: var(--page-start);
    }
    form {
      margin-block-start: 0.5rem;
      padding-inline-end: 0.75rem;
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      gap: 0.5rem;
    }
    .undo {
      color: var(--error);
    }
  `,
})
export class LogEntry {
  readonly entry = input.required<Completion>();
  /** 0 when the goal is no longer in the notebook. */
  readonly goalNumber = input(0);
  /** Numeric goals count amounts, so the amount can be changed. */
  readonly isNumeric = input(false);
  readonly changed = output<void>();
  readonly undone = output<void>();

  private readonly tracking = inject(TrackingService);
  protected readonly clock = inject(UserClock);
  protected readonly i18n = inject(I18nService);
  protected readonly t = this.i18n.t;
  protected readonly quoted = withQuoteMarks;
  private readonly dialog = viewChild.required(ConfirmationDialog);

  protected readonly hasAmount = computed(() => this.isNumeric() || this.entry().amount !== null);
  protected readonly editing = signal(false);
  protected readonly busy = signal(false);
  protected readonly failed = signal(false);
  protected readonly form = new FormGroup({
    note: new FormControl('', { nonNullable: true, validators: Validators.maxLength(1000) }),
    amount: new FormControl<number | null>(null, optionalAmount),
  });

  protected invalid(): boolean {
    const { amount } = this.form.controls;
    return amount.touched && amount.invalid;
  }

  protected toggle(): void {
    this.failed.set(false);
    this.form.reset({ note: this.entry().note ?? '', amount: this.entry().amount });
    this.editing.update((editing) => !editing);
  }

  protected async save(): Promise<void> {
    this.form.markAllAsTouched();
    if (this.form.invalid) return;
    const saved = await this.send(() =>
      firstValueFrom(this.tracking.update(this.entry().id, this.form.getRawValue())),
    );
    if (!saved) return;
    this.editing.set(false);
    this.changed.emit();
  }

  protected async undo(): Promise<void> {
    if (!(await this.dialog().ask())) return;
    if (await this.send(() => firstValueFrom(this.tracking.undo(this.entry().id)))) this.undone.emit();
  }

  private async send(request: () => Promise<unknown>): Promise<boolean> {
    if (this.busy()) return false;
    this.busy.set(true);
    this.failed.set(false);
    try {
      await request();
      return true;
    } catch {
      this.failed.set(true);
      return false;
    } finally {
      this.busy.set(false);
    }
  }
}
