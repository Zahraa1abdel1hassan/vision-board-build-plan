import { BoardContent, GoalContent, StageContent } from './models/board';
import { User } from './models/user';

// Sample data for the specs.

export const user: User = {
  id: 'u1', email: 'a@example.com', username: 'a', displayName: 'A',
  preferredLanguage: 'en', timeZone: 'UTC', weekStart: 1,
};

export const stage = (change: Partial<StageContent> = {}): StageContent => ({
  title: 'Stage', description: null, startMonth: 1, endMonth: 3, expectedOutcome: 'Done', cumulativeTarget: null,
  isCompleted: false, tasks: [], ...change,
});

export const goal = (change: Partial<GoalContent> = {}): GoalContent => ({
  title: 'Goal', description: null, targetMonth: 10, numericTarget: null, unit: null, photoId: null,
  imageKey: 'books', stages: [stage()], ...change,
});

export const board = (change: Partial<BoardContent> = {}): BoardContent => ({
  title: 'Board', subtitle: null, quote: null, quoteSource: null, goals: [goal()], ...change,
});
