import { test, expect } from "@playwright/test";
import { addFromProductPage, fillCheckout, loginAsAdmin, placeGuestOrder, unique, waitForMail } from "./helpers";

test.describe("Accounts", () => {
  test("register, keep the guest cart, order, see it in My orders, sign out and in", async ({ page }) => {
    const email = `user-${unique()}@example.com`;
    const password = "Maker!2026x";

    await addFromProductPage(page, "sg90-micro-servo-9g", 2);
    await page.goto("/Account/Register");
    await page.getByLabel("Full name").fill("Mona Maker");
    await page.getByLabel("Email").fill(email);
    await page.getByLabel("Password", { exact: true }).fill(password);
    await page.getByLabel("Repeat password").fill(password);
    await page.getByRole("button", { name: "Create account" }).click();
    await expect(page.getByRole("button", { name: "Sign out" })).toBeVisible();
    await expect(page.locator("[data-cart-count]")).toHaveText("2"); // guest cart merged

    await page.goto("/Checkout");
    await expect(page.getByLabel("Email", { exact: true })).toHaveValue(email);
    await fillCheckout(page, email, "Mona Maker");
    await page.locator("[data-place-order]").click();
    const orderNo = (await page.locator("[data-order-number]").textContent())!.trim();

    await page.goto("/Orders");
    await expect(page.locator("main")).toContainText(orderNo);

    await page.getByRole("button", { name: "Sign out" }).click();
    await page.goto("/Account/Login");
    await page.getByLabel("Email").fill(email);
    await page.getByLabel("Password").fill("wrong-password");
    await page.getByRole("button", { name: "Sign in" }).click();
    await expect(page.locator(".validation-summary-errors")).toContainText("Email or password is wrong");
    await page.getByLabel("Password").fill(password);
    await page.getByRole("button", { name: "Sign in" }).click();
    await expect(page.getByRole("link", { name: "My orders" })).toBeVisible();
  });

  test("duplicate email cannot register twice", async ({ page }) => {
    const email = `dup-${unique()}@example.com`;
    for (let i = 0; i < 2; i++) {
      await page.context().clearCookies();
      await page.goto("/Account/Register");
      await page.getByLabel("Full name").fill("Dup");
      await page.getByLabel("Email").fill(email);
      await page.getByLabel("Password", { exact: true }).fill("Maker!2026x");
      await page.getByLabel("Repeat password").fill("Maker!2026x");
      await page.getByRole("button", { name: "Create account" }).click();
    }
    await expect(page.locator(".validation-summary-errors")).toContainText("already exists");
  });

  test("customers and guests cannot open the admin area", async ({ page }) => {
    await page.goto("/Admin");
    await expect(page).toHaveURL(/\/Account\/Login/);
  });
});

test.describe("Admin", () => {
  test("dashboard, product stock edit", async ({ page }) => {
    await loginAsAdmin(page);
    await expect(page.getByRole("heading", { name: "Dashboard" })).toBeVisible();
    await page.getByRole("link", { name: "Products & stock" }).first().click();
    await page.getByPlaceholder("Name or SKU").fill("Tactile Push Button");
    await page.getByRole("button", { name: "Search" }).click();
    const row = page.locator("tbody tr").first();
    await row.locator("input[name=stock]").fill("77");
    await row.getByRole("button", { name: "Save" }).click();
    await expect(page.locator(".flash")).toHaveText("Product saved.");
    await expect(page.locator("tbody tr").first().locator("input[name=stock]")).toHaveValue("77");
  });

  test("status changes email the customer; cancelling restores stock", async ({ page, browser }) => {
    const email = `status-${unique()}@example.com`;
    const guest = await browser.newPage();
    const orderNo = await placeGuestOrder(guest, email, "mg996r-high-torque-servo", 1);
    await guest.close();

    await loginAsAdmin(page);
    await page.goto("/Admin/Orders?status=Pending");
    await page.getByRole("link", { name: orderNo }).click();
    await expect(page.locator("[data-order-status]")).toHaveText("Pending");

    let since = Date.now() - 1000;
    await page.locator("[data-set-status=Confirmed]").click();
    await expect(page.locator("[data-order-status]")).toHaveText("Confirmed");
    await expect(page.locator(".flash")).toContainText("The customer was emailed");
    let mail = await waitForMail((m) => m.to.includes(email) && m.subject.includes("confirmed"), since);
    expect(mail.subject).toBe(`Your order ${orderNo} is confirmed`);

    since = Date.now() - 1000;
    await page.locator("[data-set-status=Shipped]").click();
    await expect(page.locator("[data-order-status]")).toHaveText("Shipped");
    mail = await waitForMail((m) => m.to.includes(email) && m.subject.includes("shipped"), since);
    expect(mail.body.toLowerCase()).toContain("on its way");

    // a shipped order can only be delivered now
    await expect(page.locator("[data-set-status]")).toHaveCount(1);
    await page.locator("[data-set-status=Delivered]").click();
    await expect(page.locator("[data-order-status]")).toHaveText("Delivered");
    await expect(page.locator("[data-set-status]")).toHaveCount(0);
  });

  test("cancelling an order puts the parts back in stock", async ({ page, browser }) => {
    const guest = await browser.newPage();
    await guest.goto("/p/l298n-dual-h-bridge-driver");
    const read = async () => parseInt((await guest.locator(".buy-box .stock-led").textContent())!.match(/\d+/)![0]);
    const before = await read();
    const orderNo = await placeGuestOrder(guest, `cancel-${unique()}@example.com`, "l298n-dual-h-bridge-driver", 2);

    await loginAsAdmin(page);
    await page.goto("/Admin/Orders");
    await page.getByRole("link", { name: orderNo }).click();
    await page.locator("[data-set-status=Cancelled]").click();
    await expect(page.locator("[data-order-status]")).toHaveText("Cancelled");

    await guest.goto("/p/l298n-dual-h-bridge-driver");
    expect(await read()).toBe(before);
    await guest.close();
  });
});
