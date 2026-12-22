import { Frequency } from './board';

/** Dates are the user's local dates, written as "2027-01-15". */

export interface DueTask {
  taskId: string;
  title: string;
  goalId: string;
  goalTitle: string;
  stageTitle: string;
  durationMinutes: number;
  frequency: Frequency;
  timesPerPeriod: number;
  amount: number | null;
  unit: string | null;
  /** Completions in the current week or month, and how many are wanted. */
  done: number;
  quota: number;
}

export interface Completion {
  id: string;
  taskTitle: string;
  goalId: string;
  goalTitle: string;
  unit: string | null;
  durationMinutes: number;
  completedAtUtc: string;
  userLocalDate: string;
  amount: number | null;
  note: string | null;
}

export interface Today {
  date: string;
  due: DueTask[];
  completed: Completion[];
}

export interface DailyNote {
  date: string;
  text: string;
}
