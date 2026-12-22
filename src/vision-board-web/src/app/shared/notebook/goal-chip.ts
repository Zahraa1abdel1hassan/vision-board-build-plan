import { Component, inject, input, output } from '@angular/core';
import { I18nService } from '../../i18n/i18n.service';

@Component({
  selector: 'app-goal-chip',
  template: `
    <button class="chip" type="button" [attr.aria-pressed]="selected()" (click)="chosen.emit()">
      <span class="label">{{ number() ? i18n.number(number()!) + '. ' : '' }}<bdi>{{ title() }}</bdi></span>
    </button>
  `,
  styles: `
    :host {
      display: block;
      max-inline-size: 100%;
    }
    button {
      max-inline-size: 100%;
    }
    .label {
      overflow: hidden;
      text-overflow: ellipsis;
    }
  `,
})
export class GoalChip {
  readonly title = input.required<string>();
  /** Left out for goals that are no longer in the notebook. */
  readonly number = input<number>();
  readonly selected = input(false);
  readonly chosen = output<void>();
  protected readonly i18n = inject(I18nService);
}
