# رؤيتي لعام ٢٠٢٧ · My Vision for 2027

A bilingual (Arabic/English) interactive vision board and goal-tracking notebook.

**Status: Phase 4 (tasks and progress).** Users can start from ten bilingual templates, complete and undo
today's tasks, follow the progress of their goals and keep a log with notes, in Arabic or English on any screen
size. Editing an existing notebook arrives in Phase 5.

| Part | Technology |
|---|---|
| `src/VisionBoard.Api` | ASP.NET Core 10, EF Core 10, Identity, SQL Server |
| `src/vision-board-web` | Angular 21 (standalone, signals), SCSS |
| `tests/VisionBoard.Tests` | xUnit unit tests |
| `tests/VisionBoard.Api.Tests` | xUnit integration tests on LocalDB |
| `src/vision-board-web/e2e` | Playwright tests |

## Requirements

- .NET SDK 10
- Node.js 24, pinned by `.node-version`. With fnm, run this in **every** new terminal before any `npm` command:

  ```powershell
  fnm env --shell powershell | Out-String | Invoke-Expression; fnm use 24
  ```

- SQL Server LocalDB, instance `MSSQLLocalDB`

## First-time setup

From this folder:

```powershell
dotnet tool restore
dotnet build
dotnet ef database update --project src/VisionBoard.Api
cd src/vision-board-web
npm ci
```

## Run

Use two terminals, both starting in this folder:

```powershell
dotnet run --project src/VisionBoard.Api      # API on http://localhost:5114
```

```powershell
cd src/vision-board-web
npm start                                     # open http://localhost:4300
```

Always open the Angular address. It forwards `/api` to the API, so the browser sees a single origin.

### Try January 2027 now

Tasks of a 2027 notebook are not due before 2027. To try them, stop the API and start it with a shifted date and
its own database, so that your real notebook is untouched:

```powershell
dotnet ef database update --project src/VisionBoard.Api --connection "Server=(localdb)\MSSQLLocalDB;Database=VisionBoard_Preview;Integrated Security=true;TrustServerCertificate=true"
dotnet run --project src/VisionBoard.Api --launch-profile preview-2027
```

Create a new account there; accounts from the normal database do not exist in it.

## Test

```powershell
dotnet test -c Release                        # unit and integration tests
cd src/vision-board-web
npm test -- --watch=false                     # Angular tests
npm run e2e                                   # browser tests in installed Chrome; run "dotnet build -c Release" first
```

Integration tests create and drop their own `VisionBoard_Test_*` databases. Browser tests recreate
`VisionBoard_E2E`. Neither touches `VisionBoard_Dev`. Tests use the Release build so that they also work
while the API is running from the Debug build.

## Migrations

Applying migrations also adds any missing built-in template. It never changes existing ones.

```powershell
dotnet ef migrations add <Name> --project src/VisionBoard.Api
dotnet ef database update --project src/VisionBoard.Api
```

## Configuration

| Key | Meaning | Default |
|---|---|---|
| `ConnectionStrings:Default` | SQL Server connection | `VisionBoard_Dev` in development; required elsewhere |
| `Auth:SessionDays` | Sliding session length | 7 |
| `Auth:AttemptsPerMinute` | Login and registration attempts per IP | 10 |
| `Clock:OffsetDays` | Moves the server's date; ignored outside development | 0 |
| `Photos:StoragePath` | Private photo folder, outside `wwwroot` | `%LOCALAPPDATA%/VisionBoard/photos` in development; required elsewhere |
| `Photos:MaxUploadMegabytes` | Largest upload | 5 |
| `Photos:MaxMegapixels` | Largest image accepted for decoding | 50 |
| `Photos:MaxStoredDimension` | Longest side after resizing, in pixels | 2000 |
| `Photos:MaxPhotosPerUser` | Photos per account | 300 |

Outside development, supply the connection string through the environment
(`ConnectionStrings__Default`) or a secret store. Never commit it.

See [architecture](docs/architecture.md), [web app](docs/web-app.md), [database](docs/database.md), [API](docs/api.md),
[tasks and progress](docs/progress.md) and
[templates](docs/templates.md).
