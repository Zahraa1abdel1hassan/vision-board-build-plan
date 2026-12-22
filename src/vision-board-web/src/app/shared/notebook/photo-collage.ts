import { Component, computed, inject, input, output } from '@angular/core';
import { I18nService } from '../../i18n/i18n.service';
import { GoalContent } from '../../models/board';
import { GoalPicture } from './goal-picture';

/** The pictures of the first five goals: two on top and three below, or fewer. */
@Component({
  selector: 'app-photo-collage',
  imports: [GoalPicture],
  template: `
    <ul [class]="'count-' + shown().length" [attr.aria-label]="t().goalPictures">
      @for (goal of shown(); track $index) {
        <li>
          <button type="button" [attr.aria-label]="goal.title" (click)="selected.emit($index)">
            <app-goal-picture [photoId]="goal.photoId" [imageKey]="goal.imageKey" />
            <span aria-hidden="true">{{ i18n.number($index + 1) }}</span>
            @if (!goal.photoId && !goal.imageKey) {
              <strong aria-hidden="true"><bdi>{{ goal.title }}</bdi></strong>
            }
          </button>
        </li>
      }
    </ul>
  `,
  styles: `
    ul {
      display: grid;
      grid-template-columns: repeat(6, 1fr);
      gap: 0.5rem;
      margin: 0;
      padding: 0;
      list-style: none;
    }
    li {
      grid-column: span 3;
      aspect-ratio: 4 / 3;
    }
    .count-1 li {
      grid-column: span 6;
      aspect-ratio: 2 / 1;
    }
    .count-3 li,
    .count-5 li:nth-child(n + 3) {
      grid-column: span 2;
      aspect-ratio: 1;
    }
    button {
      position: relative;
      display: block;
      inline-size: 100%;
      block-size: 100%;
      padding: 0;
      overflow: hidden;
      border: 1px solid var(--outline-variant);
      border-radius: 14px;
      background: none;
    }
    app-goal-picture {
      block-size: 100%;
      transition: transform 280ms cubic-bezier(0.2, 0, 0, 1);
    }
    button:hover app-goal-picture {
      transform: scale(1.05);
    }
    span {
      position: absolute;
      inset-block-start: 0.5rem;
      inset-inline-start: 0.5rem;
      padding: 0.0625rem 0.5rem;
      border: 1px solid var(--outline-variant);
      border-radius: 999px;
      background: var(--surface);
      color: var(--on-surface);
      font-size: 0.75rem;
    }
    strong {
      position: absolute;
      inset: 2rem 0.75rem 0.75rem;
      display: grid;
      place-content: center;
      overflow: hidden;
      color: var(--on-tertiary-container);
      font: 700 1rem/1.5rem var(--font-display);
    }
  `,
})
export class PhotoCollage {
  readonly goals = input.required<GoalContent[]>();
  /** Emits the position of the goal. */
  readonly selected = output<number>();
  protected readonly i18n = inject(I18nService);
  protected readonly t = this.i18n.t;
  protected readonly shown = computed(() => this.goals().slice(0, 5));
}
