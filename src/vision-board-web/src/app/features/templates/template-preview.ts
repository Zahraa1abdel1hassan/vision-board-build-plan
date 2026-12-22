import { Component, ElementRef, computed, inject, input, linkedSignal, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UserClock } from '../../core/time/user-clock';
import { I18nService } from '../../i18n/i18n.service';
import { TemplateService } from '../../services/template.service';
import { Icon } from '../../shared/icon';
import { LanguageToggle } from '../../shared/language-toggle';
import { load } from '../../shared/load';
import { BoardCover } from '../../shared/notebook/board-cover';
import { GoalPlan } from '../../shared/notebook/goal-plan';
import { NotebookShell } from '../../shared/notebook/notebook-shell';
import { PageFocus } from '../../shared/page-focus';
import { ApplyTemplate } from './apply-template';
import { templateLanguage } from './template-gallery';

/** The whole template as the notebook it would become. Nothing is saved until it is used. */
@Component({
  selector: 'app-template-preview',
  imports: [ApplyTemplate, BoardCover, GoalPlan, Icon, LanguageToggle, NotebookShell, PageFocus, RouterLink],
  template: `
    <main appPageFocus>
      @if (template.data(); as template) {
        <app-notebook-shell>
          <app-board-cover startPage [board]="template.content" [year]="year" (goalSelected)="show($event)">
            <app-language-toggle />
          </app-board-cover>
          <div class="bar">
            <a class="back" routerLink="/templates" [queryParams]="{ lang: lang() }">
              <app-icon name="back" />{{ t().backToTemplates }}
            </a>
            <p>{{ t().previewNote }}</p>
          </div>
          <div class="actions">
            <a class="secondary" routerLink="customize" [queryParams]="{ lang: template.language }">{{ t().customize }}</a>
            <button
              class="primary"
              type="button"
              [disabled]="apply.busy()"
              (click)="apply.applyAndOpen(template.id, template.language, template.versionId)"
            >
              {{ t().useTemplate }}
            </button>
          </div>
          <app-apply-template #apply />
          <app-goal-plan
            #plan
            [goals]="template.content.goals"
            [index]="goal()"
            [year]="year"
            [expandAll]="true"
            (selected)="goal.set($event)"
          />
        </app-notebook-shell>
      } @else {
        <div class="paper">
          @if (template.failed()) {
            <p role="alert">{{ t().loadFailed }}</p>
            <button class="primary" type="button" (click)="template.retry()">{{ t().retry }}</button>
          } @else {
            <p role="status">{{ t().loading }}</p>
          }
          <a class="back" routerLink="/templates"><app-icon name="back" />{{ t().backToTemplates }}</a>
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
    .bar p {
      color: var(--on-surface-variant);
      font-size: 0.875rem;
    }
    .actions {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 0.5rem;
    }
    app-goal-plan {
      scroll-margin-block-start: 1rem;
    }
    @media (max-width: 59.99rem) {
      app-notebook-shell {
        min-block-size: 100dvh;
        padding-block-end: calc(4.5rem + env(safe-area-inset-bottom));
      }
      .actions {
        position: fixed;
        inset-inline: 0;
        inset-block-end: 0;
        z-index: 10;
        padding: 0.75rem 1rem calc(0.75rem + env(safe-area-inset-bottom));
        border-block-start: 1px solid var(--outline-variant);
        background: var(--surface-container-low);
      }
    }
  `,
})
export class TemplatePreviewPage {
  private readonly service = inject(TemplateService);
  private readonly i18n = inject(I18nService);
  protected readonly t = this.i18n.t;
  protected readonly year = inject(UserClock).notebookYear();
  private readonly plan = viewChild('plan', { read: ElementRef });

  readonly id = input.required<string>();
  readonly lang = input<string>();

  protected readonly template = load(
    computed(() => ({ id: this.id(), language: templateLanguage(this.lang(), this.i18n.language()) }), {
      equal: (a, b) => a.id === b.id && a.language === b.language,
    }),
    ({ id, language }) => this.service.preview(id, language),
  );
  protected readonly goal = linkedSignal({ source: this.id, computation: () => 0 });

  /** From the cover, which can be far above the plan. */
  protected show(goal: number): void {
    this.goal.set(goal);
    (this.plan()?.nativeElement as HTMLElement | undefined)?.scrollIntoView();
  }
}
