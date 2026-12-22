import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Type, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { UserClock } from '../../core/time/user-clock';
import { I18nService } from '../../i18n/i18n.service';
import { Completion, DueTask } from '../../models/tracking';
import { User } from '../../models/user';
import { BoardStore } from '../../services/board.store';
import { board, goal, user } from '../../testing';
import { LogPage } from './log-page';
import { TodayPage } from './today-page';

const currentUser = signal<User | null>(user);
const openBoard = {
  ...board({ goals: [] }), id: 'b1', year: 2027, isActive: true, serverTimeUtc: '2027-01-15T10:00:00Z',
  goals: [{ ...goal({ numericTarget: 350, unit: 'pages' }), id: 'g1' }, { ...goal(), id: 'g2' }],
};
const task = (change: Partial<DueTask> = {}): DueTask => ({
  taskId: 't1', title: 'Walk', goalId: 'g2', goalTitle: 'Fitness', stageTitle: 'Stage', durationMinutes: 15,
  frequency: 'Weekly', timesPerPeriod: 4, amount: null, unit: null, done: 1, quota: 4, ...change,
});
const completion = (change: Partial<Completion> = {}): Completion => ({
  id: 'c1', taskTitle: 'Walk', goalId: 'g2', goalTitle: 'Fitness', unit: null, durationMinutes: 15,
  completedAtUtc: '2027-01-15T05:45:00Z', userLocalDate: '2027-01-15', amount: null, note: null, ...change,
});

let http: HttpTestingController;

beforeEach(() => {
  currentUser.set(user);
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(), provideHttpClientTesting(), provideRouter([]),
      { provide: AuthService, useValue: { user: currentUser } },
    ],
  });
  TestBed.inject(I18nService).language.set('en');
  TestBed.inject(BoardStore).open(openBoard);
  http = TestBed.inject(HttpTestingController);
});

/** Lets promises, effects and rendering finish. */
async function settle(fixture: ComponentFixture<unknown>): Promise<HTMLElement> {
  await new Promise((resolve) => setTimeout(resolve));
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

async function open<T>(page: Type<T>) {
  const fixture = TestBed.createComponent(page);
  document.body.append(fixture.nativeElement);
  return { fixture, root: await settle(fixture) };
}

describe('UserClock', () => {
  it('follows the server and the time zone of the account', () => {
    const clock = TestBed.inject(UserClock);
    clock.sync('2027-01-31T22:30:00Z');
    expect(clock.today()).toBe('2027-01-31');
    currentUser.set({ ...user, timeZone: 'Asia/Beirut' });
    expect(clock.today()).toBe('2027-02-01');
    expect(clock.now()).toEqual({ year: 2027, month: 2 });
  });
});

describe('TodayPage', () => {
  const answer = async (fixture: ComponentFixture<unknown>, due: DueTask[], completed: Completion[] = [], date = '2027-01-15') => {
    http.expectOne('/api/boards/b1/today').flush({ date, due, completed });
    return settle(fixture);
  };

  it('completes once however often it is clicked, then offers undo', async () => {
    const { fixture, root } = await open(TodayPage);
    await answer(fixture, [task()]);
    expect(root.textContent).toContain('1 task left • 15 minutes');
    const row = root.querySelector<HTMLButtonElement>('app-today-task button')!;
    expect(row.textContent).toContain('4 times a week (1/4)');
    row.click();
    await settle(fixture);
    row.click();
    const post = http.expectOne('/api/tasks/t1/completions');
    expect(post.request.body).toEqual({ doneBefore: 1 });
    post.flush(completion());
    await settle(fixture);
    row.click(); // still ticked
    http.expectNone('/api/tasks/t1/completions');
    expect(root.querySelector('.banner')!.textContent).toContain('Walk');

    await new Promise((resolve) => setTimeout(resolve, 800));
    await answer(fixture, [task({ done: 2 })], [completion()]);
    http.expectOne('/api/boards/b1').flush(openBoard);
    expect(row.getAttribute('aria-disabled')).toBe('false');

    root.querySelector<HTMLButtonElement>('.banner .undo')!.click();
    http.expectOne({ method: 'DELETE', url: '/api/completions/c1' }).flush(null, { status: 404, statusText: 'Gone' });
    await settle(fixture);
    await answer(fixture, [task()]);
    expect(root.querySelector('[role=alert]')).toBeNull(); // already undone is fine
    expect(root.querySelector('.banner')!.textContent).toContain('Completion undone');
  });

  it.each([[409, 'changed since'], [500, 'could not be saved']])('explains error %i and reloads', async (status, text) => {
    const { fixture, root } = await open(TodayPage);
    await answer(fixture, [task()]);
    root.querySelector<HTMLButtonElement>('app-today-task button')!.click();
    http.expectOne('/api/tasks/t1/completions').flush({}, { status, statusText: 'Error' });
    await settle(fixture);
    await answer(fixture, [task({ done: 2 })]);
    expect(root.querySelector('[role=alert]')!.textContent).toContain(text);
    expect(root.textContent).toContain('(2/4)');
  });

  it('stays ticked until the list is up to date, so a second tap does nothing', async () => {
    const { fixture, root } = await open(TodayPage);
    await answer(fixture, [task()]);
    const row = root.querySelector<HTMLButtonElement>('app-today-task button')!;
    row.click();
    http.expectOne('/api/tasks/t1/completions').flush(completion());
    await new Promise((resolve) => setTimeout(resolve, 900)); // the new list is slow to arrive
    await settle(fixture);
    expect(row.getAttribute('aria-disabled')).toBe('true');
    row.click();
    http.expectNone('/api/tasks/t1/completions');
    await answer(fixture, [task({ done: 2 })], [completion()]);
    expect(row.getAttribute('aria-disabled')).toBe('false');
  });

  it('keeps the list when the connection is lost', async () => {
    const { fixture, root } = await open(TodayPage);
    await answer(fixture, [task()]);
    const row = root.querySelector<HTMLButtonElement>('app-today-task button')!;
    row.click();
    http.expectOne('/api/tasks/t1/completions').error(new ProgressEvent('error'));
    await settle(fixture);
    http.expectOne('/api/boards/b1/today').error(new ProgressEvent('error'));
    await settle(fixture);
    expect(root.querySelector('[role=alert]')!.textContent).toContain('could not be saved');
    expect(root.contains(row)).toBe(true);
    expect(row.getAttribute('aria-disabled')).toBe('false'); // can be tried again
  });

  it.each([
    ['2026-12-22', [], 'Your tasks begin in January 2027'],
    ['2028-01-01', [], '2027 is over'],
    ['2027-01-15', [completion()], 'Well done!'],
    ['2027-01-15', [], 'Nothing is due right now.'],
  ])('explains an empty list on %s', async (date, completed, text) => {
    const { fixture, root } = await open(TodayPage);
    await answer(fixture, [], completed, date);
    expect(root.querySelector('.empty')!.textContent).toContain(text);
  });

  it('survives logging out', async () => {
    const { fixture } = await open(TodayPage);
    await answer(fixture, []);
    fixture.destroy();
    const again = await open(TodayPage);
    http.expectOne('/api/boards/b1/today');
    again.fixture.componentRef.changeDetectorRef.detach(); // the notebook removes the page
    currentUser.set(null);
    expect(() => TestBed.tick()).not.toThrow();
  });
});

describe('LogPage', () => {
  const answer = async (fixture: ComponentFixture<unknown>, entries: Completion[], notes: object[] = []) => {
    http.expectOne('/api/boards/b1/completions').flush(entries);
    http.expectOne('/api/boards/b1/notes').flush(notes);
    return settle(fixture);
  };
  const headings = (root: HTMLElement) => [...root.querySelectorAll('h3')].map((h) => h.textContent);

  it('groups by local date, includes days with only a note, and filters by goal', async () => {
    const { fixture, root } = await open(LogPage);
    await answer(fixture, [
      completion(),
      completion({ id: 'c2', userLocalDate: '2027-01-13', goalId: 'old', goalTitle: 'Archived goal' }),
    ], [{ date: '2027-01-14', text: 'Calm day' }]);
    expect(headings(root)).toEqual([
      'Friday, January 15, 2027', 'Thursday, January 14, 2027', 'Wednesday, January 13, 2027',
    ]);
    expect(root.textContent).toContain('2 completed • 30 minutes');
    expect(root.textContent).toContain('“Calm day”');

    const chips = [...root.querySelectorAll<HTMLButtonElement>('app-goal-chip button')];
    expect(chips.map((chip) => chip.textContent!.trim())).toEqual(['2. Fitness', 'Archived goal']);
    chips[1].click();
    await settle(fixture);
    expect(headings(root)).toEqual(['Wednesday, January 13, 2027']);
  });

  it('shows two weeks at a time', async () => {
    const { fixture, root } = await open(LogPage);
    await answer(fixture, Array.from({ length: 20 }, (_, i) =>
      completion({ id: `c${i}`, userLocalDate: `2027-01-${String(20 - i).padStart(2, '0')}` })));
    expect(headings(root).length).toBe(14);
    [...root.querySelectorAll('button')].find((b) => b.textContent === 'Show earlier days')!.click();
    await settle(fixture);
    expect(headings(root).length).toBe(20);
  });

  it('saves the note for the date shown and never replaces text being written', async () => {
    const { fixture, root } = await open(LogPage);
    await answer(fixture, [], [{ date: '2027-01-15', text: 'Morning' }]);
    const input = root.querySelector<HTMLInputElement>('#daily-note')!;
    expect(input.value).toBe('Morning');
    input.value = 'Morning and evening';
    input.dispatchEvent(new Event('input'));

    TestBed.inject(UserClock).sync('2027-01-16T00:05:00Z'); // midnight passes and the page refreshes
    document.dispatchEvent(new Event('visibilitychange'));
    await settle(fixture);
    await answer(fixture, [], [{ date: '2027-01-15', text: 'Morning' }]);
    expect(input.value).toBe('Morning and evening');

    root.querySelector('form')!.dispatchEvent(new Event('submit'));
    const put = http.expectOne('/api/boards/b1/notes/2027-01-15');
    expect(put.request.body).toEqual({ text: 'Morning and evening' });
    put.flush(null);
    await settle(fixture);
    await answer(fixture, [], [{ date: '2027-01-15', text: 'Morning and evening' }]);
    expect(input.value).toBe(''); // now for the new day
  });

  it('keeps an open form when updating fails', async () => {
    const { fixture, root } = await open(LogPage);
    await answer(fixture, [completion()]);
    root.querySelector<HTMLButtonElement>('app-log-entry .edit')!.click();
    await settle(fixture);
    const note = root.querySelector('textarea')!;
    note.value = 'Half written';
    note.dispatchEvent(new Event('input'));
    document.dispatchEvent(new Event('visibilitychange')); // back from another app, offline
    await settle(fixture);
    http.expectOne('/api/boards/b1/notes');
    http.expectOne('/api/boards/b1/completions').error(new ProgressEvent('error'));
    await settle(fixture);
    expect(root.querySelector('.stale')!.textContent).toContain('could not be loaded');
    expect(root.contains(note)).toBe(true);
    expect(note.value).toBe('Half written');
  });

  it('keeps the amount when only the note of an entry changes', async () => {
    const { fixture, root } = await open(LogPage);
    await answer(fixture, [completion({ goalId: 'g1', amount: 35, unit: 'pages' })]);
    root.querySelector<HTMLButtonElement>('app-log-entry .edit')!.click();
    await settle(fixture);
    const note = root.querySelector('textarea')!;
    note.value = 'Good';
    note.dispatchEvent(new Event('input'));
    root.querySelector('app-log-entry form')!.dispatchEvent(new Event('submit'));
    expect(http.expectOne('/api/completions/c1').request.body).toEqual({ note: 'Good', amount: 35 });
  });
});
