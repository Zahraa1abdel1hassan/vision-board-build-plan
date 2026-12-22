import { HttpErrorResponse } from '@angular/common/http';
import { AbstractControl } from '@angular/forms';
import { TranslationKey } from '../i18n/en';

/** The message for a control's first error, once the user has interacted with it. */
export function controlError(control: AbstractControl): TranslationKey | null {
  if (!control.touched || !control.errors) return null;
  if (control.hasError('required')) return 'errorRequired';
  if (control.hasError('email')) return 'errorEmail';
  if (control.hasError('pattern')) return 'errorRequired'; // only used to reject blank text
  if (control.hasError('minlength')) return 'errorPasswordLength';
  if (control.hasError('maxlength')) return 'errorTooLong';
  return 'errorGeneric';
}

export function requestError(error: unknown): TranslationKey {
  if (!(error instanceof HttpErrorResponse)) return 'errorGeneric';
  if (error.status === 401) return 'errorCredentials';
  if (error.status === 409) return 'errorDuplicate';
  if (error.status === 429) return 'errorThrottled';
  if (error.error?.errors?.Password) return 'errorPasswordWeak';
  return 'errorGeneric';
}
