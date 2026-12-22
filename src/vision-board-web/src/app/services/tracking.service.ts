import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, of, throwError } from 'rxjs';
import { Completion, DailyNote, DueTask, Today } from '../models/tracking';

@Injectable({ providedIn: 'root' })
export class TrackingService {
  private readonly http = inject(HttpClient);

  today(boardId: string): Observable<Today> {
    return this.http.get<Today>(`/api/boards/${boardId}/today`);
  }

  /** `doneBefore` lets the server refuse repeats: double clicks, retries and outdated pages. */
  complete(task: DueTask): Observable<Completion> {
    return this.http.post<Completion>(`/api/tasks/${task.taskId}/completions`, { doneBefore: task.done });
  }

  /** Succeeds when the completion is already gone. */
  undo(completionId: string): Observable<unknown> {
    return this.http.delete(`/api/completions/${completionId}`).pipe(
      catchError((error: HttpErrorResponse) => (error.status === 404 ? of(null) : throwError(() => error))),
    );
  }

  /** Newest first. */
  completions(boardId: string): Observable<Completion[]> {
    return this.http.get<Completion[]>(`/api/boards/${boardId}/completions`);
  }

  /** Replaces both fields. */
  update(completionId: string, change: { amount: number | null; note: string }): Observable<Completion> {
    return this.http.put<Completion>(`/api/completions/${completionId}`, change);
  }

  notes(boardId: string): Observable<DailyNote[]> {
    return this.http.get<DailyNote[]>(`/api/boards/${boardId}/notes`);
  }

  /** Empty text removes the note. */
  saveNote(boardId: string, date: string, text: string): Observable<unknown> {
    return this.http.put(`/api/boards/${boardId}/notes/${date}`, { text });
  }
}
