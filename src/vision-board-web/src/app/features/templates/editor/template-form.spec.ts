import { TaskContent } from '../../../models/board';
import { board, goal, stage } from '../../../testing';
import { Removals } from './removals';
import { boardForm, clearHiddenErrors, toContent } from './template-form';

const task = (change: Partial<TaskContent> = {}): TaskContent => ({
  title: 'Task', description: 'Note', durationMinutes: 20, frequency: 'Weekly', timesPerPeriod: 3, amount: null,
  isActive: true, ...change,
});
const numeric = () => board({
  subtitle: 'S', quote: 'Q', quoteSource: 'W',
  goals: [
    goal({
      numericTarget: 350, unit: 'pages', photoId: 'p1',
      stages: [stage({
        description: 'D', cumulativeTarget: 105,
        tasks: [task({ amount: 35, frequency: 'Monthly', timesPerPeriod: 1 }), task({ timesPerPeriod: 7, isActive: false })],
      })],
    }),
    goal({ stages: [stage({ tasks: [task(), task({ frequency: 'Once', timesPerPeriod: 1 })] })] }),
  ],
});

describe('template form', () => {
  it('returns unedited content exactly, including fields it does not show', () => {
    const form = boardForm(numeric());
    expect(form.valid).toBe(true);
    expect(toContent(form)).toEqual(numeric());
  });

  it('translates recurrence choices', () => {
    const form = boardForm(numeric());
    const tasks = form.controls.goals.at(1).controls.stages.at(0).controls.tasks;
    tasks.at(0).controls.repeat.setValue('Once');
    tasks.at(1).controls.repeat.setValue('Daily');
    const [first, second] = toContent(form).goals[1].stages[0].tasks;
    expect(first).toMatchObject({ frequency: 'Once', timesPerPeriod: 1 });
    expect(second).toMatchObject({ frequency: 'Weekly', timesPerPeriod: 7 });
  });

  it('drops amounts with the numeric target', () => {
    const form = boardForm(numeric());
    form.controls.goals.at(0).controls.numericTarget.setValue(null);
    const [first] = toContent(form).goals;
    expect(first.unit).toBeNull();
    expect(first.stages[0].cumulativeTarget).toBeNull();
    expect(first.stages[0].tasks[0].amount).toBeNull();
  });

  it('rejects what the server would reject', () => {
    const form = boardForm(numeric());
    const first = form.controls.goals.at(0);
    const firstStage = first.controls.stages.at(0);
    const { title, durationMinutes, amount } = firstStage.controls.tasks.at(0).controls;
    title.setValue('  ');
    durationMinutes.setValue(1441);
    amount.setValue(0);
    first.controls.unit.setValue('');
    firstStage.controls.endMonth.setValue(1);
    firstStage.controls.startMonth.setValue(2);
    expect([title, durationMinutes, amount].map((control) => control.invalid)).toEqual([true, true, true]);
    expect(first.hasError('unit')).toBe(true);
    expect(firstStage.hasError('months')).toBe(true);
  });

  it('does not let fields that are no longer shown block the user', () => {
    const form = boardForm(numeric());
    const first = form.controls.goals.at(0);
    const { cumulativeTarget, tasks } = first.controls.stages.at(0).controls;
    const { amount, timesPerPeriod, repeat } = tasks.at(0).controls;
    cumulativeTarget.setValue(NaN);
    amount.setValue(0);
    timesPerPeriod.setValue(null);

    clearHiddenErrors(form);
    expect([cumulativeTarget, amount, timesPerPeriod].every((control) => control.invalid)).toBe(true); // still shown

    first.controls.numericTarget.setValue(null);
    repeat.setValue('Once');
    clearHiddenErrors(form);
    expect(form.valid).toBe(true);
  });

  it('puts a removed item back in its place', () => {
    const form = boardForm(numeric());
    const removals = new Removals();
    removals.remove(form.controls.goals, 0);
    expect(form.controls.goals.length).toBe(1);
    removals.undo();
    expect(toContent(form)).toEqual(numeric());
    expect(removals.last()).toBeNull();
  });
});
