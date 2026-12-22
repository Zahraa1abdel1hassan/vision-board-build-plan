# Tasks and progress

The rules are in `Services/Schedule.cs` and `Services/ProgressCalculator.cs`, with tests in `ScheduleTests.cs`.
All dates are the user's local dates, worked out by the server from the account's time zone and week start.

## When a task is due

A task is due today when all of these hold:

- the board is active and is for the current year;
- the current month is inside the task's stage;
- nothing is archived, the task is not paused, and the stage is not marked complete;
- the task has fewer completions in the current period than its quota.

| Repeats | Period | Quota |
|---|---|---|
| Once | the whole stage | 1 |
| Weekly | week, from the user's first day of the week | times per week |
| Monthly | calendar month | times per month |

- Missed periods are not carried over.
- A repeating task stays on the list until its quota is met. Tasks already done once today come last.
- Seven times a week is shown as "daily" and can be completed once a day.
- A week cut short by the start or end of the stage asks for at most one completion per remaining day.
  Otherwise nobody could complete every planned day.
- `POST /api/tasks/{id}/completions` enforces the same rules. It locks the task, so simultaneous requests cannot
  pass the quota. Clients send `doneBefore`, the count they showed; a mismatch means a repeat or an outdated page.

## Goal progress

**Numeric goals:** the sum of recorded amounts divided by the target. A completion without an amount adds nothing.

**Other goals:** completions divided by planned completions. Planned means everything done plus what is still
missing from every period of every stage.

| Case | Treatment |
|---|---|
| Future stages | Planned from the start, so progress never drops when a stage begins |
| Missed periods | Stay planned, so they lower the percentage |
| Archived or paused tasks, archived stages, stages marked complete | What was done counts; the rest is no longer planned |
| Completions outside the current plan, after a change of dates or quota | Count as both done and planned |
| Archived goals | Not shown on the notebook; their history stays in the Log |
| Inactive boards | Nothing is due; progress and history stay |

The ratio never passes 100%, and the app rounds down so that 100% always means finished.

## History

Each completion stores the task's title and duration at that moment. Editing or archiving a task later does not
change the Log. The goal's title is the current one.

## Trying it before 2027

`Clock:OffsetDays` moves the server's date and works only in development. The web app follows the server's date.
The `preview-2027` launch profile uses it together with a separate database, `VisionBoard_Preview`.
