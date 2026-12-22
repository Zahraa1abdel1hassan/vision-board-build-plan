import { Component, computed, input } from '@angular/core';

/** The user's photo, else the bundled picture, else plain paper. Decorative: name the goal nearby. */
@Component({
  selector: 'app-goal-picture',
  template: `
    @if (src(); as src) {
      <img [src]="src" alt="" />
    }
  `,
  styles: `
    :host {
      display: block;
      overflow: hidden;
      background: var(--tertiary-container);
    }
    img {
      display: block;
      inline-size: 100%;
      block-size: 100%;
      object-fit: cover;
    }
  `,
})
export class GoalPicture {
  readonly photoId = input<string | null>(null);
  readonly imageKey = input<string | null>(null);
  protected readonly src = computed(() => {
    if (this.photoId()) return `/api/photos/${this.photoId()}`;
    return this.imageKey() ? `images/${this.imageKey()}.webp` : null;
  });
}
