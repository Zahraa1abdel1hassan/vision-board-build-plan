import { signal } from '@angular/core';
import { AbstractControl, FormArray } from '@angular/forms';

/** Removes list items from a form and can put the last one back. */
export class Removals {
  /** The title of the last removed item, while it can still be restored. */
  readonly last = signal<string | null>(null);
  private restore: (() => void) | null = null;

  remove<T extends AbstractControl>(list: FormArray<T>, index: number): void {
    const item = list.controls[index] as T;
    list.removeAt(index);
    list.markAsDirty();
    this.restore = () => list.insert(Math.min(index, list.length), item);
    this.last.set(item.value.title || '—');
  }

  undo(): void {
    this.restore?.();
    this.restore = null;
    this.last.set(null);
  }
}
