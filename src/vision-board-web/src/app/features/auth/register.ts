import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { TranslationKey } from '../../i18n/en';
import { I18nService } from '../../i18n/i18n.service';
import { controlError, requestError } from '../../shared/form-errors';
import { PasswordToggle } from '../../shared/password-toggle';

@Component({
  selector: 'app-register',
  imports: [PasswordToggle, ReactiveFormsModule],
  templateUrl: './register.html',
})
export class Register {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly i18n = inject(I18nService);

  protected readonly t = this.i18n.t;
  protected readonly controlError = controlError;
  protected readonly error = signal<TranslationKey | null>(null);
  protected readonly busy = signal(false);

  // Mirrors the server rules in RegisterRequest; the server remains the authority.
  protected readonly form = inject(NonNullableFormBuilder).group({
    displayName: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(80)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    password: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(128)]],
  });

  protected async submit(): Promise<void> {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.busy()) return;

    this.busy.set(true);
    this.error.set(null);
    const account = this.form.getRawValue();
    try {
      await this.auth.register({
        ...account,
        // The language the visitor is reading becomes the account's language.
        preferredLanguage: this.i18n.language(),
        timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone,
      });
      await this.openNotebook(account.email, account.password);
    } catch (error) {
      this.error.set(requestError(error));
    } finally {
      this.busy.set(false);
    }
  }

  private async openNotebook(identifier: string, password: string): Promise<void> {
    try {
      await this.auth.login({ identifier, password, rememberMe: false });
      await this.router.navigateByUrl('/');
    } catch {
      // The account exists, so an error here must not look like a failed registration.
      await this.router.navigate(['/login'], { queryParams: { registered: 1 } });
    }
  }
}
