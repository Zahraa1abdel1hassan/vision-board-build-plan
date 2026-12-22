# Web app

## Pages

| Address | Page |
|---|---|
| `/` | Notebook: the cover, with the plan beside it on large screens |
| `/plan`, `/plan/{goalId}` | The plan of one goal |
| `/today` | Tasks due now, and what was completed today |
| `/log` | History by day, filtered by goal, with notes |
| `/edit` | Placeholder until Phase 5 |
| `/templates?lang=&q=&category=` | Gallery; `category=featured` shows featured templates |
| `/templates/{id}?lang=` | Preview; saves nothing |
| `/templates/{id}/customize?lang=` | Changes a private copy, then creates the notebook |
| `/login`, `/register` | Account forms |

A user without a notebook is sent to `/templates`. The app opens the newest active board. Templates are applied
to 2027, or to the current year once 2027 has passed.

## Structure

- `shared/notebook`: the notebook's building blocks. They accept `BoardContent`, which saved boards and template
  previews share, so a preview looks exactly like the resulting notebook.
- `features`: one folder per area, loaded on demand.
- `services/board.store.ts`: the open notebook. It is tied to the signed-in user and hidden from anyone else.
  Call `refresh()` after anything that changes progress.
- `core/time/user-clock.ts`: today's date. Use it instead of `new Date()`; it follows the server's clock and the
  account's time zone.
- `styles.scss`: design tokens from the Stitch export, plus buttons, chips and form fields.

Below 60rem one page is shown at a time with a bottom bar; from 60rem both pages and the spiral appear.

## Languages

- Interface text is in `i18n/ar.ts` and `en.ts`. A missing or extra key fails the build. Plurals are in `plurals.ts`.
- Use `I18nService` for every number, month and count, so Arabic gets Arabic digits and correct plurals.
- Wrap user text in `<bdi>` or give it `dir="auto"`. It is never translated.
- Use CSS logical properties. For user text in its own block, `text-align: var(--page-start)` lines it up with the page.
- Use `appNumber` instead of `type="number"`; it accepts Arabic and Latin digits.
