import { defineConfig, devices } from '@playwright/test'

/**
 * Playwright journeys (S1-9c): the built host, the SPA it serves and the devcontainer or CI Keycloak, through the real
 * OIDC redirects. Run with make test-e2e, which migrates a database and starts the host first (scripts/e2e.sh).
 */
export default defineConfig({
  testDir: './e2e',
  testMatch: '**/*.e2e.ts',
  fullyParallel: false,
  forbidOnly: !!process.env.CI,
  retries: 0, // a flaky journey is a bug (CLAUDE.md): no retry-until-green
  reporter: process.env.CI ? [['list'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: process.env.CRM_E2E_BASE_URL ?? 'https://localhost:5001',
    // The host uses the ASP.NET Core development certificate, which the browser does not trust.
    ignoreHTTPSErrors: true,
    trace: 'off',
  },
  projects: [
    {
      name: 'chromium',
      use: {
        ...devices['Desktop Chrome'],
        // A preinstalled Chromium, where the matching Playwright browser is not installed.
        launchOptions: { executablePath: process.env.CRM_E2E_CHROMIUM || undefined },
      },
    },
  ],
})
