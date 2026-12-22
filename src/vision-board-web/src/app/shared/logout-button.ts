import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../core/auth/auth.service';
import { I18nService } from '../i18n/i18n.service';
import { Icon } from './icon';

@Component({
  selector: 'app-logout-button',
  imports: [Icon],
  template: `
    <button class="icon-button" type="button" [attr.aria-label]="t().logout" [title]="t().logout" (click)="logout()">
      <app-icon name="logout" />
    </button>
    @if (failed()) {
      <p class="error" role="alert">{{ t().errorGeneric }}</p>
    }
  `,
  styles: `
    :host {
      position: relative;
    }
    .error {
      position: absolute;
      inset-block-start: 100%;
      inset-inline-end: 0;
      z-index: 1;
      inline-size: max-content;
      padding: 0.5rem 1rem;
      border-radius: 10px;
      background: var(--error-container);
    }
  `,
})
export class LogoutButton {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly t = inject(I18nService).t;
  protected readonly failed = signal(false);

  protected async logout(): Promise<void> {
    this.failed.set(false);
    try {
      await this.auth.logout();
    } catch {
      // The session may already have ended elsewhere, so ask the server for the real state.
      await this.auth.restore();
    }
    if (this.auth.isLoggedIn()) this.failed.set(true);
    else await this.router.navigateByUrl('/login');
  }
}
