import { Component, inject, input, output } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { I18nService } from '../../../i18n/i18n.service';
import { Icon } from '../../../shared/icon';
import { NumberInput } from '../../../shared/number-input';
import { FieldError } from '../../../shared/field-error';
import { PicturePicker } from './picture-picker';
import { Removals } from './removals';
import { StageEditor } from './stage-editor';
import { GoalForm, limits, newStage, stageForm } from './template-form';

@Component({
  selector: 'app-goal-editor',
  imports: [FieldError, Icon, NumberInput, PicturePicker, ReactiveFormsModule, StageEditor],
  templateUrl: './goal-editor.html',
  styles: `
    :host,
    .details {
      display: grid;
      gap: 1rem;
    }
    .details {
      grid-template-columns: 1fr 1fr;
    }
    .wide {
      grid-column: 1 / -1;
    }
    .field {
      align-content: start;
      min-inline-size: 0;
    }
    header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 0.5rem;
    }
    h2 {
      min-inline-size: 0;
      overflow-wrap: anywhere;
    }
    .secondary {
      justify-self: start;
    }
  `,
})
export class GoalEditor {
  readonly goal = input.required<GoalForm>();
  readonly number = input.required<number>();
  readonly removals = input.required<Removals>();
  readonly removed = output<void>();
  readonly uploaded = output<string>();

  protected readonly i18n = inject(I18nService);
  protected readonly t = this.i18n.t;
  protected readonly limits = limits;

  protected addStage(): void {
    const { stages, targetMonth } = this.goal().controls;
    const previousEnd = stages.at(-1)?.value.endMonth ?? 0;
    const start = Math.min(previousEnd + 1, 12);
    stages.push(stageForm(newStage(start, Math.max(start, targetMonth.value))));
    this.goal().markAsDirty();
  }
}
