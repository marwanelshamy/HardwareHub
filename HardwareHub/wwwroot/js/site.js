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
  function setCartCount(n, sum, quiet) {
    if (headSum) headSum.textContent = n > 0 && sum ? sum : (document.documentElement.lang === "ar" ? "السلة" : "Cart");
    if (!led) return;
    led.textContent = String(n);
    led.classList.toggle("has-items", n > 0);
    led.classList.remove("pulse");
    void led.offsetWidth; // restart the animation
    if (!reduceMotion && !quiet) led.classList.add("pulse");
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
        const card = form.closest("[data-part]");
        if (card) { card.classList.add("is-on"); setTimeout(() => card.classList.remove("is-on"), 1600); }
        const art = (card && card.querySelector(".part-art")) || document.querySelector("#art-main");
        const pid = (form.querySelector("[name=productId]") || {}).value;
        if (drawer) dropIntoBox(art, pid);
        else showToast(data.message, false, `<a href="/Cart">${isAr ? "افتح السلة" : "View cart"}</a>`);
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

  // ---------- home: the delivery scooter drives in once ----------
  const driveIn = document.querySelectorAll("[data-drive-in]");
  if (driveIn.length && "IntersectionObserver" in window) {
    const io = new IntersectionObserver((entries) => entries.forEach((e) => {
      if (e.isIntersecting) { e.target.classList.add("go"); io.unobserve(e.target); }
    }), { threshold: 0.45 });
    driveIn.forEach((el) => io.observe(el));
  } else driveIn.forEach((el) => el.classList.add("go"));

  // ---------- sign in / register: the board powers up as the form fills ----------
  const authStage = document.querySelector("[data-auth]");
  if (authStage) {
    const board = authStage.querySelector("[data-auth-board]");
    const form = authStage.querySelector("[data-auth-form]");
    const status = board.querySelector("[data-chip-status]");
    const jacks = [...form.querySelectorAll(".auth-jack")];
    const nodeOf = (i) => board.querySelector(`.node[data-node="${i}"]`);
    const traceOf = (i) => board.querySelector(`.current[data-trace="${i}"]`);
    const pw = form.querySelector('[data-check="newpass"]');
    const rules = (v) => [v.length >= 8, /\d/.test(v), /[A-Z]/.test(v), /[a-z]/.test(v), /[^A-Za-z0-9]/.test(v)];
    const checks = {
      email: (v) => /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(v),
      required: (v) => v.length > 0,
      name: (v) => v.trim().length >= 2,
      address: (v) => v.trim().length >= 5,
      // Egyptian mobiles: 01x + 8 digits, with or without +20, Arabic digits allowed
      phone: (v) => /^(?:\+?20|0020)?0?1[0125]\d{8}$/.test(v.replace(/[٠-٩]/g, (d) => "٠١٢٣٤٥٦٧٨٩".indexOf(d)).replace(/[\s\-()]/g, "")),
      newpass: (v) => rules(v).every(Boolean),
      confirm: (v) => v.length > 0 && pw && v === pw.value
    };
    const setStatus = (key) => { status.textContent = board.dataset["s" + key[0].toUpperCase() + key.slice(1)]; };

    // errors the server sent back light the matching LED red
    jacks.forEach((j) => {
      const err = j.querySelector(".field-validation-error");
      if (err && err.textContent.trim()) { j.classList.add("err"); nodeOf(j.dataset.node).classList.add("err"); }
    });
    if (board.classList.contains("fault") && !reduceMotion) form.classList.add("shake");

    function evaluate(touched) {
      let all = true;
      jacks.forEach((j) => {
        const input = j.querySelector("[data-check]");
        const ok = checks[input.dataset.check](input.value);
        const i = j.dataset.node, node = nodeOf(i);
        if (ok || touched === input) { j.classList.remove("err"); node.classList.remove("err"); }
        j.classList.toggle("on", ok); node.classList.toggle("on", ok); traceOf(i).classList.toggle("live", ok);
        all = all && ok;
      });
      board.classList.toggle("ready", all);
      authStage.classList.toggle("is-ready", all);
      if (all) { board.classList.remove("fault"); setStatus("ready"); }
      else if (!board.classList.contains("fault")) setStatus("wait");
    }

    form.addEventListener("input", (e) => {
      // Arabic digits in a phone number: store them as 0-9 so the number reads (and is saved) in order
      if (e.target.dataset.check === "phone" && /[٠-٩۰-۹]/.test(e.target.value)) {
        const pos = e.target.selectionStart;
        e.target.value = e.target.value.replace(/[٠-٩]/g, (d) => "٠١٢٣٤٥٦٧٨٩".indexOf(d)).replace(/[۰-۹]/g, (d) => "۰۱۲۳۴۵۶۷۸۹".indexOf(d));
        e.target.setSelectionRange(pos, pos);
      }
      if (e.target === pw) {
        const level = rules(pw.value).filter(Boolean).length;
        const meter = form.querySelector("[data-pw-meter]"), text = form.querySelector("[data-pw-text]");
        meter.dataset.level = pw.value ? level : 0;
        text.textContent = text.dataset["t" + (!pw.value ? 0 : level <= 2 ? 1 : level === 3 ? 2 : level === 4 ? 3 : 4)];
      }
      evaluate(e.target);
    });
    form.addEventListener("focusin", (e) => { const j = e.target.closest(".auth-jack"); if (j) nodeOf(j.dataset.node).classList.add("probe"); });
    form.addEventListener("focusout", (e) => { const j = e.target.closest(".auth-jack"); if (j) nodeOf(j.dataset.node).classList.remove("probe"); });
    form.addEventListener("submit", () => { board.classList.add("booting"); setStatus("boot"); });
    form.querySelectorAll("[data-pw-toggle]").forEach((btn) => btn.addEventListener("click", () => {
      const input = btn.parentElement.querySelector("input");
      const show = input.type === "password";
      input.type = show ? "text" : "password";
      btn.setAttribute("aria-pressed", String(show));
    }));
    // autofilled browsers fill the fields without an input event
    evaluate(); setTimeout(evaluate, 600);

    // the board leans toward the pointer and a soft light follows it
    const panel = authStage.querySelector(".auth-board-panel");
    if (!reduceMotion && matchMedia("(pointer: fine)").matches) {
      authStage.addEventListener("pointermove", (e) => {
        const r = panel.getBoundingClientRect();
        const x = (e.clientX - r.left) / r.width, y = (e.clientY - r.top) / r.height;
        panel.style.setProperty("--mx", (x * 100).toFixed(1) + "%");
        panel.style.setProperty("--my", (y * 100).toFixed(1) + "%");
        board.style.setProperty("--rx", ((Math.min(Math.max(x, 0), 1) - .5) * 10).toFixed(2) + "deg");
        board.style.setProperty("--ry", ((.5 - Math.min(Math.max(y, 0), 1)) * 8).toFixed(2) + "deg");
      });
      authStage.addEventListener("pointerleave", () => { board.style.setProperty("--rx", "0deg"); board.style.setProperty("--ry", "0deg"); });
    }
  }

  // ---------- the parts box drawer ----------
  const drawer = document.querySelector("[data-box-drawer]");
  const boxBody = drawer && drawer.querySelector("[data-box-body]");
  let boxCloseTimer, lastFocus, boxTouched = false;

  async function loadBox() {
    const res = await fetch("/Cart/Box", { credentials: "same-origin", headers: { "X-Requested-With": "fetch" } });
    if (!res.ok) throw new Error(String(res.status));
    boxBody.innerHTML = await res.text();
    const box = boxBody.querySelector(".pbox");
    if (box) setCartCount(parseInt(box.dataset.boxCount, 10) || 0, box.dataset.boxSum, true);
  }

  function openBox() {
    if (!drawer) return Promise.resolve();
    clearTimeout(boxCloseTimer);
    boxTouched = false;
    lastFocus = document.activeElement;
    drawer.hidden = false;
    requestAnimationFrame(() => drawer.classList.add("open"));
    drawer.querySelector(".box-panel").focus({ preventScroll: true });
    return loadBox().catch(() => { location.href = "/Cart"; });
  }

  function closeBox() {
    if (!drawer || drawer.hidden) return;
    clearTimeout(boxCloseTimer);
    drawer.classList.remove("open");
    setTimeout(() => { drawer.hidden = true; }, reduceMotion ? 0 : 320);
    if (lastFocus && lastFocus.focus) lastFocus.focus({ preventScroll: true });
  }

  // after an add: the part's drawing flies into its compartment, then the box closes by itself
  async function dropIntoBox(sourceArt, productId) {
    await openBox();
    const cell = boxBody.querySelector(`[data-cell="${productId}"]`);
    if (!cell) return;
    const done = () => {
      cell.classList.add("dropped");
      boxCloseTimer = setTimeout(() => { if (!boxTouched) closeBox(); }, 2600);
    };
    if (!sourceArt || reduceMotion || !cell.animate) return done();
    const from = sourceArt.getBoundingClientRect();
    await new Promise((r) => setTimeout(r, 260)); // let the drawer finish sliding in
    const to = cell.getBoundingClientRect();
    const flyer = document.createElement("div");
    flyer.className = "flyer";
    flyer.appendChild(sourceArt.cloneNode(true));
    Object.assign(flyer.style, { left: from.left + "px", top: from.top + "px", width: from.width + "px", height: from.height + "px" });
    document.body.appendChild(flyer);
    const dx = to.left - from.left, dy = to.top - from.top, sx = to.width / from.width, sy = to.height / from.height;
    const anim = flyer.animate([
      { transform: "translate(0,0) scale(1)", opacity: 1 },
      { transform: `translate(${dx * 0.55}px, ${dy * 0.2 - 80}px) scale(${(1 + sx) / 2}, ${(1 + sy) / 2}) rotate(-8deg)`, opacity: 1, offset: 0.55 },
      { transform: `translate(${dx}px, ${dy}px) scale(${sx}, ${sy})`, opacity: 0.3 }
    ], { duration: 650, easing: "cubic-bezier(.3,.6,.3,1)", fill: "forwards" });
    anim.onfinish = () => { flyer.remove(); done(); };
  }

  if (drawer) {
    drawer.addEventListener("click", (e) => { if (e.target.closest("[data-box-close]")) closeBox(); });
    // the box stays open once the shopper uses it (a real mouse move, a tap, a key)
    ["pointermove", "pointerdown", "keydown", "wheel"].forEach((t) => drawer.addEventListener(t, (e) => {
      if (t === "pointermove" && Math.abs(e.movementX) + Math.abs(e.movementY) < 2) return;
      boxTouched = true; clearTimeout(boxCloseTimer);
    }, { passive: true }));
    document.addEventListener("keydown", (e) => { if (e.key === "Escape" && !drawer.hidden) closeBox(); });
    document.addEventListener("click", (e) => {
      if (e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey) return;
      const trigger = e.target.closest(".cart-btn, [data-box-open]");
      if (!trigger) return;
      if (trigger.matches(".cart-btn") && location.pathname.toLowerCase() === "/cart") return; // already here
      e.preventDefault();
      openBox();
    });
  }

  // ---------- paste-your-list page ----------
  const exampleBtn = document.querySelector("[data-fill-example]");
  if (exampleBtn) exampleBtn.addEventListener("click", () => {
    const ta = document.getElementById("list-text");
    ta.value = exampleBtn.dataset.example;
    ta.focus();
  });
  const listForm = document.querySelector("[data-list-result]");
  if (listForm) {
    const totalEl = listForm.querySelector("[data-list-total]");
    const fmt = (n) => n.toLocaleString("en-US", { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + (isAr ? " ج.م" : " EGP");
    const recalc = () => {
      let sum = 0;
      listForm.querySelectorAll(".match").forEach((row) => {
        const sel = row.querySelector("[data-pick]"), qty = row.querySelector("[data-qty]");
        if (!sel || !qty) return;
        const opt = sel.selectedOptions[0];
        if (opt && opt.value !== "0") sum += parseFloat(opt.dataset.price) * (parseInt(qty.value, 10) || 0);
        row.style.opacity = opt && opt.value === "0" ? ".5" : "";
      });
      totalEl.textContent = fmt(sum);
    };
    listForm.querySelectorAll(".match").forEach((row) => {
      const sel = row.querySelector("[data-pick]"), qty = row.querySelector("[data-qty]"), note = row.querySelector("[data-pack-note]");
      if (!sel) return;
      sel.addEventListener("change", () => {
        const opt = sel.selectedOptions[0];
        const pack = parseInt((opt && opt.dataset.pack) || "1", 10), asked = parseInt(note.dataset.requested, 10) || 1;
        if (opt && opt.value !== "0") {
          qty.value = pack > 1 ? Math.max(1, Math.ceil(asked / pack)) : asked;
          note.textContent = pack > 1 ? (isAr ? `عبوة ${pack} (طلبت ${asked})` : `packs of ${pack} (you asked for ${asked})`) : "";
        }
        recalc();
      });
      qty.addEventListener("input", recalc);
    });
    recalc();
  }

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
