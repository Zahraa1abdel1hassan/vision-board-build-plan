import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, input, output, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { TranslationKey } from '../../../i18n/en';
import { I18nService } from '../../../i18n/i18n.service';
import { PhotoService } from '../../../services/photo.service';
import { GoalPicture } from '../../../shared/notebook/goal-picture';
import { Icon } from '../../../shared/icon';

/** The files in public/images. */
export const readyPictures = [
  'notebook', 'books', 'garden', 'desk', 'travel', 'journal', 'home', 'planner', 'studio', 'gratitude',
];
const MAX_BYTES = 5 * 1024 * 1024; // The server's default, checked early to save a pointless upload.

/** Chooses a goal's picture: the user's own photo or one that comes with the app. */
@Component({
  selector: 'app-picture-picker',
  imports: [GoalPicture, Icon, ReactiveFormsModule],
  template: `
    <fieldset>
      <legend>{{ t().picture }}</legend>
      <div class="own">
        <app-goal-picture [photoId]="photoId().value" [imageKey]="imageKey().value" />
        <div>
          <label class="secondary">
            <app-icon name="photo" />{{ photos.isUploading() ? t().uploading : t().uploadPhoto }}
            <input
              #file
              class="visually-hidden"
              type="file"
              accept="image/jpeg,image/png,image/webp"
              aria-describedby="photo-hint photo-error"
              [disabled]="photos.isUploading()"
              (change)="upload(file)"
            />
          </label>
          <p class="hint" id="photo-hint">{{ t().photoHint }}</p>
          <p class="error" id="photo-error" role="alert">{{ error() ? t()[error()!] : '' }}</p>
        </div>
      </div>
      <p class="hint">{{ t().readyPictures }}</p>
      <div class="ready">
        @for (key of pictures; track key) {
          <button
            type="button"
            [attr.aria-label]="i18n.text('pictureNumber', { n: i18n.number($index + 1) })"
            [attr.aria-pressed]="!photoId().value && imageKey().value === key"
            (click)="choose(null, key)"
          >
            <app-goal-picture [imageKey]="key" />
          </button>
        }
      </div>
    </fieldset>
  `,
  styles: `
    fieldset {
      display: grid;
      gap: 0.5rem;
      min-inline-size: 0;
      margin: 0;
      padding: 0;
      border: 0;
    }
    legend {
      padding: 0 0 0.25rem;
      font-size: 0.75rem;
      font-weight: 600;
    }
    .own {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 1rem;
    }
    .own app-goal-picture {
      inline-size: 8rem;
      aspect-ratio: 4 / 3;
      border: 1px solid var(--outline-variant);
      border-radius: 10px;
    }
    label {
      cursor: pointer;
    }
    label:focus-within {
      outline: 3px solid var(--primary);
      outline-offset: 2px;
    }
    .ready {
      display: grid;
      grid-template-columns: repeat(5, 1fr);
      gap: 0.5rem;
    }
    button {
      padding: 0;
      overflow: hidden;
      border: 1px solid var(--outline-variant);
      border-radius: 10px;
      background: none;
    }
    button[aria-pressed='true'] {
      outline: 3px solid var(--primary);
    }
    button:focus-visible {
      outline-offset: 4px;
    }
    button app-goal-picture {
      aspect-ratio: 1;
    }
  `,
})
export class PicturePicker {
  readonly photoId = input.required<FormControl<string | null>>();
  readonly imageKey = input.required<FormControl<string | null>>();
  /** Emits the id of every photo stored, so the page can delete the ones that end up unused. */
  readonly uploaded = output<string>();

  protected readonly photos = inject(PhotoService);
  protected readonly i18n = inject(I18nService);
  protected readonly t = this.i18n.t;
  protected readonly pictures = readyPictures;
  protected readonly error = signal<TranslationKey | null>(null);

  private isDestroyed = false;

  constructor() {
    inject(DestroyRef).onDestroy(() => (this.isDestroyed = true));
  }

  protected choose(photoId: string | null, imageKey: string | null): void {
    this.error.set(null);
    this.photoId().setValue(photoId);
    this.imageKey().setValue(imageKey);
    this.photoId().markAsDirty();
  }

  protected async upload(input: HTMLInputElement): Promise<void> {
    const file = input.files?.[0];
    input.value = ''; // so the same file can be chosen again after an error
    if (!file) return;
    if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type)) return this.error.set('photoType');
    if (file.size > MAX_BYTES) return this.error.set('photoTooLarge');

    // Another goal may be open by the time the upload ends, so remember which one asked.
    const photoId = this.photoId();
    this.error.set(null);
    try {
      const id = await this.photos.upload(file);
      if (this.isDestroyed) return void this.photos.delete(id).catch(() => {}); // the user has left the page
      this.uploaded.emit(id);
      photoId.setValue(id);
      photoId.markAsDirty();
    } catch (error) {
      const status = error instanceof HttpErrorResponse ? error.status : 0;
      this.error.set(status === 413 ? 'photoTooLarge' : status === 415 ? 'photoType' : 'photoFailed');
    }
  }
}
