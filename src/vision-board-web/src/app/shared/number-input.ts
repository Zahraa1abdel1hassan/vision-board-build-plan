import { Directive, ElementRef, effect, inject, untracked } from '@angular/core';
import { AbstractControl, ControlValueAccessor, NG_VALUE_ACCESSOR, ValidatorFn } from '@angular/forms';
import { I18nService } from '../i18n/i18n.service';

/**
 * A text input for a number. It shows the digits of the interface language and accepts both Arabic and
 * Latin ones, which `type="number"` does not. The control holds a number, null when empty, or NaN when
 * the text is not a number.
 */
@Directive({
  selector: 'input[appNumber]',
  host: { type: 'text', inputmode: 'decimal', autocomplete: 'off', '(input)': 'read()', '(blur)': 'leave()' },
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: NumberInput, multi: true }],
})
export class NumberInput implements ControlValueAccessor {
  private readonly input = inject<ElementRef<HTMLInputElement>>(ElementRef).nativeElement;
  private readonly i18n = inject(I18nService);
  private value: number | null = null;
  private changed: (value: number | null) => void = () => {};
  private touched: () => void = () => {};

  constructor() {
    effect(() => {
      this.i18n.language();
      untracked(() => this.show());
    });
  }

  writeValue(value: number | null): void {
    this.value = value;
    this.input.value = '';
    this.show();
  }

  registerOnChange(changed: (value: number | null) => void): void {
    this.changed = changed;
  }

  registerOnTouched(touched: () => void): void {
    this.touched = touched;
  }

  setDisabledState(disabled: boolean): void {
    this.input.disabled = disabled;
  }

  protected read(): void {
    this.value = parseNumber(this.input.value);
    this.changed(this.value);
  }

  protected leave(): void {
    this.show();
    this.touched();
  }

  /** Text that is not a number stays as typed, so the user can correct it. */
  private show(): void {
    if (this.value === null) this.input.value = '';
    else if (!Number.isNaN(this.value)) this.input.value = this.i18n.number(this.value, false);
  }
}

export function parseNumber(text: string): number | null {
  const latin = text
    .replace(/[٠-٩]/g, (digit) => String(digit.charCodeAt(0) - 0x660))
    .replace(/[۰-۹]/g, (digit) => String(digit.charCodeAt(0) - 0x6f0))
    .replace(/٫/g, '.')
    .replace(/٬/g, ',')
    .trim();
  if (!latin) return null;
  // Commas only between thousands: "12,5" is a mistake to point out, not 125.
  return /^(\d+|\d{1,3}(,\d{3})+)(\.\d+)?$/.test(latin) ? Number(latin.replace(/,/g, '')) : NaN;
}

/** Requires a whole number in the range. */
export function wholeNumber(min: number, max: number): ValidatorFn {
  return ({ value }: AbstractControl<number | null>) =>
    value !== null && Number.isInteger(value) && value >= min && value <= max ? null : { number: { min, max } };
}

/** Allows an empty value or an amount the server accepts. */
export const optionalAmount: ValidatorFn = ({ value }: AbstractControl<number | null>) =>
  value === null || (value >= 0.01 && value <= 1_000_000_000_000) ? null : { amount: true };
