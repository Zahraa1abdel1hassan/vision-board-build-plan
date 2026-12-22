import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../../i18n/i18n.service';
import { Language, LoginRequest, RegisterRequest, User } from '../../models/user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly i18n = inject(I18nService);
  private readonly currentUser = signal<User | null>(null);

  readonly user = this.currentUser.asReadonly();
  readonly isLoggedIn = computed(() => this.currentUser() !== null);

  /** Restores the session from the HttpOnly cookie. Never rejects, so the app always starts. */
  async restore(): Promise<void> {
    try {
      this.setUser(await firstValueFrom(this.http.get<User>('/api/auth/me')));
      await this.refreshToken();
    } catch {
      this.currentUser.set(null);
    }
  }

  async register(request: RegisterRequest): Promise<void> {
    await this.refreshToken();
    await firstValueFrom(this.http.post<User>('/api/auth/register', request));
  }

  async login(request: LoginRequest): Promise<void> {
    await this.refreshToken();
    const user = await firstValueFrom(this.http.post<User>('/api/auth/login', request));
    // Antiforgery tokens are bound to the identity, so the anonymous one is no longer valid.
    await this.refreshToken();
    this.setUser(user);
  }

  async logout(): Promise<void> {
    await this.refreshToken();
    await firstValueFrom(this.http.post<void>('/api/auth/logout', null));
    this.currentUser.set(null);
  }

  /** Forgets the user after the server has ended the session. */
  clearSession(): void {
    this.currentUser.set(null);
  }

  /** Remembers the language for the account. Visitors only change the page. */
  async saveLanguage(language: Language): Promise<void> {
    if (this.isLoggedIn()) {
      await firstValueFrom(this.http.put<void>('/api/auth/me/language', { language }));
    }
  }

  private setUser(user: User): void {
    this.currentUser.set(user);
    this.i18n.language.set(user.preferredLanguage);
  }

  /** Sets the XSRF-TOKEN cookie, which Angular echoes in the X-XSRF-TOKEN header. */
  private refreshToken(): Promise<void> {
    return firstValueFrom(this.http.get<void>('/api/auth/antiforgery'));
  }
}
