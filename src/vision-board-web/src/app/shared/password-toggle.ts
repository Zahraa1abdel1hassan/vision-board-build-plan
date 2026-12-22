import { Component, inject, input, signal } from '@angular/core';
import { I18nService } from '../i18n/i18n.service';

/** Shows or hides the text of the password input it is given. */
@Component({
  selector: 'app-password-toggle',
  template: `
    <button type="button" [attr.aria-label]="t().showPassword" [attr.aria-pressed]="visible()" (click)="toggle()">
      <svg viewBox="0 0 24 24" width="22" height="22" fill="currentColor" aria-hidden="true">
        <path
          d="M12 6a9.77 9.77 0 0 1 8.82 5.5 9.77 9.77 0 0 1-17.64 0A9.77 9.77 0 0 1 12 6m0-2C7 4 2.73 7.11 1 11.5 2.73 15.89 7 19 12 19s9.27-3.11 11-7.5C21.27 7.11 17 4 12 4Zm0 5a2.5 2.5 0 1 1 0 5 2.5 2.5 0 0 1 0-5m0-2a4.5 4.5 0 1 0 0 9 4.5 4.5 0 0 0 0-9Z"
        />
        @if (visible()) {
          <path d="M3 4.4 4.4 3 21 19.6 19.6 21z" />
        }
      </svg>
    </button>
  `,
  styles: `
    button {
      display: grid;
      place-items: center;
      inline-size: 2.75rem;
      block-size: 2.75rem;
      border-radius: 999px;
      background: none;
      color: var(--on-surface-variant);
    }
    button:hover {
      color: var(--on-surface);
    }
  `,
})
export class PasswordToggle {
  readonly target = input.required<HTMLInputElement>();
  protected readonly t = inject(I18nService).t;
  protected readonly visible = signal(false);

  protected toggle(): void {
    this.visible.update((visible) => !visible);
    this.target().type = this.visible() ? 'text' : 'password';
  }
}
