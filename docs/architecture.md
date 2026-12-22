# Architecture

## Request path

The browser talks to one origin. In development, the Angular dev server forwards `/api` to the API.
Controllers translate HTTP; services hold the logic; EF Core reaches SQL Server.

## Sessions

- ASP.NET Core Identity issues an HttpOnly, SameSite=Lax cookie. It is `Secure` everywhere except
  development. JavaScript never sees a credential.
- `SessionCookieEvents` re-reads the user on **every** authenticated request. Disabling a user or
  changing their security stamp ends their sessions immediately, at the cost of one query per request.
- Every endpoint requires login unless marked `[AllowAnonymous]`.

## Antiforgery

Every unsafe request needs an `X-XSRF-TOKEN` header. `GET /api/auth/antiforgery` sets the matching
`XSRF-TOKEN` cookie, and Angular copies it to the header. Tokens are bound to the identity, so
`AuthService` fetches a new one after login.

## Account enumeration

Login gives one response for unknown, wrong password, locked and disabled accounts, and does
comparable hashing work for each. Registration must reject duplicates, so it can still reveal that an
email *or* username is in use. The message does not say which, and attempts are rate limited.
Closing this fully requires email confirmation.

## Ownership

The user id always comes from the session. Every query for a board, goal, stage, task, completion or photo
includes the owner, and a miss returns 404, so another user's id looks the same as one that does not exist.
Ids inside request bodies (photos, reorder lists) are checked too.

## Errors

Services throw `ApiException`, which `ApiExceptionHandler` turns into `application/problem+json` with a stable
`code` for clients to translate. Any other exception becomes a 500 without details.

## Photos

1. Reject by size, then by file signature. The client's file name and type are ignored.
2. Read the dimensions and reject oversized images before decoding.
3. Decode, apply the camera's rotation, shrink, and re-encode as WebP. Metadata such as GPS is lost.
4. Store under a random name outside `wwwroot`. `GET /api/photos/{id}` checks the owner on every request.

Image work uses SkiaSharp (MIT licence).

## Applying templates

Applying copies template content into ordinary board rows inside one database transaction, which also locks the
user's board for that year so that simultaneous requests take turns. The result has no link back to the template. See [templates](templates.md).

## Before production

- Configure forwarded headers if a reverse proxy is used; otherwise rate limiting sees the proxy's IP
  as every client and HTTPS detection fails.
- Persist Data Protection keys, or restarts and extra instances will end sessions.
- Rate-limit counters are per process.
- On Linux, add the `SkiaSharp.NativeAssets.Linux.NoDependencies` package.
- Back up the photo folder together with the database.
