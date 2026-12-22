import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class PhotoService {
  private readonly http = inject(HttpClient);
  private readonly pending = signal(0);
  readonly isUploading = computed(() => this.pending() > 0);

  /** Stores a private photo and returns its id. */
  async upload(file: File): Promise<string> {
    const body = new FormData();
    body.append('file', file);
    this.pending.update((count) => count + 1);
    try {
      return (await firstValueFrom(this.http.post<{ id: string }>('/api/photos', body))).id;
    } finally {
      this.pending.update((count) => count - 1);
    }
  }

  async delete(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`/api/photos/${id}`));
  }
}
