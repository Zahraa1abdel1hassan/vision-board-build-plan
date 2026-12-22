import { Signal, computed, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { Observable, catchError, map, of, scan, switchMap, tap } from 'rxjs';

export interface Loaded<T> {
  /**
   * The latest data. Kept while newer data is loading, so the page does not flicker, and when loading
   * the same thing again fails, so a lost connection does not take away what is on the screen.
   */
  data: Signal<T | undefined>;
  /** Whether the latest attempt failed. */
  failed: Signal<boolean>;
  /** Resolves when the new attempt has succeeded or failed. */
  retry(): Promise<void>;
}

interface Result<Q, T> {
  query: Q;
  data?: T;
  failed: boolean;
}

/** Fetches again whenever `query` changes and ignores answers to older queries. */
export function load<Q, T>(query: Signal<Q>, fetch: (query: Q) => Observable<T>): Loaded<T> {
  const attempt = signal(0);
  const request = computed(() => ({ query: query(), attempt: attempt() }));
  let waiting: (() => void)[] = [];
  const result = toSignal(
    toObservable(request).pipe(
      switchMap(({ query }) =>
        fetch(query).pipe(
          map((data): Result<Q, T> => ({ query, data, failed: false })),
          catchError(() => of<Result<Q, T>>({ query, failed: true })),
        ),
      ),
      scan((before, now) => (now.failed && before.query === now.query ? { ...now, data: before.data } : now)),
      tap(() => {
        waiting.forEach((resolve) => resolve());
        waiting = [];
      }),
    ),
  );
  return {
    data: computed(() => result()?.data),
    failed: computed(() => result()?.failed ?? false),
    retry: () => {
      attempt.update((n) => n + 1);
      return new Promise((resolve) => waiting.push(resolve));
    },
  };
}
