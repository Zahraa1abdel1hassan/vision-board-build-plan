import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal, viewChild } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { UserClock } from '../../core/time/user-clock';
import { I18nService } from '../../i18n/i18n.service';
import { BoardContent } from '../../models/board';
import { Language } from '../../models/user';
import { BoardStore } from '../../services/board.store';
import { TemplateService } from '../../services/template.service';
import { ConfirmationDialog } from '../../shared/confirmation-dialog';

/** Creates the notebook from a template. Asks first when that would replace an existing one. */
@Component({
  selector: 'app-apply-template',
  imports: [ConfirmationDialog],
  template: `
    @if (failed()) {
      <p class="error" role="alert">{{ i18n.t().applyFailed }}</p>
    }
    <app-confirmation-dialog
      [heading]="i18n.text('replaceTitle', { year: i18n.number(year, false) })"
      [message]="message()"
      [confirmLabel]="i18n.t().replaceConfirm"
    />
  `,
  styles: ':host { display: contents; }',
})
export class ApplyTemplate {
  private readonly templates = inject(TemplateService);
  private readonly store = inject(BoardStore);
  private readonly router = inject(Router);
  protected readonly i18n = inject(I18nService);
  private readonly dialog = viewChild.required(ConfirmationDialog);

  protected readonly year = inject(UserClock).notebookYear();
  protected readonly failed = signal(false);
  readonly busy = signal(false);

  protected readonly message = computed(() => {
    const board = this.store.board();
    return board?.year === this.year
      ? this.i18n.text('replaceMessage', { goals: this.i18n.count('goal', board.goals.length) })
      : this.i18n.t().replaceMessageUnknown;
  });

  /**
   * Resolves to true once the notebook exists. `content` is the customized template;
   * without it the template is used as published.
   */
  async apply(templateId: string, language: Language, versionId?: string, content?: BoardContent): Promise<boolean> {
    if (this.busy()) return false;
    this.busy.set(true);
    this.failed.set(false);
    try {
      versionId ??= (await firstValueFrom(this.templates.preview(templateId, language))).versionId;
      const request = { versionId, year: this.year, language, content };
      const send = (replaceExisting: boolean) =>
        firstValueFrom(this.templates.apply(templateId, { ...request, replaceExisting }));
      try {
        this.store.open(await send(false));
      } catch (error) {
        if (!(error instanceof HttpErrorResponse) || error.status !== 409) throw error;
        await this.store.load(); // so the question describes the notebook as it is now
        if (!(await this.dialog().ask())) return false;
        this.store.open(await send(true));
      }
      return true;
    } catch {
      this.failed.set(true);
      return false;
    } finally {
      this.busy.set(false);
    }
  }

  async applyAndOpen(...args: Parameters<ApplyTemplate['apply']>): Promise<void> {
    if (await this.apply(...args)) await this.router.navigateByUrl('/');
  }
}
