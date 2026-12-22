import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { TranslationKey } from '../../i18n/en';
import { I18nService } from '../../i18n/i18n.service';
import { controlError, requestError } from '../../shared/form-errors';
import { PasswordToggle } from '../../shared/password-toggle';

@Component({
  selector: 'app-login',
  imports: [PasswordToggle, ReactiveFormsModule],
  templateUrl: './login.html',
})
export class Login {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly t = inject(I18nService).t;
  protected readonly controlError = controlError;
  protected readonly justRegistered = inject(ActivatedRoute).snapshot.queryParamMap.has('registered');
  protected readonly error = signal<TranslationKey | null>(null);
  protected readonly busy = signal(false);

  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    password: ['', [Validators.required, Validators.maxLength(128)]],
    rememberMe: false,
  });

  protected async submit(): Promise<void> {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.busy()) return;

    this.busy.set(true);
    this.error.set(null);
    try {
      const { email, ...rest } = this.form.getRawValue();
      await this.auth.login({ identifier: email, ...rest });
      await this.router.navigateByUrl('/');
    } catch (error) {
      this.error.set(requestError(error));
    } finally {
      this.busy.set(false);
    }
  }
}
