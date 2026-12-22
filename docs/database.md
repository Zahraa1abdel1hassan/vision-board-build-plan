# Database

```
User ─┬─ Board ─┬─ Goal ── Stage ── Task ── Completion
      │         └─ DailyNote
      └─ Photo ····┘ (optional photo of a goal)

TemplateCategory ── Template ── TemplateVersion ─┬─ TemplateTranslation
                                                 └─ TemplateGoal ── TemplateStage ── TemplateTask
```

- **One board per user and year**, enforced by a unique index.
- **Archive, not delete.** Goals, stages and tasks have `IsArchived`; boards have `IsActive`. Completions stay.
  `Stage.IsArchived` is an addition to the original specification, for consistency.
- **Pictures.** `Goal.PhotoId` is the user's own photo. `Goal.ImageKey` names a picture bundled with the web app
  (`public/images/<key>.webp`), shown when there is no photo.
- **Dates.** `CompletedAtUtc` is the moment; `UserLocalDate` is the calendar day in the user's time zone,
  calculated by the server when the task is completed.
- **History.** `Completion.TaskTitle` and `DurationMinutes` are copies, so editing a task does not rewrite the Log.
- **One daily note per board and date**, enforced by a unique index.
- **Deleting an account** cascades to its boards and photo rows. The photo files must be deleted separately
  (Phase 6).
- **`Goal.PhotoId` does not cascade**, because SQL Server allows only one cascade path to a table. `PhotoService`
  clears it first.
- **Template text** has one column per language (`Title_Ar`, `Title_En`). Text about the template as a whole is in
  `TemplateTranslation`, one row per language.
- The C# class for tasks is `TaskItem`, to avoid a clash with .NET's `Task`; the table is `Tasks`.
