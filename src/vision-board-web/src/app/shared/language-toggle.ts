import { Component, inject } from '@angular/core';
import { AuthService } from '../core/auth/auth.service';
import { I18nService } from '../i18n/i18n.service';

@Component({
  selector: 'app-language-toggle',
  template: `
    <button type="button" [attr.aria-label]="t().switchLanguage" (click)="toggle()">
      <svg viewBox="0 0 24 24" width="22" height="22" fill="currentColor" aria-hidden="true">
        <path
          d="m12.87 15.07-2.54-2.51.03-.03A17.52 17.52 0 0 0 14.07 6H17V4h-7V2H8v2H1v1.99h11.17A15.7 15.7 0 0 1 9 11.35 15.4 15.4 0 0 1 6.69 8h-2a17.6 17.6 0 0 0 2.98 4.56l-5.09 5.02L4 19l5-5 3.11 3.11.76-2.04ZM18.5 10h-2L12 22h2l1.12-3h4.75L21 22h2l-4.5-12Zm-2.62 7 1.62-4.33L19.12 17h-3.24Z"
        />
      </svg>
      <span aria-hidden="true">{{ i18n.language() === 'ar' ? 'EN' : 'عربي' }}</span>
    </button>
  `,
  styles: `
    button {
      display: inline-flex;
      align-items: center;
      gap: 0.25rem;
      min-block-size: 2.75rem;
      padding-inline: 1rem;
      border: 1px solid var(--outline-variant);
      border-radius: 999px;
      background: var(--secondary-container);
      color: var(--on-secondary-container);
      font-size: 0.75rem;
      font-weight: 600;
    }
    button:hover {
      background: var(--surface-container-high);
    }
  `,
})
export class LanguageToggle {
  protected readonly i18n = inject(I18nService);
  protected readonly t = this.i18n.t;
  private readonly auth = inject(AuthService);

  protected toggle(): void {
    this.i18n.toggle();
    // The page has already switched; if saving fails, only the next visit starts in the old language.
    this.auth.saveLanguage(this.i18n.language()).catch(() => {});
  }
}
