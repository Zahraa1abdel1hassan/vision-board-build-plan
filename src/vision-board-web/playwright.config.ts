import { defineConfig, devices } from '@playwright/test';

// Separate ports and database, so tests never touch a running dev session or its data.
const apiUrl = 'http://localhost:5214';
const webUrl = 'http://localhost:4310';

/** The API runs "on" 15 January 2027, when the tasks of the first stages are due. */
const offsetDays = Math.round((Date.UTC(2027, 0, 15) - new Date().setUTCHours(0, 0, 0, 0)) / 86_400_000);

process.env['ConnectionStrings__Default'] =
  'Server=(localdb)\\MSSQLLocalDB;Database=VisionBoard_E2E;Integrated Security=true;TrustServerCertificate=true';

export default defineConfig({
  testDir: './e2e',
  globalSetup: './e2e/prepare-database.ts',
  reporter: 'list',
  // More browsers at once starve the API of processor time and make requests take many seconds.
  workers: 2,
  // The first request after the API starts can take several seconds while .NET compiles code.
  expect: { timeout: 20_000 },
  timeout: 60_000,
  // Uses the installed Chrome (with a clean temporary profile) instead of downloading a browser.
  use: { baseURL: webUrl, actionTimeout: 20_000, channel: 'chrome', locale: 'ar-LB', trace: 'retain-on-failure' },
  projects: [
    { name: 'desktop', use: { ...devices['Desktop Chrome'] } },
    { name: 'mobile', use: { ...devices['Pixel 7'] } },
  ],
  webServer: [
    {
      command: 'dotnet run -c Release --no-build --no-launch-profile --project ../VisionBoard.Api',
      url: `${apiUrl}/api/auth/antiforgery`,
      env: {
        ASPNETCORE_ENVIRONMENT: 'Development',
        ASPNETCORE_URLS: apiUrl,
        Photos__StoragePath: '%TEMP%/VisionBoard_E2E_photos',
        // Every test logs in from one address. The API tests cover the real limit.
        Auth__AttemptsPerMinute: '100',
        Clock__OffsetDays: String(offsetDays),
      },
      timeout: 60_000,
    },
    {
      command: 'npx ng serve --port 4310',
      url: webUrl,
      env: { API_URL: apiUrl },
      timeout: 120_000,
    },
  ],
});
