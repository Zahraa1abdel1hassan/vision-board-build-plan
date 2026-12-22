import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { AuthService } from '../../core/auth/auth.service';
import { sessionExpiredInterceptor } from '../../core/auth/session-expired.interceptor';
import { I18nService } from '../../i18n/i18n.service';
import { TemplateSummary } from '../../models/template';
import { User } from '../../models/user';
import { BoardStore } from '../../services/board.store';
import { board, user } from '../../testing';
import { ApplyTemplate } from './apply-template';
import { TemplateGallery } from './template-gallery';

const currentUser = signal<User | null>(user);
const settle = () => new Promise((resolve) => setTimeout(resolve));
const savedBoard = { ...board(), id: 'b1', year: 2027, isActive: true, serverTimeUtc: '2027-01-15T10:00:00Z' };
let http: HttpTestingController;

beforeEach(() => {
  currentUser.set(user);
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(withInterceptors([sessionExpiredInterceptor])),
      provideHttpClientTesting(),
      provideRouter(
        [{ path: 'templates', component: TemplateGallery }, { path: '**', children: [] }],
        withComponentInputBinding(),
      ),
      {
        provide: AuthService,
        useValue: { user: currentUser, isLoggedIn: () => !!currentUser(), clearSession: () => currentUser.set(null) },
      },
    ],
  });
  TestBed.inject(I18nService).language.set('en');
  http = TestBed.inject(HttpTestingController);
});

describe('BoardStore', () => {
  it('opens the newest active board and hides it from the next user', async () => {
    const store = TestBed.inject(BoardStore);
    const loading = store.load();
    http.expectOne('/api/boards').flush([{ id: 'b2', year: 2028, isActive: false }, { id: 'b1', year: 2027, isActive: true }]);
    await settle();
    http.expectOne('/api/boards/b1').flush(savedBoard);
    await loading;
    expect(store.board()?.id).toBe('b1');

    currentUser.set({ ...user, id: 'u2' });
    expect(store.board()).toBeNull();
    expect(store.isLoaded()).toBe(false);
  });

  it('returns to the login page when the session has ended', async () => {
    const loading = TestBed.inject(BoardStore).load();
    http.expectOne('/api/boards').flush(null, { status: 401, statusText: 'Unauthorized' });
    await expect(loading).rejects.toBeTruthy();
    await settle();
    expect(currentUser()).toBeNull();
    expect(TestBed.inject(Router).url).toBe('/login');
  });
});

describe('ApplyTemplate', () => {
  // jsdom has no modal dialogs.
  beforeEach(() => {
    HTMLDialogElement.prototype.showModal = function () { this.open = true; };
    HTMLDialogElement.prototype.close = function (value = '') {
      this.returnValue = value;
      this.open = false;
      this.dispatchEvent(new Event('close'));
    };
  });

  async function applyWithConflict() {
    const fixture = TestBed.createComponent(ApplyTemplate);
    await fixture.whenStable();
    const result = fixture.componentInstance.apply('t1', 'ar', 'v1');
    const first = http.expectOne('/api/templates/t1/apply');
    expect(first.request.body).toMatchObject({ versionId: 'v1', language: 'ar', replaceExisting: false });
    first.flush({ code: 'board_year_exists' }, { status: 409, statusText: 'Conflict' });
    await settle();
    http.expectOne('/api/boards').flush([savedBoard]);
    await settle();
    http.expectOne('/api/boards/b1').flush(savedBoard);
    await settle();
    await fixture.whenStable();
    const root = fixture.nativeElement as HTMLElement;
    return { fixture, result, root, answer: (selector: string) => root.querySelector<HTMLButtonElement>(selector)!.click() };
  }

  it('changes nothing when the user cancels', async () => {
    const { result, root, answer } = await applyWithConflict();
    expect(root.querySelector('dialog')!.open).toBe(true);
    expect(root.textContent).toContain('1 goal');
    answer('.secondary');
    expect(await result).toBe(false);
    http.verify();
  });

  it('replaces the notebook only after confirmation', async () => {
    const { result, answer } = await applyWithConflict();
    answer('.primary');
    await settle();
    const second = http.expectOne('/api/templates/t1/apply');
    expect(second.request.body.replaceExisting).toBe(true);
    second.flush({ ...savedBoard, title: 'New' });
    expect(await result).toBe(true);
    expect(TestBed.inject(BoardStore).board()?.title).toBe('New');
  });

  it('says so when applying fails', async () => {
    const fixture = TestBed.createComponent(ApplyTemplate);
    const result = fixture.componentInstance.apply('t1', 'ar', 'v1');
    http.expectOne('/api/templates/t1/apply').flush(null, { status: 500, statusText: 'Error' });
    expect(await result).toBe(false);
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).querySelector('[role=alert]')).toBeTruthy();
  });
});

describe('TemplateGallery', () => {
  const template = (id: string, change: Partial<TemplateSummary> = {}): TemplateSummary => ({
    id, categoryKey: 'learning', categoryName: 'Learning', imageKey: 'books', isFeatured: false, name: id, summary: '',
    languages: ['ar', 'en'], goalCount: 4, stageCount: 8, taskCount: 16, ...change,
  });

  async function open(url: string, language: string) {
    const harness = await RouterTestingHarness.create(url);
    http.expectOne('/api/boards').flush([]);
    http.expectOne(`/api/templates?language=${language}`).flush([
      template('A'), template('B', { categoryKey: 'wellness', isFeatured: true }), template('C'),
    ]);
    http.expectOne('/api/templates/categories?language=en').flush([
      { key: 'learning', name: 'Learning' }, { key: 'wellness', name: 'Wellness' },
    ]);
    await harness.fixture.whenStable();
    const root = harness.routeNativeElement!;
    const names = () => [...root.querySelectorAll('app-template-card h2 bdi')].map((e) => e.textContent);
    return { harness, root, names };
  }

  it('filters by category and featured, keeping the choice in the address', async () => {
    const { harness, root, names } = await open('/templates', 'en');
    expect(names()).toEqual(['A', 'B', 'C']);
    const chip = (text: string) =>
      [...root.querySelectorAll<HTMLButtonElement>('.chip')].find((e) => e.textContent!.includes(text))!;
    chip('Learning (2)').click();
    await harness.fixture.whenStable();
    expect(names()).toEqual(['A', 'C']);
    expect(TestBed.inject(Router).url).toBe('/templates?category=learning');
    chip('Featured (1)').click();
    await harness.fixture.whenStable();
    expect(names()).toEqual(['B']);
  });

  it('can list templates in another language than the interface', async () => {
    const { names } = await open('/templates?lang=ar', 'ar');
    expect(names().length).toBe(3);
  });
});
