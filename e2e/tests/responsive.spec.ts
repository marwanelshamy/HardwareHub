import { test, expect } from "@playwright/test";

test.describe("Phone layout", () => {
  test("no horizontal scroll on key pages", async ({ page }) => {
    for (const url of ["/", "/Products", "/p/arduino-uno-r3", "/Cart", "/Orders/Track"]) {
      await page.goto(url);
      const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
      expect(overflow, url).toBeLessThanOrEqual(1);
    }
  });

  test("filters open from a button on small screens", async ({ page }) => {
    await page.goto("/Products");
    await expect(page.locator("#filters")).toBeHidden();
    await page.locator("[data-filter-toggle]").click();
    await expect(page.locator("#filters")).toBeVisible();
  });

  test("tapping a part drawing powers it on", async ({ page }) => {
    await page.goto("/Products?category=displays");
    const card = page.locator(".part").first();
    await card.locator(".part-figure").tap();
    await expect(card).toHaveClass(/is-on/);
  });
});
