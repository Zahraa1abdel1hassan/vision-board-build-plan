# Templates

## Versions

All content belongs to a `TemplateVersion`. A draft can be edited; a published version never changes. Editing a
published template starts a new draft, and publishing it makes it the one users see. Existing boards are
independent copies, so they never change. A user who previewed an older published version can still apply it.

`TemplateAuthoringService` implements this. Its admin screens arrive in Phase 6.

## Built-in templates

They are JSON files in `src/VisionBoard.Api/Data/Templates`, added when migrations are applied. A template whose
`key` already exists is skipped, so editing a file does not affect databases that already have it.

To add one, create a file with a new `key`, use a category from `_categories.json` and an `imageKey` with a
matching file in `src/vision-board-web/public/images`, then run `dotnet test -c Release`. The tests check that:

- Arabic and English are both complete.
- Months and recurrence are valid, and stages run in order up to the target month.
- Numeric targets equal what the planned tasks add up to.
- The template applies successfully.
