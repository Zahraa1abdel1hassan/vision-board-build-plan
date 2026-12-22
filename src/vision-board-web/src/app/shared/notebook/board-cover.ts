import { Component, inject, input, output } from '@angular/core';
import { I18nService } from '../../i18n/i18n.service';
import { BoardContent } from '../../models/board';
import { GoalCard } from './goal-card';
import { PhotoCollage } from './photo-collage';
import { QuoteCard } from './quote-card';

/** The cover of a notebook or of a template preview. Projected content becomes the header buttons. */
@Component({
  selector: 'app-board-cover',
  imports: [GoalCard, PhotoCollage, QuoteCard],
  template: `
    @let b = board();
    <header>
      <h1><bdi>{{ b.title }}</bdi></h1>
      <div class="buttons"><ng-content /></div>
      @if (b.subtitle) {
        <p class="script" dir="auto">{{ b.subtitle }}</p>
      }
    </header>
    @if (b.goals.length) {
      <app-photo-collage [goals]="b.goals" (selected)="goalSelected.emit($event)" />
    }
    @if (b.quote) {
      <app-quote-card [quote]="b.quote" [source]="b.quoteSource" />
    }
    <section>
      <div class="heading">
        <h2>{{ i18n.text('goalsHeading', { year: i18n.number(year(), false) }) }}</h2>
        <span>{{ i18n.count('goal', b.goals.length) }}</span>
      </div>
      <ul>
        @for (goal of b.goals; track $index) {
          <li>
            <app-goal-card [goal]="goal" [number]="$index + 1" [year]="year()" (opened)="goalSelected.emit($index)" />
          </li>
        } @empty {
          <li>{{ i18n.t().noGoals }}</li>
        }
      </ul>
    </section>
  `,
  styles: `
    :host {
      display: grid;
      gap: 1rem;
    }
    header {
      display: grid;
      grid-template-columns: 1fr auto;
      gap: 0.25rem 0.5rem;
    }
    h1 {
      overflow-wrap: anywhere;
    }
    .buttons {
      display: flex;
      gap: 0.5rem;
    }
    .script {
      grid-column: 1 / -1;
    }
    .heading {
      display: flex;
      align-items: center;
      justify-content: space-between;
      margin-block-end: 0.5rem;
    }
    h2 {
      font: 600 1rem/1.5rem var(--font-body);
    }
    .heading span {
      color: var(--on-surface-variant);
      font-size: 0.75rem;
      font-weight: 600;
    }
    ul {
      display: grid;
      gap: 0.5rem;
      margin: 0;
      padding: 0;
      list-style: none;
    }
  `,
})
export class BoardCover {
  readonly board = input.required<BoardContent>();
  readonly year = input.required<number>();
  /** Emits the position of the goal. */
  readonly goalSelected = output<number>();
  protected readonly i18n = inject(I18nService);
}
