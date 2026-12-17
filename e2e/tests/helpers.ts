import { expect, Page } from "@playwright/test";
import fs from "fs";
import path from "path";
import { MAIL_DIR, ADMIN_EMAIL, ADMIN_PASSWORD } from "../playwright.config";

export type Mail = { file: string; to: string; subject: string; body: string };

// Emails are written as .eml files by the app's pickup mode
export function readMails(since = 0): Mail[] {
  if (!fs.existsSync(MAIL_DIR)) return [];
  return fs.readdirSync(MAIL_DIR)
    .filter((f) => f.endsWith(".eml"))
    .map((f) => path.join(MAIL_DIR, f))
    .filter((f) => fs.statSync(f).mtimeMs >= since)
    .map((file) => {
      const raw = fs.readFileSync(file, "utf8");
      const header = (name: string) => decodeHeader((raw.match(new RegExp(`^${name}: (.*(?:\r?\n[ \t].*)*)`, "mi"))?.[1] ?? "").replace(/\r?\n[ \t]/g, " "));
      return { file, to: header("To"), subject: header("Subject"), body: raw };
    });
}

// RFC 2047 encoded words (=?utf-8?b?...?=) used for Arabic subjects
function decodeHeader(v: string): string {
  return v.replace(/=\?utf-8\?([bq])\?([^?]*)\?=\s*/gi, (_, enc, text) =>
    enc.toLowerCase() === "b"
      ? Buffer.from(text, "base64").toString("utf8")
      : decodeURIComponent(text.replace(/_/g, " ").replace(/=([0-9a-f]{2})/gi, "%$1"))).trim();
}

export async function waitForMail(predicate: (m: Mail) => boolean, since: number): Promise<Mail> {
  let found: Mail | undefined;
  await expect.poll(() => { found = readMails(since).find(predicate); return !!found; }, { timeout: 10_000 }).toBe(true);
  return found!;
}

export const unique = () => `${Date.now().toString(36)}${Math.floor(Math.random() * 1e4)}`;

export async function cartCount(page: Page) {
  return parseInt((await page.locator("[data-cart-count]").textContent()) ?? "0", 10);
}

export async function addFromProductPage(page: Page, slug: string, qty = 1) {
  await page.goto(`/p/${slug}`);
  await page.locator("#qty").fill(String(qty));
  const before = await cartCount(page);
  await page.locator("[data-add-main]").click();
  await expect(page.locator("[data-cart-count]")).toHaveText(String(before + qty));
}

export async function fillCheckout(page: Page, email: string, name = "E2E Tester") {
  await page.getByLabel("Full name").fill(name);
  await page.getByLabel("Mobile number").fill("01012345678");
  await page.getByLabel("Email", { exact: true }).fill(email);
  await page.getByLabel("City").fill("Giza");
  await page.getByLabel("Street address").fill("12 Tahrir St");
}

export async function placeGuestOrder(page: Page, email: string, slug = "arduino-nano-v3-ch340", qty = 2) {
  await addFromProductPage(page, slug, qty);
  await page.goto("/Checkout");
  await fillCheckout(page, email);
  await page.locator("[data-place-order]").click();
  await expect(page).toHaveURL(/\/Checkout\/Success/);
  return (await page.locator("[data-order-number]").textContent())!.trim();
}

export async function loginAsAdmin(page: Page) {
  await page.goto("/Account/Login");
  await page.getByLabel("Email").fill(ADMIN_EMAIL);
  await page.getByLabel("Password").fill(ADMIN_PASSWORD);
  await page.getByRole("button", { name: "Sign in" }).click();
  await expect(page).toHaveURL(/\/Admin/);
}
