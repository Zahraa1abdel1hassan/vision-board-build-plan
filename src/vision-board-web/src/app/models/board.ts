export type Frequency = 'Once' | 'Weekly' | 'Monthly';

// The content of a board. Saved boards and template previews share this shape.

export interface TaskContent {
  title: string;
  description: string | null;
  durationMinutes: number;
  frequency: Frequency;
  timesPerPeriod: number;
  amount: number | null;
  isActive: boolean;
}

export interface StageContent {
  title: string;
  description: string | null;
  /** 1 to 12. */
  startMonth: number;
  endMonth: number;
  expectedOutcome: string | null;
  cumulativeTarget: number | null;
  isCompleted: boolean;
  tasks: TaskContent[];
}

/** Amounts for numeric goals, otherwise numbers of completions. */
export interface GoalProgress {
  done: number;
  total: number;
  /** 0 to 1. */
  ratio: number;
}

export interface GoalContent {
  title: string;
  description: string | null;
  targetMonth: number;
  numericTarget: number | null;
  unit: string | null;
  /** The user's own photo. It takes precedence over `imageKey`. */
  photoId: string | null;
  /** A picture bundled with the app. */
  imageKey: string | null;
  /** Only saved goals have progress; templates do not. */
  progress?: GoalProgress | null;
  stages: StageContent[];
}

export interface BoardContent {
  title: string;
  subtitle: string | null;
  quote: string | null;
  quoteSource: string | null;
  goals: GoalContent[];
}

export interface BoardSummary {
  id: string;
  year: number;
  isActive: boolean;
}

export interface Board extends BoardContent, BoardSummary {
  serverTimeUtc: string;
  goals: (GoalContent & { id: string })[];
}
