import { defineConfig, devices } from "@playwright/test";
import path from "path";

export const BASE_URL = process.env.E2E_BASE_URL ?? "http://localhost:5199";
export const MAIL_DIR = path.resolve(__dirname, ".mail");
export const ADMIN_EMAIL = process.env.E2E_ADMIN_EMAIL ?? "admin@hardwarehub.com";
export const ADMIN_PASSWORD = process.env.E2E_ADMIN_PASSWORD ?? "E2e-Admin!2026";
const DB = process.env.E2E_DB ?? "Server=SHAMY\SQLEXPRESS;Database=HardwareHub_E2E;Integrated Security=True;TrustServerCertificate=True;";

export default defineConfig({
  testDir: "./tests",
  timeout: 45_000,
  expect: { timeout: 8_000 },
  fullyParallel: false,
  workers: 1,
  retries: 0,
  reporter: [["list"], ["html", { open: "never" }]],
  use: {
    baseURL: BASE_URL,
    trace: "retain-on-failure",
    screenshot: "only-on-failure",
  },
  projects: [
    { name: "desktop", use: { ...devices["Desktop Chrome"] } },
    { name: "mobile", use: { ...devices["Pixel 7"] }, testMatch: /responsive\.spec\.ts/ },
  ],
  webServer: {
    command: `dotnet run --project ../HardwareHub/HardwareHub.csproj --no-launch-profile --urls ${BASE_URL}`,
    url: BASE_URL,
    timeout: 180_000,
    reuseExistingServer: !process.env.CI,
    env: {
      ASPNETCORE_ENVIRONMENT: "Development",
      ConnectionStrings__conString: DB,
      Email__PickupDirectory: MAIL_DIR,
      Seed__AdminEmail: ADMIN_EMAIL,
      Seed__AdminPassword: ADMIN_PASSWORD,
    },
  },
});
