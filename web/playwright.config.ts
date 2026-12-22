import { defineConfig, devices } from '@playwright/test'

/** Set E2E_BASE_URL to test a running deployment. Otherwise the app is started from source. */
const deployment = process.env.E2E_BASE_URL
const api = '--project ../src/TaskFlow.Api'

export default defineConfig({
  testDir: 'e2e',
  forbidOnly: !!process.env.CI,
  reporter: process.env.CI ? [['list'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: deployment ?? 'http://localhost:5173',
    ignoreHTTPSErrors: !!process.env.E2E_ALLOW_SELF_SIGNED,
    trace: 'retain-on-failure',
  },
  projects: [{ name: 'chromium', use: devices['Desktop Chrome'] }],
  webServer: deployment
    ? undefined
    : [
        {
          command: `dotnet run ${api} -- migrate && dotnet run --no-build ${api}`,
          url: 'http://localhost:5080/health/ready',
          env: { RateLimiting__Auth__PermitLimit: '1000' },
          reuseExistingServer: !process.env.CI,
          timeout: 120_000,
        },
        { command: 'npm run dev', url: 'http://localhost:5173', reuseExistingServer: !process.env.CI },
      ],
})
