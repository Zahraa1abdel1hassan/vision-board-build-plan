import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Board } from '../models/board';
import { ApplyTemplateRequest, TemplateCategory, TemplatePreview, TemplateSummary } from '../models/template';
import { Language } from '../models/user';

@Injectable({ providedIn: 'root' })
export class TemplateService {
  private readonly http = inject(HttpClient);

  list(language: Language, search: string): Observable<TemplateSummary[]> {
    return this.http.get<TemplateSummary[]>('/api/templates', {
      params: search ? { language, search } : { language },
    });
  }

  categories(language: Language): Observable<TemplateCategory[]> {
    return this.http.get<TemplateCategory[]>('/api/templates/categories', { params: { language } });
  }

  preview(id: string, language: Language): Observable<TemplatePreview> {
    return this.http.get<TemplatePreview>(`/api/templates/${id}`, { params: { language } });
  }

  apply(id: string, request: ApplyTemplateRequest): Observable<Board> {
    return this.http.post<Board>(`/api/templates/${id}/apply`, request);
  }
}
