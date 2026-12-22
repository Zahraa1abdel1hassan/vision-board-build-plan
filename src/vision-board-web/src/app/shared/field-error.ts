import { Component, computed, inject, input } from '@angular/core';
import { I18nService } from '../i18n/i18n.service';

export interface FieldErrors {
  required?: unknown;
  pattern?: unknown;
  maxlength?: unknown;
  number?: { min: number; max: number };
  amount?: unknown;
  months?: unknown;
  unit?: unknown;
}

/** The message under a field. Give it the id the field's aria-describedby points to. */
@Component({
  selector: 'app-field-error',
  template: '{{ message() }}',
  host: { class: 'error' },
  styles: ':host { display: block; }',
})
export class FieldError {
  readonly errors = input.required<FieldErrors | null>();
  private readonly i18n = inject(I18nService);

  protected readonly message = computed(() => {
    const errors = this.errors();
    const t = this.i18n.t();
    if (!errors) return '';
    if (errors.required || errors.pattern) return t.errorRequired;
    if (errors.maxlength) return t.errorTooLong;
    if (errors.number) {
      const { min, max } = errors.number;
      return this.i18n.text('errorNumber', { min: this.i18n.number(min), max: this.i18n.number(max) });
    }
    if (errors.amount) return t.errorAmount;
    if (errors.months) return t.errorMonths;
    return errors.unit ? t.errorUnit : t.errorGeneric;
  });
}
