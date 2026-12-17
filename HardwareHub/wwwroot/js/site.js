// HardwareHub client behaviour. No framework; everything degrades to plain forms and links.
(function () {
  "use strict";

  const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

  // ---------- hero circuit: run the current once when it scrolls into view ----------
  const schematic = document.querySelector("[data-schematic]");
  if (schematic) {
    if (reduceMotion || !("IntersectionObserver" in window)) {
      schematic.classList.add("live");
    } else {
      const io = new IntersectionObserver((entries) => {
        if (entries.some((e) => e.isIntersecting)) {
          schematic.classList.add("live");
          io.disconnect();
        }
      }, { threshold: 0.4 });
      io.observe(schematic);
    }
  }

  // ---------- toast ----------
  const toast = document.querySelector("[data-toast]");
  let toastTimer;
  function showToast(message, isError, linkHtml) {
    if (!toast) return;
    toast.classList.toggle("error", !!isError);
    toast.querySelector("[data-toast-text]").innerHTML = "";
    const text = document.createElement("span");
    text.textContent = message + " ";
    toast.querySelector("[data-toast-text]").appendChild(text);
    if (linkHtml) toast.querySelector("[data-toast-text]").insertAdjacentHTML("beforeend", linkHtml);
    toast.classList.add("show");
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => toast.classList.remove("show"), 3200);
  }

  // ---------- cart LED badge ----------
  const led = document.querySelector("[data-cart-count]");
  function setCartCount(n) {
    if (!led) return;
    led.textContent = String(n);
    led.classList.toggle("has-items", n > 0);
    led.classList.remove("flash");
    void led.offsetWidth; // restart the animation
    if (!reduceMotion) led.classList.add("flash");
  }
  if (led) led.classList.toggle("has-items", parseInt(led.textContent, 10) > 0);

  // ---------- add to cart without leaving the page ----------
  const isAr = document.documentElement.lang === "ar";
  document.addEventListener("submit", async (event) => {
    const form = event.target.closest("[data-add-to-cart]");
    if (!form) return;
    event.preventDefault();

    const button = form.querySelector("button[type=submit]");
    button.classList.add("is-busy");
    try {
      const response = await fetch(form.action, {
        method: "POST",
        body: new FormData(form),
        headers: { "X-Requested-With": "fetch" },
        credentials: "same-origin"
      });
      if (!response.ok) throw new Error(String(response.status));
      const data = await response.json();
      if (data.ok) {
        setCartCount(data.count);
        button.classList.add("is-done");
        setTimeout(() => button.classList.remove("is-done"), 1400);
        showToast(data.message, false, `<a href="/Cart">${isAr ? "افتح السلة" : "View cart"}</a>`);
        const card = form.closest("[data-part]");
        if (card) { card.classList.add("is-on"); setTimeout(() => card.classList.remove("is-on"), 1600); }
      } else {
        showToast(data.message, true);
      }
    } catch {
      form.submit(); // fall back to the normal form post
    } finally {
      button.classList.remove("is-busy");
    }
  });

  // ---------- quantity steppers ----------
  document.querySelectorAll("[data-stepper]").forEach((stepper) => {
    const input = stepper.querySelector("input");
    stepper.addEventListener("click", (e) => {
      const btn = e.target.closest("button[data-step]");
      if (!btn) return;
      e.preventDefault();
      const min = parseInt(input.min || "1", 10);
      const max = parseInt(input.max || "999", 10);
      const next = Math.min(max, Math.max(min, (parseInt(input.value, 10) || min) + parseInt(btn.dataset.step, 10)));
      input.value = next;
    });
  });

  // ---------- product page power switch ----------
  document.querySelectorAll("[data-power]").forEach((sw) => {
    const art = document.querySelector(sw.dataset.power);
    if (!art) return;
    const set = (on) => {
      sw.setAttribute("aria-pressed", on ? "true" : "false");
      art.classList.toggle("powered", on);
    };
    set(true);
    sw.addEventListener("click", () => set(sw.getAttribute("aria-pressed") !== "true"));
  });

  // ---------- touch screens: tap a card's drawing to power it ----------
  if (window.matchMedia("(hover: none)").matches) {
    document.addEventListener("click", (e) => {
      const fig = e.target.closest(".part-figure");
      if (!fig) return;
      const card = fig.closest("[data-part]");
      if (card && !card.classList.contains("is-on")) {
        e.preventDefault();
        document.querySelectorAll("[data-part].is-on").forEach((c) => c.classList.remove("is-on"));
        card.classList.add("is-on");
      }
    });
  }

  // ---------- catalog filters on small screens ----------
  const filterToggle = document.querySelector("[data-filter-toggle]");
  if (filterToggle) {
    const panel = document.getElementById(filterToggle.getAttribute("aria-controls"));
    filterToggle.addEventListener("click", () => {
      const open = panel.classList.toggle("open");
      filterToggle.setAttribute("aria-expanded", open ? "true" : "false");
    });
  }

  // auto-submit selects marked data-autosubmit
  document.querySelectorAll("[data-autosubmit]").forEach((el) => el.addEventListener("change", () => el.form.submit()));
})();
