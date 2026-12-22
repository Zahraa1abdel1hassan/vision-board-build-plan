import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../app.routes';
import { I18nService } from '../../i18n/i18n.service';
import { User } from '../../models/user';
import { board } from '../../testing';
import { AuthService } from './auth.service';

const user: User = {
  id: '1', email: 'a@example.com', username: 'a', displayName: 'A',
  preferredLanguage: 'en', timeZone: 'UTC', weekStart: 1,
};

const savedBoard = { ...board(), id: 'b1', year: 2027, isActive: true };

describe('AuthService', () => {
  let auth: AuthService;
  let http: HttpTestingController;
  const settle = () => new Promise((resolve) => setTimeout(resolve));
  const flushToken = async () => {
    http.expectOne('/api/auth/antiforgery').flush(null);
    await settle();
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter(routes)],
    });
    auth = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function restoreSession(): Promise<void> {
    const done = auth.restore();
    http.expectOne('/api/auth/me').flush(user);
    await settle();
    await flushToken();
    await done;
  }

  it('restores a session and applies the account language', async () => {
    TestBed.inject(I18nService).language.set('ar');
    await restoreSession();
    expect(auth.user()).toEqual(user);
    expect(TestBed.inject(I18nService).language()).toBe('en');
  });

  it.each([401, 500])('starts logged out when the session check returns %i', async (status) => {
    const done = auth.restore();
    http.expectOne('/api/auth/me').flush(null, { status, statusText: 'x' });
    await done;
    expect(auth.isLoggedIn()).toBe(false);
  });

  it('fetches a new antiforgery token before and after login', async () => {
    const done = auth.login({ identifier: 'a', password: 'p', rememberMe: false });
    await flushToken();
    http.expectOne('/api/auth/login').flush(user);
    await settle();
    await flushToken();
    await done;
    expect(auth.isLoggedIn()).toBe(true);
  });

  it('stays logged in when logout fails', async () => {
    await restoreSession();
    const done = auth.logout();
    await flushToken();
    http.expectOne('/api/auth/logout').flush(null, { status: 500, statusText: 'x' });
    await expect(done).rejects.toBeTruthy();
    expect(auth.isLoggedIn()).toBe(true);
  });

  it('sends guests to login and logged-in users away from it', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/');
    expect(TestBed.inject(Router).url).toBe('/login');
    await restoreSession();
    await harness.navigateByUrl('/register');
    expect(TestBed.inject(Router).url).toBe('/');
    http.expectOne('/api/boards').flush([savedBoard]); // the notebook opens
    await settle();
    http.expectOne('/api/boards/b1').flush(savedBoard);
  });

  it('saves the language for the account but not for visitors', async () => {
    await auth.saveLanguage('ar');
    http.expectNone('/api/auth/me/language');
    await restoreSession();
    const saving = auth.saveLanguage('ar');
    const request = http.expectOne('/api/auth/me/language');
    expect(request.request.body).toEqual({ language: 'ar' });
    request.flush(null);
    await saving;
  });
});
