import { Injectable, computed, inject, signal } from '@angular/core';
import { AuthService } from '../auth/auth.service';

/** The app is for 2027, so before then notebooks are still made for that year. */
const FIRST_NOTEBOOK_YEAR = 2027;

export interface YearMonth {
  year: number;
  /** 1 to 12. */
  month: number;
}

/** Calendar dates as the user sees them: the server's time in the time zone of their account. */
@Injectable({ providedIn: 'root' })
export class UserClock {
  private readonly auth = inject(AuthService);
  /** How far the device clock is behind the server, in milliseconds. */
  private readonly offset = signal(0);

  readonly timeZone = computed(() => this.auth.user()?.timeZone);

  sync(serverTimeUtc: string): void {
    this.offset.set(Date.parse(serverTimeUtc) - Date.now());
  }

  now(): YearMonth {
    const [year, month] = this.today().split('-').map(Number);
    return { year, month };
  }

  /** For example "2027-01-15". */
  today(): string {
    const parts = new Intl.DateTimeFormat('en-u-ca-gregory-nu-latn', {
      timeZone: this.timeZone(),
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
    }).formatToParts(Date.now() + this.offset());
    const read = (type: string) => parts.find((part) => part.type === type)!.value;
    return `${read('year')}-${read('month')}-${read('day')}`;
  }

  notebookYear(): number {
    return Math.max(FIRST_NOTEBOOK_YEAR, this.now().year);
  }
}
