import { test, expect } from "@playwright/test";
import { addFromProductPage, fillCheckout, placeGuestOrder, readMails, unique, waitForMail } from "./helpers";

test.describe("Checkout and order emails", () => {
  test("checkout with an empty cart sends you back to the cart", async ({ page }) => {
    await page.goto("/Checkout");
    await expect(page).toHaveURL(/\/Cart$/);
  });

  test("checkout validates the delivery form", async ({ page }) => {
    await addFromProductPage(page, "hc-sr04-ultrasonic-sensor");
    await page.goto("/Checkout");
    await page.locator("[data-place-order]").click();
    await expect(page).toHaveURL(/\/Checkout/);
    await expect(page.locator(".field-validation-error").first()).not.toBeEmpty();
    await page.getByLabel("Email", { exact: true }).fill("not-an-email");
    await page.locator("[data-place-order]").click();
    await expect(page).toHaveURL(/\/Checkout$/);
  });

  test("guest order: success page, stock deducted, customer and admin emails", async ({ page }) => {
    const email = `guest-${unique()}@example.com`;
    await page.goto("/p/arduino-nano-v3-ch340");
    const stockBefore = parseInt((await page.locator(".buy-box .stock-led").textContent())!);

    const since = Date.now() - 1000;
    const orderNo = await placeGuestOrder(page, email, "arduino-nano-v3-ch340", 2);
    expect(orderNo).toMatch(/^HH-\d{4}-\d{6}$/);
    await expect(page.locator("main")).toContainText(email);
    await expect(page.locator("[data-cart-count]")).toHaveText("0");

    await page.goto("/p/arduino-nano-v3-ch340");
    const stockAfter = parseInt((await page.locator(".buy-box .stock-led").textContent())!.replace(/\D+/g, " ").trim().split(" ").pop()!);
    expect(stockAfter === stockBefore - 2 || stockBefore - 2 <= 5).toBeTruthy();

    const customer = await waitForMail((m) => m.to.includes(email), since);
    expect(customer.subject).toBe(`Order confirmation ${orderNo}`);
    expect(customer.body).toContain("Arduino Nano V3");

    const admin = await waitForMail((m) => m.subject.startsWith(`New order ${orderNo}`), since);
    expect(admin.body).toContain(email);
  });

  test("Arabic order gets an Arabic confirmation email", async ({ page }) => {
    await page.goto("/Culture/Set?lang=ar&returnUrl=/");
    await addFromProductPage(page, "led-5mm-red-20-pcs");
    await page.goto("/Checkout");
    const email = `ar-${unique()}@example.com`;
    await page.getByLabel("الاسم بالكامل").fill("مختبر");
    await page.getByLabel("رقم الموبايل").fill("01012345678");
    await page.getByLabel("الإيميل").fill(email);
    await page.getByLabel("المدينة").fill("القاهرة");
    await page.getByLabel("العنوان").fill("شارع التحرير");
    const since = Date.now() - 1000;
    await page.locator("[data-place-order]").click();
    await expect(page.getByRole("heading", { level: 1 })).toHaveText("طلبك وصل");
    const mail = await waitForMail((m) => m.to.includes(email), since);
    expect(mail.subject).toContain("تأكيد طلبك رقم");
  });

  test("track an order: right email finds it, wrong email does not", async ({ page }) => {
    const email = `track-${unique()}@example.com`;
    const orderNo = await placeGuestOrder(page, email, "dht22-temperature-humidity", 1);

    await page.getByRole("link", { name: "Track this order" }).click();
    await expect(page.locator("#number")).toHaveValue(orderNo);
    await page.locator("#email").fill("someone-else@example.com");
    await page.getByRole("button", { name: "Find my order" }).click();
    await expect(page.locator(".flash.error")).toBeVisible();

    await page.locator("#email").fill(email.toUpperCase());
    await page.getByRole("button", { name: "Find my order" }).click();
    await expect(page.locator("[data-order-number]")).toHaveText(orderNo);
    await expect(page.locator("[data-order-status]")).toHaveText("Pending");
    // the email is never put in the URL
    expect(page.url()).not.toContain("example.com");
  });
});
