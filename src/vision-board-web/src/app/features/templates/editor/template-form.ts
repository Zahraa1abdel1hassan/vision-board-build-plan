import { FormArray, FormControl, FormGroup, ValidatorFn, Validators } from '@angular/forms';
import { BoardContent, Frequency, GoalContent, StageContent, TaskContent } from '../../../models/board';
import { optionalAmount, wholeNumber } from '../../../shared/number-input';

// Mirrors ModelLimits and the request rules on the server, which remains the authority.
export const limits = { goals: 50, stages: 24, tasks: 50, title: 150, description: 2000, quote: 500, unit: 30 };

/** "Daily" is seven times a week; the server has no separate value for it. */
export type Repeat = Frequency | 'Daily';

const text = (value: string | null, max: number) =>
  new FormControl(value ?? '', { nonNullable: true, validators: Validators.maxLength(max) });
const title = (value: string) =>
  new FormControl(value, {
    nonNullable: true,
    validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(limits.title)],
  });
const fixed = <T>(value: T, ...validators: ValidatorFn[]) =>
  new FormControl<T>(value, { nonNullable: true, validators });

export function taskForm(task: TaskContent) {
  const repeat: Repeat = task.frequency === 'Weekly' && task.timesPerPeriod === 7 ? 'Daily' : task.frequency;
  return new FormGroup({
    title: title(task.title),
    description: text(task.description, limits.description),
    durationMinutes: new FormControl<number | null>(task.durationMinutes, wholeNumber(1, 1440)),
    repeat: fixed<Repeat>(repeat),
    timesPerPeriod: new FormControl<number | null>(task.timesPerPeriod, wholeNumber(1, 100)),
    amount: new FormControl<number | null>(task.amount, optionalAmount),
    isActive: fixed(task.isActive),
  });
}

export function stageForm(stage: StageContent) {
  return new FormGroup(
    {
      title: title(stage.title),
      description: text(stage.description, limits.description),
      startMonth: fixed(stage.startMonth),
      endMonth: fixed(stage.endMonth),
      expectedOutcome: text(stage.expectedOutcome, limits.description),
      cumulativeTarget: new FormControl<number | null>(stage.cumulativeTarget, optionalAmount),
      isCompleted: fixed(stage.isCompleted),
      tasks: new FormArray(stage.tasks.map(taskForm)),
    },
    (group) => (group.value.startMonth > group.value.endMonth ? { months: true } : null),
  );
}

export function goalForm(goal: GoalContent) {
  return new FormGroup(
    {
      title: title(goal.title),
      description: text(goal.description, limits.description),
      targetMonth: fixed(goal.targetMonth),
      numericTarget: new FormControl<number | null>(goal.numericTarget, optionalAmount),
      unit: text(goal.unit, limits.unit),
      photoId: fixed(goal.photoId),
      imageKey: fixed(goal.imageKey),
      stages: new FormArray(goal.stages.map(stageForm)),
    },
    (group) => (group.value.numericTarget !== null && !group.value.unit.trim() ? { unit: true } : null),
  );
}

export function boardForm(board: BoardContent) {
  return new FormGroup({
    title: title(board.title),
    subtitle: text(board.subtitle, limits.title),
    quote: text(board.quote, limits.quote),
    quoteSource: text(board.quoteSource, limits.title),
    goals: new FormArray(board.goals.map(goalForm)),
  });
}

export type TaskForm = ReturnType<typeof taskForm>;
export type StageForm = ReturnType<typeof stageForm>;
export type GoalForm = ReturnType<typeof goalForm>;
export type BoardForm = ReturnType<typeof boardForm>;

export const newTask = (): TaskContent => ({
  title: '', description: null, durationMinutes: 20, frequency: 'Weekly', timesPerPeriod: 1, amount: null,
  isActive: true,
});

export const newStage = (startMonth: number, endMonth: number): StageContent => ({
  title: '', description: null, startMonth, endMonth, expectedOutcome: null, cumulativeTarget: null,
  isCompleted: false, tasks: [newTask()],
});

export const newGoal = (): GoalContent => ({
  title: '', description: null, targetMonth: 12, numericTarget: null, unit: null, photoId: null,
  imageKey: 'journal', stages: [newStage(1, 12)],
});

/**
 * Clears mistakes in fields that are no longer on the page, which the user could not see or correct.
 * `toContent` ignores the values of those fields anyway.
 */
export function clearHiddenErrors(form: BoardForm): void {
  for (const goal of form.controls.goals.controls) {
    const hidesAmounts = goal.controls.numericTarget.value === null;
    for (const stage of goal.controls.stages.controls) {
      const { cumulativeTarget, tasks } = stage.controls;
      if (hidesAmounts && cumulativeTarget.invalid) cumulativeTarget.setValue(null);
      for (const { controls: task } of tasks.controls) {
        if (hidesAmounts && task.amount.invalid) task.amount.setValue(null);
        const hidesTimes = task.repeat.value === 'Once' || task.repeat.value === 'Daily';
        if (hidesTimes && task.timesPerPeriod.invalid) task.timesPerPeriod.setValue(1);
      }
    }
  }
}

/** Call only on a valid form. Unedited content comes back exactly as it was. */
export function toContent(form: BoardForm): BoardContent {
  const board = form.getRawValue();
  const optional = (value: string) => value || null;
  return {
    title: board.title,
    subtitle: optional(board.subtitle),
    quote: optional(board.quote),
    quoteSource: optional(board.quoteSource),
    goals: board.goals.map((goal) => {
      // Amounts only mean something towards a numeric target.
      const amount = (value: number | null) => (goal.numericTarget === null ? null : value);
      return {
        ...goal,
        description: optional(goal.description),
        unit: goal.numericTarget === null ? null : optional(goal.unit),
        stages: goal.stages.map((stage) => ({
          ...stage,
          description: optional(stage.description),
          expectedOutcome: optional(stage.expectedOutcome),
          cumulativeTarget: amount(stage.cumulativeTarget),
          tasks: stage.tasks.map(({ repeat, ...task }) => ({
            ...task,
            description: optional(task.description),
            durationMinutes: task.durationMinutes!,
            frequency: repeat === 'Daily' ? 'Weekly' : repeat,
            timesPerPeriod: { Once: 1, Daily: 7, Weekly: task.timesPerPeriod!, Monthly: task.timesPerPeriod! }[repeat],
            amount: amount(task.amount),
          })),
        })),
      };
    }),
  };
}
