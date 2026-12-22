import { BoardContent } from './board';
import { Language } from './user';

export interface TemplateCategory {
  key: string;
  name: string;
}

export interface TemplateSummary {
  id: string;
  categoryKey: string;
  categoryName: string;
  imageKey: string;
  isFeatured: boolean;
  name: string;
  summary: string;
  languages: Language[];
  goalCount: number;
  stageCount: number;
  taskCount: number;
}

export interface TemplatePreview {
  id: string;
  versionId: string;
  language: Language;
  name: string;
  summary: string;
  content: BoardContent;
}

export interface ApplyTemplateRequest {
  versionId: string;
  year: number;
  language: Language;
  /** The customized content; the template's own is used when omitted. */
  content?: BoardContent;
  replaceExisting: boolean;
}
