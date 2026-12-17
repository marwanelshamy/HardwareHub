import { test, expect } from "@playwright/test";

test.describe("Language and accessibility", () => {
  test("switching to Arabic flips the layout to RTL and back", async ({ page }) => {
    await page.goto("/Products");
    await page.locator(".lang-toggle").click();
    await expect(page.locator("html")).toHaveAttribute("dir", "rtl");
    await expect(page.locator("html")).toHaveAttribute("lang", "ar");
    await expect(page).toHaveURL(/\/Products/); // came back to the same page
    await expect(page.getByRole("heading", { level: 1 })).toHaveText("كل القطع");
    // prices keep Latin digits and the EGP sign in Arabic
    await expect(page.locator(".part .price").first()).toContainText("ج.م");
    await page.locator(".lang-toggle").click();
    await expect(page.locator("html")).toHaveAttribute("dir", "ltr");
  });

  test("the language switch refuses to redirect off-site", async ({ page }) => {
    await page.goto("/Culture/Set?lang=ar&returnUrl=https://evil.example.com");
    await expect(page).toHaveURL(/localhost/);
  });

  test("pages have one h1, a skip link, and labelled form fields", async ({ page }) => {
    for (const url of ["/", "/Products", "/p/raspberry-pi-pico", "/Cart", "/Account/Login", "/Orders/Track"]) {
      await page.goto(url);
      await expect(page.locator("h1"), url).toHaveCount(1);
      await expect(page.locator("a[href='#main']")).toHaveCount(1);
      const unlabelled = await page.locator("main input:not([type=hidden]):not([type=checkbox]), main select").evaluateAll((els) =>
        els.filter((e) => !e.getAttribute("aria-label") && !(e.id && document.querySelector(`label[for="${e.id}"]`))).length);
      expect(unlabelled, url).toBe(0);
    }
  });

  test("reduced motion shows the lit circuit without the animation", async ({ browser }) => {
    const ctx = await browser.newContext({ reducedMotion: "reduce" });
    const page = await ctx.newPage();
    await page.goto("/");
    await expect(page.locator(".schematic .pulse").first()).toBeHidden();
    await ctx.close();
  });
});
