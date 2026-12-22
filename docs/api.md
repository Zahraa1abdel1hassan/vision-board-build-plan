# API

In development, the OpenAPI document is at `http://localhost:5114/openapi/v1.json`.

| Endpoint | Login | Success | Failures |
|---|---|---|---|
| `GET /api/auth/antiforgery` | No | 204, sets `XSRF-TOKEN` | |
| `POST /api/auth/register` | No | 201, user | 400 invalid, 409 duplicate, 429 |
| `POST /api/auth/login` | No | 200, user, sets session cookie | 400, 401, 429 |
| `POST /api/auth/logout` | Yes | 204 | 400 bad antiforgery token, 401 |
| `GET /api/auth/me` | Yes | 200, user | 401 |
| `PUT /api/auth/me/language` | Yes | 204, saves `language` (`ar` or `en`) | 400, 401 |

Register: `email`, `displayName`, `password`, `preferredLanguage` (`ar` or `en`), and optionally `username`
and `timeZone` (IANA id). Login: `identifier` (email or username), `password`, `rememberMe`.

Every `POST`, `PUT` and `DELETE` needs the `X-XSRF-TOKEN` header. Errors use `application/problem+json`;
rule violations also carry a `code`. Everything below requires login and returns 404 for other users' ids.

## Boards and plans

| Endpoint | Purpose |
|---|---|
| `GET /api/boards` | List boards, newest year first |
| `POST /api/boards` | Create an empty board; 409 if the year is taken |
| `GET /api/boards/{id}?includeArchived=` | Board with goals, stages and tasks |
| `PUT /api/boards/{id}` | Update; `isActive: true` restores a deactivated board |
| `DELETE /api/boards/{id}` | Deactivate; nothing is erased |
| `POST /api/boards/{id}/goals` · `/api/goals/{id}/stages` · `/api/stages/{id}/tasks` | Add an item |
| `PUT /api/goals/{id}` · `/api/stages/{id}` · `/api/tasks/{id}` | Replace an item's fields |
| `DELETE` on the same paths | Archive |
| `POST` on the same paths + `/restore` | Undo archiving |
| `PUT /api/boards/{id}/goals/order` · `/api/goals/{id}/stages/order` · `/api/stages/{id}/tasks/order` | Reorder; `ids` must list every current item once |

`PUT` replaces every field, so send the whole item. `frequency` is `Once`, `Weekly` or `Monthly`.

A goal inside a board response has `progress` (`done`, `total`, `ratio`). `serverTimeUtc` is the server's time.

## Today, completions and notes

| Endpoint | Purpose |
|---|---|
| `GET /api/boards/{id}/today` | The user's local date, tasks still due, and what was completed today |
| `GET /api/boards/{id}/completions?from=&to=` | History by the user's local date |
| `POST /api/tasks/{id}/completions` | Complete; the amount defaults to the task's. 409 `task_not_active`, `quota_reached` or `out_of_date` |
| `PUT /api/completions/{id}` | Replace the amount and note; an amount left out is cleared |
| `DELETE /api/completions/{id}` | Undo |
| `GET /api/boards/{id}/notes` | Daily notes, newest first |
| `PUT /api/boards/{id}/notes/{date}` | Replace the note of a day; empty `text` removes it; 400 for future dates |

The rules are in [progress](progress.md).

## Photos

| Endpoint | Purpose |
|---|---|
| `GET /api/photos` | List my photos |
| `POST /api/photos` | Upload as multipart field `file`; 413 too large, 415 wrong type, 400 damaged |
| `GET /api/photos/{id}` | The image |
| `DELETE /api/photos/{id}` | Delete, and clear it from goals |

## Templates

| Endpoint | Purpose |
|---|---|
| `GET /api/templates?language=&search=&category=&featured=` | Gallery |
| `GET /api/templates/categories?language=` | Categories |
| `GET /api/templates/{id}?language=` | Full preview; changes nothing |
| `POST /api/templates/{id}/apply` | Create a board |

Apply takes `versionId` (from the preview), `year`, `language`, optional customized `content` in the shape the
preview returned, and `replaceExisting`. Without `replaceExisting: true`, an existing board for that year gives
409. With it, the old goals are archived and the template's goals are added to the same board.
