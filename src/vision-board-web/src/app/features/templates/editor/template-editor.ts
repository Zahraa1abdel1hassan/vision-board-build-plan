import {
  Component, DestroyRef, ElementRef, Injector, OnInit, afterNextRender, inject, input, signal, viewChild,
} from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { I18nService } from '../../../i18n/i18n.service';
import { TemplatePreview } from '../../../models/template';
import { Language } from '../../../models/user';
import { PhotoService } from '../../../services/photo.service';
import { TemplateService } from '../../../services/template.service';
import { ConfirmationDialog } from '../../../shared/confirmation-dialog';
import { Icon } from '../../../shared/icon';
import { LanguageToggle } from '../../../shared/language-toggle';
import { GoalChip } from '../../../shared/notebook/goal-chip';
import { NotebookShell } from '../../../shared/notebook/notebook-shell';
import { PageFocus } from '../../../shared/page-focus';
import { ApplyTemplate } from '../apply-template';
import { templateLanguage } from '../template-gallery';
import { FieldError } from '../../../shared/field-error';
import { GoalEditor } from './goal-editor';
import { Removals } from './removals';
import { BoardForm, boardForm, clearHiddenErrors, goalForm, limits, newGoal, toContent } from './template-form';

/** Changes a private copy of a template before the notebook is created. The template is never modified. */
@Component({
  selector: 'app-template-editor',
  imports: [
    ApplyTemplate, ConfirmationDialog, FieldError, GoalChip, GoalEditor, Icon, LanguageToggle, NotebookShell,
    PageFocus, ReactiveFormsModule, RouterLink,
  ],
  templateUrl: './template-editor.html',
  styleUrl: './template-editor.scss',
  host: { '(window:beforeunload)': 'warnBeforeUnload($event)' },
})
export class TemplateEditor implements OnInit {
  private readonly templates = inject(TemplateService);
  protected readonly photos = inject(PhotoService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  protected readonly i18n = inject(I18nService);
  protected readonly t = this.i18n.t;
  protected readonly limits = limits;

  readonly id = input.required<string>();
  readonly lang = input<string>();

  protected readonly template = signal<TemplatePreview | null>(null);
  protected readonly failed = signal(false);
  protected readonly invalid = signal(false);
  protected readonly goal = signal(0);
  protected readonly removals = new Removals();
  protected form!: BoardForm;
  private language!: Language;

  private readonly apply = viewChild(ApplyTemplate);
  private readonly leaveDialog = viewChild.required<ConfirmationDialog>('leave');

  /** Photos stored while editing. The ones the notebook does not use are deleted at the end. */
  private readonly uploads = new Set<string>();
  private isApplied = false;

  constructor() {
    inject(DestroyRef).onDestroy(() => this.deleteUnusedPhotos());
  }

  ngOnInit(): void {
    // Fixed from here on: switching the interface language must not replace the user's edits.
    this.language = templateLanguage(this.lang(), this.i18n.language());
    void this.load();
  }

  protected async load(): Promise<void> {
    this.failed.set(false);
    try {
      const template = await firstValueFrom(this.templates.preview(this.id(), this.language));
      this.form = boardForm(template.content);
      this.template.set(template);
    } catch {
      this.failed.set(true);
    }
  }

  protected addGoal(): void {
    this.form.controls.goals.push(goalForm(newGoal()));
    this.form.markAsDirty();
    this.goal.set(this.form.controls.goals.length - 1);
    this.focus('#goal-title');
  }

  protected removeGoal(): void {
    this.removals.remove(this.form.controls.goals, this.goal());
    this.goal.update((index) => Math.max(0, Math.min(index, this.form.controls.goals.length - 1)));
  }

  protected addUpload(id: string): void {
    this.uploads.add(id);
  }

  protected async submit(): Promise<void> {
    if (this.photos.isUploading()) return; // or the notebook would miss the photo
    clearHiddenErrors(this.form);
    this.form.markAllAsTouched();
    this.invalid.set(this.form.invalid);
    if (this.form.invalid) return this.showFirstError();

    const template = this.template()!;
    if (!(await this.apply()!.apply(template.id, template.language, template.versionId, toContent(this.form)))) return;
    this.isApplied = true;
    await this.router.navigateByUrl('/');
  }

  /** Asks before unsaved changes are lost. */
  async canLeave(): Promise<boolean> {
    return !this.hasUnsavedChanges() || (await this.leaveDialog().ask());
  }

  protected warnBeforeUnload(event: BeforeUnloadEvent): void {
    if (this.hasUnsavedChanges()) event.preventDefault();
  }

  private hasUnsavedChanges(): boolean {
    // Once logged out there is nothing left to save to.
    return !this.isApplied && this.auth.isLoggedIn() && !!this.template() && this.form.dirty;
  }

  /** Only the chosen goal is on the page, so open the one with the problem first. */
  private showFirstError(): void {
    const { title, subtitle, quote, quoteSource, goals } = this.form.controls;
    if ([title, subtitle, quote, quoteSource].every((control) => control.valid)) {
      const current = goals.at(this.goal());
      if (current.valid) this.goal.set(goals.controls.findIndex((goal) => goal.invalid));
    }
    this.focus('[aria-invalid="true"]');
  }

  private focus(selector: string): void {
    afterNextRender(() => this.element.querySelector<HTMLElement>(selector)?.focus(), { injector: this.injector });
  }

  private deleteUnusedPhotos(): void {
    const used = this.isApplied ? this.form.getRawValue().goals.map((goal) => goal.photoId) : [];
    for (const id of this.uploads) {
      // Best effort: an unused private photo does no harm.
      if (!used.includes(id)) this.photos.delete(id).catch(() => {});
    }
  }
}
