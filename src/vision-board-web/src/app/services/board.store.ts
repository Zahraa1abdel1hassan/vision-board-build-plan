import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../core/auth/auth.service';
import { UserClock } from '../core/time/user-clock';
import { Board, BoardSummary } from '../models/board';

/** The notebook that is open: the user's newest active board. */
@Injectable({ providedIn: 'root' })
export class BoardStore {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);
  private readonly clock = inject(UserClock);
  private readonly state = signal<{ userId: string; board: Board | null } | null>(null);
  private refreshes = 0;

  // Tied to the user, so another person signing in on this device never sees it.
  private readonly own = computed(() => {
    const state = this.state();
    return state && state.userId === this.auth.user()?.id ? state : null;
  });
  readonly isLoaded = computed(() => this.own() !== null);
  readonly board = computed(() => this.own()?.board ?? null);

  async load(): Promise<void> {
    const userId = this.auth.user()!.id;
    const boards = await firstValueFrom(this.http.get<BoardSummary[]>('/api/boards')); // newest year first
    const newest = boards.find((board) => board.isActive);
    const board = newest ? await this.fetch(newest.id) : null;
    this.set(userId, board);
  }

  open(board: Board): void {
    this.set(this.auth.user()!.id, board);
  }

  /** Updates the progress after a change. Failing is harmless: the next refresh or visit catches up. */
  async refresh(): Promise<void> {
    const board = this.board();
    if (!board) return;
    const refresh = ++this.refreshes;
    try {
      const latest = await this.fetch(board.id);
      // Skipped when a newer refresh started or another notebook was opened in the meantime.
      if (refresh === this.refreshes && this.board() === board) this.open(latest);
    } catch {
      // Keeps showing what is there.
    }
  }

  private fetch(id: string): Promise<Board> {
    return firstValueFrom(this.http.get<Board>(`/api/boards/${id}`));
  }

  private set(userId: string, board: Board | null): void {
    if (board) this.clock.sync(board.serverTimeUtc);
    this.state.set({ userId, board });
  }
}
