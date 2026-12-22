import { TestBed } from '@angular/core/testing';
import { ar } from './ar';
import { en } from './en';
import { I18nService } from './i18n.service';

describe('I18nService', () => {
  const service = (language: 'ar' | 'en') => {
    const i18n = TestBed.inject(I18nService);
    i18n.language.set(language);
    return i18n;
  };

  it('uses Arabic digits, the Gregorian calendar and plural forms in Arabic', () => {
    const i18n = service('ar');
    expect(i18n.monthYear(10, 2027)).toBe('أكتوبر ٢٠٢٧');
    expect(i18n.monthRange(1, 3, 2027)).toBe('يناير – مارس ٢٠٢٧');
    expect(i18n.percent(0.3)).toBe('٣٠٪');
    expect([1, 2, 5, 11, 100].map((n) => i18n.count('goal', n)))
      .toEqual(['هدف واحد', 'هدفان', '٥ أهداف', '١١ هدفًا', '١٠٠ هدف']);
    expect([2, 10, 22].map((n) => i18n.count('task', n))).toEqual(['مهمتان', '١٠ مهام', '٢٢ مهمة']);
  });

  it('uses Latin digits in English', () => {
    const i18n = service('en');
    expect(i18n.monthRange(4, 4, 2027)).toBe('April 2027');
    expect(i18n.count('goal', 1)).toBe('1 goal');
    expect(i18n.count('weekly', 3)).toBe('3 times a week');
  });

  it('formats dates, times and durations in both languages', () => {
    const ar = service('ar');
    expect(ar.fullDate('2027-01-15')).toBe('الجمعة، ١٥ يناير ٢٠٢٧');
    expect(ar.duration(195)).toBe('٣ ساعات و١٥ دقيقة');
    expect(ar.duration(120)).toBe('ساعتان');
    expect(ar.time('2027-01-15T05:45:00Z', 'Asia/Beirut')).toMatch(/٧:٤٥\sص/);
    const en = service('en');
    expect(en.fullDate('2027-01-15')).toBe('Friday, January 15, 2027');
    expect(en.duration(0)).toBe('0 minutes');
    expect(en.time('2027-01-15T22:30:00Z', 'Asia/Beirut')).toMatch(/12:30\sAM/);
  });

  it('rounds percentages down, so that 100% means finished', () => {
    expect([0.29, 0.996, 1].map((ratio) => service('en').percent(ratio))).toEqual(['29%', '99%', '100%']);
  });

  it('has the same placeholders in both languages', () => {
    const names = (text: string) => (text.match(/\{\w+\}/g) ?? []).sort();
    for (const key of Object.keys(en) as (keyof typeof en)[]) expect(names(ar[key]), key).toEqual(names(en[key]));
  });
});
