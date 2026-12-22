import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { I18nService } from '../../i18n/i18n.service';
import { BoardStore } from '../../services/board.store';
import { Icon } from '../../shared/icon';
import { LanguageToggle } from '../../shared/language-toggle';
import { LogoutButton } from '../../shared/logout-button';
import { BoardCover } from '../../shared/notebook/board-cover';
import { BottomNavigation } from '../../shared/notebook/bottom-navigation';
import { NotebookShell } from '../../shared/notebook/notebook-shell';
import { NotebookTabs } from '../../shared/notebook/notebook-tabs';
import { sections } from '../../shared/notebook/sections';
import { PageFocus } from '../../shared/page-focus';

/** The user's notebook: the cover next to the chosen section, or one at a time on small screens. */
@Component({
  selector: 'app-notebook',
  imports: [
    BoardCover, BottomNavigation, Icon, LanguageToggle, LogoutButton, NotebookShell, NotebookTabs, PageFocus,
    RouterLink, RouterOutlet,
  ],
  template: `
    <main appPageFocus>
      @if (store.board(); as board) {
        <app-notebook-shell [class]="section() === 'cover' ? 'show-start' : 'show-end'">
          <app-board-cover startPage [board]="board" [year]="board.year" (goalSelected)="openGoal($event)">
            <app-language-toggle />
            <a class="icon-button" routerLink="/templates" [attr.aria-label]="t().templates" [title]="t().templates">
              <app-icon name="templates" />
            </a>
            <app-logout-button />
          </app-board-cover>
          <app-notebook-tabs [active]="section()" />
          <router-outlet />
        </app-notebook-shell>
        <app-bottom-navigation [active]="section()" />
      } @else {
        <div class="paper">
          @if (failed()) {
            <p role="alert">{{ t().loadFailed }}</p>
            <button class="primary" type="button" (click)="load()">{{ t().retry }}</button>
          } @else {
            <p role="status">{{ t().loading }}</p>
          }
        </div>
      }
    </main>
  `,
  styles: `
    main {
      display: grid;
      place-items: center;
      inline-size: 100%;
    }
    @media (max-width: 59.99rem) {
      app-notebook-shell {
        min-block-size: 100dvh;
        padding-block-end: calc(4.5rem + env(safe-area-inset-bottom));
      }
    }
  `,
})
export class Notebook {
  private readonly router = inject(Router);
  protected readonly store = inject(BoardStore);
  protected readonly t = inject(I18nService).t;
  protected readonly failed = signal(false);

  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );
  protected readonly section = computed(() => {
    const url = this.url();
    return sections.find((section) => section.path !== '/' && url.startsWith(section.path))?.name ?? 'cover';
  });

  constructor() {
    if (!this.store.board()) void this.load();
  }

  protected async load(): Promise<void> {
    this.failed.set(false);
    try {
      await this.store.load();
      // A user without a notebook starts by choosing a template.
      if (!this.store.board()) await this.router.navigateByUrl('/templates', { replaceUrl: true });
    } catch {
      this.failed.set(true);
    }
  }

  protected openGoal(index: number): void {
    void this.router.navigate(['/plan', this.store.board()!.goals[index].id]);
  }
}
