import { DOCUMENT } from '@angular/common';
import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { Language } from '../models/user';
import { ar } from './ar';
import { Dictionary, TranslationKey, en } from './en';
import { Countable, plurals } from './plurals';

const dictionaries: Record<Language, Dictionary> = { ar, en };

// Pinned, because plain "ar" may use Latin digits, another calendar or Levantine month names.
const locales: Record<Language, string> = { ar: 'ar-EG-u-nu-arab-ca-gregory', en: 'en-US-u-ca-gregory' };

@Injectable({ providedIn: 'root' })
export class I18nService {
  private readonly document = inject(DOCUMENT);

  /** Starts from the browser language; the account preference takes over after login. */
  readonly language = signal<Language>(
    this.document.defaultView?.navigator.language.startsWith('en') ? 'en' : 'ar',
  );
  /** Names the current page in the browser tab. */
  readonly pageTitle = signal<TranslationKey | null>(null);
  readonly t = computed(() => dictionaries[this.language()]);
  readonly months = computed(() => {
    const format = new Intl.DateTimeFormat(locales[this.language()], { month: 'long', timeZone: 'UTC' });
    return Array.from({ length: 12 }, (_, month) => format.format(Date.UTC(2027, month, 1)));
  });

  constructor() {
    effect(() => {
      const root = this.document.documentElement;
      root.lang = this.language();
      root.dir = this.language() === 'ar' ? 'rtl' : 'ltr';
      const page = this.pageTitle();
      this.document.title = page ? `${this.t()[page]} · ${this.t().appName}` : this.t().appName;
    });
  }

  toggle(): void {
    this.language.update((language) => (language === 'ar' ? 'en' : 'ar'));
  }

  /** Fills the `{name}` placeholders of a translation. */
  text(key: TranslationKey, values: Record<string, string>): string {
    return fill(this.t()[key], values);
  }

  number(value: number, useGrouping = true): string {
    return new Intl.NumberFormat(locales[this.language()], { maximumFractionDigits: 2, useGrouping }).format(value);
  }

  percent(ratio: number): string {
    // Rounded down, so that 100% always means finished. The tiny addition undoes errors like 28.999….
    return this.number(Math.floor(ratio * 100 + 1e-9)) + (this.language() === 'ar' ? '٪' : '%');
  }

  /** "٥ أهداف", "5 goals" and so on, following the language's plural rules. */
  count(what: Countable, n: number): string {
    const forms = plurals[this.language()][what];
    return fill(forms[new Intl.PluralRules(this.language()).select(n)] ?? forms.other, { n: this.number(n) });
  }

  /** `month` is 1 to 12. */
  monthYear(month: number, year: number): string {
    return `${this.months()[month - 1]} ${this.number(year, false)}`;
  }

  /** "الجمعة، ١٥ يناير ٢٠٢٧". Takes a date such as "2027-01-15". */
  fullDate(date: string): string {
    return new Intl.DateTimeFormat(locales[this.language()], { dateStyle: 'full', timeZone: 'UTC' })
      .format(new Date(`${date}T00:00:00Z`));
  }

  time(instant: string, timeZone: string | undefined): string {
    return new Intl.DateTimeFormat(locales[this.language()], { timeStyle: 'short', timeZone }).format(new Date(instant));
  }

  /** "٣ ساعات و١٥ دقيقة". */
  duration(minutes: number): string {
    const hours = Math.floor(minutes / 60);
    const parts = [
      ...(hours ? [this.count('hour', hours)] : []),
      ...(minutes % 60 || !hours ? [this.count('minute', minutes % 60)] : []),
    ];
    return new Intl.ListFormat(this.language(), { type: 'unit' }).format(parts);
  }

  monthRange(start: number, end: number, year: number): string {
    const last = this.monthYear(end, year);
    return start === end ? last : `${this.months()[start - 1]} – ${last}`;
  }
}

function fill(text: string, values: Record<string, string>): string {
  return text.replace(/\{(\w+)\}/g, (match, name: string) => values[name] ?? match);
}
