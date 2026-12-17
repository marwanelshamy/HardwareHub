import { test, expect } from "@playwright/test";
import { addFromProductPage, cartCount } from "./helpers";

test.describe("Storefront", () => {
  test("home shows the live circuit, the parts cabinet and featured parts", async ({ page }) => {
    await page.goto("/");
    await expect(page.getByRole("heading", { level: 1 })).toHaveText("Parts for the thing you're building.");
    const schematic = page.locator("[data-schematic]");
    await expect(schematic).toBeVisible();
    await expect(schematic).toHaveClass(/live/);
    // every schematic component links into the catalog
    await expect(schematic.locator("a")).toHaveCount(9);
    await expect(page.locator(".drawer")).toHaveCount(12);
    expect(await page.locator(".parts .part").count()).toBeGreaterThanOrEqual(8);
    // the catalog is large: the hero copy states the real count
    const intro = await page.locator(".board p").first().textContent();
    expect(parseInt(intro!)).toBeGreaterThan(300);
  });

  test("schematic part opens its catalog family", async ({ page }) => {
    await page.goto("/");
    await page.locator('[data-schematic] a[href="/Products?category=resistors"]').click();
    await expect(page.getByRole("heading", { level: 1 })).toHaveText("Resistors");
    await expect(page.locator(".part").first()).toContainText("Resistor");
  });

  test("every part card has a drawing and a reference designator", async ({ page }) => {
    await page.goto("/Products?category=passives");
    const cards = page.locator(".part");
    const n = await cards.count();
    expect(n).toBe(24);
    for (let i = 0; i < n; i++) {
      await expect(cards.nth(i).locator("svg.part-art")).toBeVisible();
      await expect(cards.nth(i).locator(".ref-tag")).toHaveText(/^(R|C|RV|L)\d+$/);
    }
  });

  test("resistor colour bands are calculated from the value", async ({ page }) => {
    await page.goto("/Products?q=Resistor%204.7k%CE%A9");
    const bands = page.locator(".part").first().locator("svg.part-art rect");
    const fills = await bands.evaluateAll((els) => els.map((e) => e.getAttribute("fill")));
    // yellow (4), violet (7), red (x100), brown (1%)
    expect(fills).toEqual(expect.arrayContaining(["#F2C230", "#8B5CF6", "#E5383B", "#7A4A1E"]));
  });

  test("search, brand filter, in-stock filter and pagination", async ({ page }) => {
    await page.goto("/Products?q=DHT22");
    await expect(page.locator(".part")).toHaveCount(1);
    await expect(page.locator(".part h3")).toHaveText("DHT22 Temperature & Humidity");

    await page.goto("/Products?q=zzzz-no-such-part");
    await expect(page.getByRole("heading", { name: "No parts match these filters" })).toBeVisible();

    await page.goto("/Products");
    const total = parseInt((await page.locator("[data-result-count]").textContent())!);
    expect(total).toBeGreaterThan(300);
    await expect(page.locator(".part")).toHaveCount(24);
    await page.locator(".pager a[rel=next]").click();
    await expect(page).toHaveURL(/page=2/);
    await expect(page.locator(".pager .current")).toHaveText("2");

    await page.locator("#brandId").selectOption({ label: "Raspberry Pi" });
    await expect(page).toHaveURL(/brandId=/);
    const names = await page.locator(".part .part-brand").allTextContents();
    expect(names.length).toBeGreaterThan(3);
    expect(new Set(names)).toEqual(new Set(["Raspberry Pi"]));

    await page.goto("/Products?inStock=true");
    await expect(page.locator(".stock-led.out")).toHaveCount(0);
  });

  test("sorting by price works", async ({ page }) => {
    await page.goto("/Products?category=tools&sort=price-desc");
    const prices = (await page.locator(".part .price").allTextContents()).map((t) => parseFloat(t.replace(/[^\d.]/g, "")));
    expect(prices.length).toBeGreaterThan(5);
    expect(prices).toEqual([...prices].sort((a, b) => b - a));
  });

  test("product page shows specs, powers on, and adds to cart in place", async ({ page }) => {
    await page.goto("/p/esp32-wroom-32-devkitc");
    await expect(page.getByRole("heading", { level: 1 })).toHaveText("ESP32-WROOM-32 DevKitC");
    await expect(page.locator(".datasheet")).toContainText("Flash");
    const power = page.locator("[data-power]");
    await expect(power).toHaveAttribute("aria-pressed", "true");
    await expect(page.locator("#main svg.art-main")).toHaveClass(/powered/);
    await power.click();
    await expect(power).toHaveAttribute("aria-pressed", "false");

    const before = await cartCount(page);
    await page.locator("[data-stepper] button[data-step='1']").click();
    await expect(page.locator("#qty")).toHaveValue("2");
    await page.locator("[data-add-main]").click();
    await expect(page.locator("[data-cart-count]")).toHaveText(String(before + 2));
    await expect(page.locator("[data-toast]")).toHaveClass(/show/);
    await expect(page).toHaveURL(/\/p\/esp32-wroom-32-devkitc/); // stayed on the page
  });

  test("quick add from a card updates the cart LED", async ({ page }) => {
    await page.goto("/Products?category=sensors");
    await page.locator(".part [data-add-to-cart] button").first().click();
    await expect(page.locator("[data-cart-count]")).toHaveText("1");
    await expect(page.locator("[data-cart-count]")).toHaveClass(/has-items/);
  });

  test("cart: update quantity, stock limit, remove", async ({ page }) => {
    await addFromProductPage(page, "breadboard-830-points", 2);
    await page.goto("/Cart");
    await expect(page.locator("[data-cart-row]")).toHaveCount(1);
    const qty = page.locator("[data-cart-row] input[type=number]");
    await qty.fill("3");
    await page.getByRole("button", { name: "Update" }).click();
    await expect(page.locator("[data-cart-count]")).toHaveText("3");

    // more than stock is refused
    const max = await qty.getAttribute("max");
    await qty.evaluate((el, v) => { (el as HTMLInputElement).removeAttribute("max"); (el as HTMLInputElement).value = v; }, String(Number(max) + 5));
    await page.getByRole("button", { name: "Update" }).click();
    await expect(page.locator(".flash.error")).toContainText("Not enough stock");

    await page.getByRole("button", { name: "Remove" }).click();
    await expect(page.getByRole("heading", { name: "Your cart is empty" })).toBeVisible();
    await expect(page.locator("[data-cart-count]")).toHaveText("0");
  });

  test("unknown pages and parts show the 404 drawer", async ({ page }) => {
    const res = await page.goto("/p/this-part-does-not-exist");
    expect(res?.status()).toBe(404);
    await expect(page.getByRole("heading", { name: "This drawer is empty" })).toBeVisible();
  });
});
