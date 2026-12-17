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

  // ---------- cart LED badge and header total ----------
  const led = document.querySelector("[data-cart-count]");
  const headSum = document.querySelector("[data-cart-sum]");
  function setCartCount(n, sum) {
    if (headSum) headSum.textContent = n > 0 && sum ? sum : (document.documentElement.lang === "ar" ? "السلة" : "Cart");
    if (!led) return;
    led.textContent = String(n);
    led.classList.toggle("has-items", n > 0);
    led.classList.remove("pulse");
    void led.offsetWidth; // restart the animation
    if (!reduceMotion) led.classList.add("pulse");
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
        setCartCount(data.count, data.sum);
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

  // ---------- header: menu on small screens, "/" jumps to search ----------
  const header = document.querySelector("[data-header]");
  const menuBtn = document.querySelector("[data-menu-toggle]");
  if (header && menuBtn) {
    menuBtn.addEventListener("click", () => {
      const open = header.classList.toggle("menu-open");
      menuBtn.setAttribute("aria-expanded", open ? "true" : "false");
    });
  }
  const searchInput = document.getElementById("q");
  document.addEventListener("keydown", (e) => {
    if (e.key !== "/" || e.ctrlKey || e.metaKey || e.altKey) return;
    const t = e.target;
    if (t.isContentEditable || /^(INPUT|TEXTAREA|SELECT)$/.test(t.tagName)) return;
    if (searchInput) { e.preventDefault(); searchInput.focus(); searchInput.select(); }
  });

  // ---------- instant feedback: loading bar on navigation, busy state on submit ----------
  const root = document.documentElement;
  const startLoading = () => root.classList.add("is-loading");
  window.addEventListener("pageshow", () => {
    root.classList.remove("is-loading");
    document.querySelectorAll(".is-busy").forEach((b) => { b.classList.remove("is-busy"); b.disabled = false; });
  });
  document.addEventListener("click", (e) => {
    if (e.defaultPrevented || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return;
    const a = e.target.closest("a[href]");
    if (!a || a.target === "_blank" || a.hasAttribute("download")) return;
    const url = new URL(a.href, location.href);
    if (url.origin !== location.origin) return;
    if (url.pathname === location.pathname && url.search === location.search && url.hash) return;
    startLoading();
  });
  // runs after the specific handlers: a form they took over (fetch) is skipped
  document.addEventListener("submit", (e) => {
    setTimeout(() => {
      if (e.defaultPrevented) return;
      const form = e.target;
      const btn = e.submitter || form.querySelector("button[type=submit], button:not([type])");
      if (btn) { btn.classList.add("is-busy"); }
      startLoading();
    }, 0);
  });

  // ---------- cart page: quantities and removals update in place ----------
  const cartRoot = document.querySelector("[data-cart]");
  if (cartRoot) {
    const totalEl = document.querySelector("[data-cart-total]");
    const partsEl = document.querySelector("[data-cart-parts]");
    const summaryEl = document.querySelector("[data-cart-summary]");
    const emptyEl = document.querySelector("[data-cart-empty]");

    async function post(form, item) {
      item.classList.add("is-saving");
      try {
        const res = await fetch(form.action, {
          method: "POST", body: new FormData(form),
          headers: { "X-Requested-With": "fetch" }, credentials: "same-origin"
        });
        if (!res.ok) throw new Error(String(res.status));
        const data = await res.json();
        if (!data.ok && data.message) showToast(data.message, true);

        const input = item.querySelector("input[name=quantity]");
        if (data.quantity > 0) {
          if (input) input.value = data.quantity;
          item.querySelector("[data-line-total]").textContent = data.line;
          item.classList.remove("is-saving");
        } else {
          item.classList.add("is-leaving");
          setTimeout(() => {
            item.remove();
            if (!cartRoot.querySelector("[data-cart-item]")) {
              cartRoot.remove();
              if (summaryEl) summaryEl.remove();
              if (emptyEl) emptyEl.hidden = false;
            }
          }, reduceMotion ? 0 : 250);
        }
        if (totalEl) totalEl.textContent = data.total;
        if (partsEl) partsEl.textContent = data.count;
        if (summaryEl) summaryEl.textContent = data.summary;
        setCartCount(data.count, data.total);
      } catch {
        form.submit();
      }
    }

    cartRoot.querySelectorAll("[data-cart-item]").forEach((item) => {
      const form = item.querySelector("[data-cart-update]");
      const input = form.querySelector("input[name=quantity]");
      let timer;
      const queue = () => { clearTimeout(timer); timer = setTimeout(() => post(form, item), 350); };

      form.addEventListener("click", (e) => {
        const btn = e.target.closest("button[data-step]");
        if (!btn) return;
        const max = parseInt(input.max || "999", 10);
        const next = Math.min(max, Math.max(0, (parseInt(input.value, 10) || 0) + parseInt(btn.dataset.step, 10)));
        if (next === parseInt(input.value, 10)) {
          if (next === max) showToast(isAr ? "دي كل الكمية المتاحة." : "That's all we have in stock.", true);
          return;
        }
        input.value = next;
        queue();
      });
      input.addEventListener("change", queue);
      form.addEventListener("submit", (e) => { e.preventDefault(); clearTimeout(timer); post(form, item); });

      const remove = item.querySelector("[data-cart-remove]");
      remove.addEventListener("submit", (e) => { e.preventDefault(); post(remove, item); });
    });
  }

  // auto-submit selects marked data-autosubmit
  document.querySelectorAll("[data-autosubmit]").forEach((el) => el.addEventListener("change", () => el.form.submit()));
})();
