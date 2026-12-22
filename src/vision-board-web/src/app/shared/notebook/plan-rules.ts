import { YearMonth } from '../../core/time/user-clock';
import { StageContent } from '../../models/board';

export interface FocusStage {
  index: number;
  isCurrent: boolean;
}

/** The stage to highlight: the one in progress, otherwise the next one. */
export function focusStage(stages: StageContent[], year: number, now: YearMonth): FocusStage | null {
  if (year < now.year) return null;
  const month = year > now.year ? 0 : now.month;
  const index = stages.findIndex((stage) => !stage.isCompleted && stage.endMonth >= month);
  return index < 0 ? null : { index, isCurrent: stages[index].startMonth <= month };
}
