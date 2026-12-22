import { Component, computed, inject, input } from '@angular/core';
import { Router } from '@angular/router';
import { BoardStore } from '../../services/board.store';
import { GoalPlan } from '../../shared/notebook/goal-plan';

@Component({
  selector: 'app-plan-page',
  imports: [GoalPlan],
  template: `
    @if (board(); as board) {
      <app-goal-plan [goals]="board.goals" [index]="index()" [year]="board.year" (selected)="open($event)" />
    }
  `,
})
export class PlanPage {
  private readonly router = inject(Router);
  protected readonly board = inject(BoardStore).board;

  /** From the address. The first goal is shown when it is missing or unknown. */
  readonly goalId = input<string>();
  protected readonly index = computed(() =>
    Math.max(0, this.board()?.goals.findIndex((goal) => goal.id === this.goalId()) ?? 0),
  );

  protected open(index: number): void {
    void this.router.navigate(['/plan', this.board()!.goals[index].id]);
  }
}
