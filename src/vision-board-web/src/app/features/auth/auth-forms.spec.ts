import { HttpErrorResponse } from '@angular/common/http';
import { Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { I18nService } from '../../i18n/i18n.service';
import { AuthPage } from './auth-page';
import { Login } from './login';
import { Register } from './register';

describe('auth forms', () => {
  const auth = { login: vi.fn(), register: vi.fn(), saveLanguage: vi.fn().mockResolvedValue(undefined) };

  beforeEach(() => {
    auth.login.mockReset();
    auth.register.mockReset();
    TestBed.configureTestingModule({
      providers: [provideRouter([{ path: '**', children: [] }]), { provide: AuthService, useValue: auth }],
    });
    TestBed.inject(I18nService).language.set('en');
  });

  async function render<T>(component: Type<T>) {
    const fixture = TestBed.createComponent(component);
    await fixture.whenStable();
    const root = fixture.nativeElement as HTMLElement;
    return {
      root,
      async submit(values: Record<string, string> = {}) {
        for (const [id, value] of Object.entries(values)) {
          const input = root.querySelector<HTMLInputElement>(`#${id}`)!;
          input.value = value;
          input.dispatchEvent(new Event('input'));
        }
        root.querySelector('form')!.dispatchEvent(new Event('submit'));
        await fixture.whenStable();
      },
    };
  }

  const account = { displayName: 'A', email: 'a@example.com', password: 'long-enough-1' };

  it('does not send an empty login form', async () => {
    const page = await render(Login);
    await page.submit();
    expect(auth.login).not.toHaveBeenCalled();
    expect(page.root.textContent).toContain('This field is required.');
  });

  it.each([
    [401, 'Incorrect login details.'],
    [429, 'Too many attempts.'],
    [500, 'Something went wrong.'],
  ])('explains a %i login response', async (status, message) => {
    auth.login.mockRejectedValue(new HttpErrorResponse({ status }));
    const page = await render(Login);
    await page.submit({ email: 'a@example.com', password: 'b' });
    expect(page.root.querySelector('[role=alert]')!.textContent).toContain(message);
  });

  it('registers in the current language, then logs in', async () => {
    const page = await render(Register);
    await page.submit(account);
    expect(auth.register).toHaveBeenCalledOnce();
    const sent = auth.register.mock.calls[0][0];
    expect(sent).toMatchObject({ ...account, preferredLanguage: 'en' });
    expect(sent.timeZone).toBeTruthy();
    expect(auth.login).toHaveBeenCalledWith({
      identifier: account.email, password: account.password, rememberMe: false,
    });
  });

  it('goes to the login page when only the automatic login fails', async () => {
    auth.login.mockRejectedValue(new HttpErrorResponse({ status: 429 }));
    const page = await render(Register);
    await page.submit(account);
    await vi.waitFor(() => expect(TestBed.inject(Router).url).toBe('/login?registered=1'));
  });

  it.each([
    [{ password: 'short' }, 'Use at least 10 characters.'],
    [{ email: 'nope' }, 'Enter a valid email address.'],
    [{ displayName: '  ' }, 'This field is required.'],
  ])('blocks invalid registration %o', async (change, message) => {
    const page = await render(Register);
    await page.submit({ ...account, ...change });
    expect(auth.register).not.toHaveBeenCalled();
    expect(page.root.textContent).toContain(message);
  });

  it('shows and hides the password', async () => {
    const { root } = await render(Login);
    const input = root.querySelector<HTMLInputElement>('#password')!;
    const toggle = root.querySelector<HTMLButtonElement>('app-password-toggle button')!;
    toggle.click();
    expect(input.type).toBe('text');
    toggle.click();
    expect(input.type).toBe('password');
  });

  it('switches text and direction with the language button', async () => {
    const { root } = await render(AuthPage);
    root.querySelector<HTMLButtonElement>('app-language-toggle button')!.click();
    await TestBed.tick();
    expect(document.documentElement.dir).toBe('rtl');
    expect(auth.saveLanguage).toHaveBeenCalledWith('ar');
    expect(root.querySelector('h1')!.textContent).toBe('رؤيتي لعام ٢٠٢٧');
  });
});
