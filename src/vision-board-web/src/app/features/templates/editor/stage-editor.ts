import { Component, inject, input, output } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { I18nService } from '../../../i18n/i18n.service';
import { Icon } from '../../../shared/icon';
import { NumberInput } from '../../../shared/number-input';
import { FieldError } from '../../../shared/field-error';
import { Removals } from './removals';
import { StageForm, limits, newTask, taskForm } from './template-form';

@Component({
  selector: 'app-stage-editor',
  imports: [FieldError, Icon, NumberInput, ReactiveFormsModule],
  templateUrl: './stage-editor.html',
  styleUrl: './stage-editor.scss',
})
export class StageEditor {
  readonly stage = input.required<StageForm>();
  readonly number = input.required<number>();
  /** Amounts are only asked for when the goal has a numeric target. */
  readonly isNumeric = input.required<boolean>();
  readonly removals = input.required<Removals>();
  readonly removed = output<void>();

  protected readonly i18n = inject(I18nService);
  protected readonly t = this.i18n.t;
  protected readonly limits = limits;

  protected addTask(): void {
    this.stage().controls.tasks.push(taskForm(newTask()));
    this.stage().markAsDirty();
  }
}
