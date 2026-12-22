import { TestBed } from '@angular/core/testing';
import { UserClock } from '../../core/time/user-clock';
import { I18nService } from '../../i18n/i18n.service';
import { TaskContent } from '../../models/board';
import { board, goal, stage } from '../../testing';
import { BoardCover } from './board-cover';
import { focusStage } from './plan-rules';
import { TaskItem } from './task-item';

describe('focusStage', () => {
  const stages = [stage({ startMonth: 1, endMonth: 3 }), stage({ startMonth: 6, endMonth: 8 })];

  it.each([
    ['before the year', 2026, 12, { index: 0, isCurrent: false }],
    ['during a stage', 2027, 3, { index: 0, isCurrent: true }],
    ['between stages', 2027, 4, { index: 1, isCurrent: false }],
    ['after the last stage', 2027, 9, null],
    ['after the year', 2028, 1, null],
  ])('%s', (_, year, month, expected) => expect(focusStage(stages, 2027, { year, month })).toEqual(expected));

  it('skips completed stages', () => {
    const done = [stage({ isCompleted: true }), stages[1]];
    expect(focusStage(done, 2027, { year: 2027, month: 2 })).toEqual({ index: 1, isCurrent: false });
  });
});

describe('notebook components', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [{ provide: UserClock, useValue: { now: () => ({ year: 2026, month: 12 }) } }],
    });
    TestBed.inject(I18nService).language.set('ar');
  });

  async function cover(goalCount: number) {
    const fixture = TestBed.createComponent(BoardCover);
    fixture.componentRef.setInput('year', 2027);
    fixture.componentRef.setInput('board', board({
      title: 'My board', goals: Array.from({ length: goalCount }, (_, i) => goal({ title: `Goal ${i}`, imageKey: null })),
    }));
    await fixture.whenStable();
    return { fixture, root: fixture.nativeElement as HTMLElement };
  }

  it.each([[0, 0], [1, 1], [3, 3], [7, 5]])('shows a cover with %i goals and %i pictures', async (count, pictures) => {
    const { root } = await cover(count);
    expect(root.querySelectorAll('app-goal-card').length).toBe(count);
    expect(root.querySelectorAll('app-photo-collage li').length).toBe(pictures);
  });

  it('keeps user text as written when the language changes', async () => {
    const { fixture, root } = await cover(1);
    expect(root.textContent).toContain('أهداف ٢٠٢٧');
    TestBed.inject(I18nService).language.set('en');
    await fixture.whenStable();
    expect(root.textContent).toContain('2027 Goals');
    expect(root.querySelector('h1 bdi')!.textContent).toBe('My board');
  });

  it.each<[Partial<TaskContent>, string]>([
    [{ frequency: 'Once' }, 'مرة واحدة'],
    [{ frequency: 'Weekly', timesPerPeriod: 7 }, 'يوميًا'],
    [{ frequency: 'Weekly', timesPerPeriod: 3 }, '٣ مرات أسبوعيًا'],
    [{ frequency: 'Monthly', timesPerPeriod: 2 }, 'مرتين شهريًا'],
  ])('describes recurrence %o', async (change, text) => {
    const fixture = TestBed.createComponent(TaskItem);
    fixture.componentRef.setInput('task', { title: 'T', durationMinutes: 20, timesPerPeriod: 1, ...change });
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(`٢٠ دقيقة • ${text}`);
  });
});
