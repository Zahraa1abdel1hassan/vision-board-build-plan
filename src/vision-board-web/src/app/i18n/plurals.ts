import { Language } from '../models/user';

export type Countable = 'goal' | 'stage' | 'task' | 'minute' | 'hour' | 'remaining' | 'completion' | 'weekly' | 'monthly';

/** `{n}` is replaced by the number. Categories a language does not use fall back to `other`. */
type Forms = Partial<Record<Intl.LDMLPluralRule, string>> & { other: string };

export const plurals: Record<Language, Record<Countable, Forms>> = {
  ar: {
    goal: { zero: 'لا أهداف', one: 'هدف واحد', two: 'هدفان', few: '{n} أهداف', many: '{n} هدفًا', other: '{n} هدف' },
    stage: { zero: 'لا مراحل', one: 'مرحلة واحدة', two: 'مرحلتان', few: '{n} مراحل', other: '{n} مرحلة' },
    task: { zero: 'لا مهام', one: 'مهمة واحدة', two: 'مهمتان', few: '{n} مهام', other: '{n} مهمة' },
    minute: { one: 'دقيقة واحدة', two: 'دقيقتان', few: '{n} دقائق', other: '{n} دقيقة' },
    hour: { one: 'ساعة واحدة', two: 'ساعتان', few: '{n} ساعات', other: '{n} ساعة' },
    remaining: { zero: 'لا مهام متبقية', one: 'مهمة متبقية', two: 'مهمتان متبقيتان', few: '{n} مهام متبقية', other: '{n} مهمة متبقية' },
    completion: { zero: 'لا إنجازات', one: 'إنجاز واحد', two: 'إنجازان', few: '{n} إنجازات', many: '{n} إنجازًا', other: '{n} إنجاز' },
    weekly: { one: 'أسبوعيًا', two: 'مرتين أسبوعيًا', few: '{n} مرات أسبوعيًا', other: '{n} مرة أسبوعيًا' },
    monthly: { one: 'شهريًا', two: 'مرتين شهريًا', few: '{n} مرات شهريًا', other: '{n} مرة شهريًا' },
  },
  en: {
    goal: { one: '1 goal', other: '{n} goals' },
    stage: { one: '1 stage', other: '{n} stages' },
    task: { one: '1 task', other: '{n} tasks' },
    minute: { one: '1 minute', other: '{n} minutes' },
    hour: { one: '1 hour', other: '{n} hours' },
    remaining: { one: '1 task left', other: '{n} tasks left' },
    completion: { one: '1 completed', other: '{n} completed' },
    weekly: { one: 'Weekly', other: '{n} times a week' },
    monthly: { one: 'Monthly', other: '{n} times a month' },
  },
};
