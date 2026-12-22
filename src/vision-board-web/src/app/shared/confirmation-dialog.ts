import { Component, ElementRef, inject, input, viewChild } from '@angular/core';
import { I18nService } from '../i18n/i18n.service';

let dialogCount = 0;

/** A yes/no question. The native dialog keeps focus inside, closes on Escape and returns focus after. */
@Component({
  selector: 'app-confirmation-dialog',
  template: `
    <dialog #dialog [attr.aria-labelledby]="id + '-title'" [attr.aria-describedby]="id + '-message'" (close)="finish()">
      <h2 [id]="id + '-title'">{{ heading() }}</h2>
      <p [id]="id + '-message'">{{ message() }}</p>
      <div class="actions">
        <button class="secondary" type="button" autofocus (click)="dialog.close()">
          {{ cancelLabel() ?? t().cancel }}
        </button>
        <button class="primary" type="button" (click)="dialog.close('yes')">{{ confirmLabel() }}</button>
      </div>
    </dialog>
  `,
  styles: `
    :host {
      display: contents;
    }
    dialog {
      max-inline-size: min(28rem, calc(100vw - 2rem));
      padding: 1.5rem;
      border: 1px solid var(--outline-variant);
      border-radius: 20px;
      background: var(--surface);
      color: var(--on-surface);
      box-shadow: var(--notebook-shadow);
    }
    dialog::backdrop {
      background: rgb(32 26 24 / 45%);
    }
    p {
      margin-block: 0.75rem 1.5rem;
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      justify-content: flex-end;
      gap: 0.5rem;
    }
  `,
})
export class ConfirmationDialog {
  readonly heading = input.required<string>();
  readonly message = input.required<string>();
  readonly confirmLabel = input.required<string>();
  readonly cancelLabel = input<string>();

  /** Unique, because a page can hold several dialogs. */
  protected readonly id = `dialog-${++dialogCount}`;
  protected readonly t = inject(I18nService).t;
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  private answer: ((confirmed: boolean) => void) | null = null;

  /** Resolves to true only when the user confirms. */
  ask(): Promise<boolean> {
    this.answer?.(false);
    const dialog = this.dialog().nativeElement;
    dialog.returnValue = '';
    if (!dialog.open) dialog.showModal();
    return new Promise((resolve) => (this.answer = resolve));
  }

  protected finish(): void {
    this.answer?.(this.dialog().nativeElement.returnValue === 'yes');
    this.answer = null;
  }
}
