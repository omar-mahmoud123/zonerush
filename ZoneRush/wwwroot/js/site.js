// ZoneRush front-end helpers: toasts, confirmations, client validation, charts, small widgets.
(function () {
  "use strict";
  const $ = (s, r = document) => r.querySelector(s);
  const $$ = (s, r = document) => Array.from(r.querySelectorAll(s));

  // ---------- toasts ----------
  $$(".toast").forEach(t => {
    const close = () => { t.classList.add("hide"); setTimeout(() => t.remove(), 320); };
    t.querySelector(".x")?.addEventListener("click", close);
    setTimeout(close, t.classList.contains("err") ? 12000 : 6000);
  });

  // ---------- mobile sidebar ----------
  $("[data-nav-toggle]")?.addEventListener("click", () => $(".shell")?.classList.toggle("nav-open"));

  // ---------- confirmations for actions that cannot be undone (spec 3.1f) ----------
  // <form data-confirm="Title" data-confirm-text="What will happen" data-confirm-ok="Yes, do it">
  const dlg = $("#confirm-dialog");
  let pending = null;
  document.addEventListener("submit", e => {
    const f = e.target;
    if (!(f instanceof HTMLFormElement) || !f.dataset.confirm || f.dataset.confirmed === "1" || !dlg) return;
    if (!f.checkValidity()) return;
    e.preventDefault();
    pending = { form: f, submitter: e.submitter };
    $("#confirm-title", dlg).textContent = f.dataset.confirm;
    $("#confirm-text", dlg).textContent = f.dataset.confirmText || "";
    $("#confirm-ok", dlg).textContent = f.dataset.confirmOk || "Yes, continue";
    $("#confirm-ok", dlg).className = "btn " + (f.dataset.confirmKind || "danger");
    dlg.showModal();
  });
  $("#confirm-cancel")?.addEventListener("click", () => { dlg.close(); pending = null; });
  $("#confirm-ok")?.addEventListener("click", () => {
    dlg.close();
    if (!pending) return;
    pending.form.dataset.confirmed = "1";
    if (pending.submitter && pending.submitter.name) {
      const h = document.createElement("input");
      h.type = "hidden"; h.name = pending.submitter.name; h.value = pending.submitter.value;
      pending.form.appendChild(h);
    }
    if (pending.submitter && pending.submitter.formAction && pending.submitter.hasAttribute("formaction"))
      pending.form.action = pending.submitter.formAction;
    pending.form.submit();
  });

  // ---------- generic modals: <button data-open="#id"> and [data-close] ----------
  document.addEventListener("click", e => {
    const o = e.target.closest("[data-open]");
    if (o) {
      const d = $(o.dataset.open);
      if (d) {
        // copy data-fill-* values into the dialog's fields: data-fill-name="value" -> [name=name]
        Object.entries(o.dataset).filter(([k]) => k.startsWith("fill")).forEach(([k, v]) => {
          const name = k.slice(4).replace(/^./, c => c.toLowerCase());
          $$(`[data-field="${name}"]`, d).forEach(el => {
            if (el.matches("input,select,textarea")) {
              if (el.type === "checkbox") el.checked = v === "1" || v === "true"; else el.value = v;
            } else el.textContent = v;
          });
        });
        d.showModal();
      }
    }
    const c = e.target.closest("[data-close]");
    if (c) c.closest("dialog")?.close();
  });

  // ---------- client-side validation (spec 3.1e) ----------
  $$("form").forEach(f => {
    f.setAttribute("novalidate", "");
    f.addEventListener("submit", e => {
      $$("input,select,textarea", f).forEach(el => el.classList.add("touched"));
      $$("[data-match]", f).forEach(el => {
        const other = $(el.dataset.match, f);
        el.setCustomValidity(other && other.value !== el.value ? "Passwords don't match" : "");
      });
      if (!f.checkValidity()) {
        e.preventDefault();
        e.stopImmediatePropagation();
        const bad = f.querySelector(":invalid");
        bad?.focus();
        bad?.scrollIntoView({ block: "center", behavior: "smooth" });
      }
    }, true);
    $$("input,select,textarea", f).forEach(el =>
      el.addEventListener("blur", () => { if (el.value !== "") el.classList.add("touched"); }));
  });
  // digits-only inputs (phone, card) : strip anything that is not a digit as the user types
  $$("input[data-digits]").forEach(el => el.addEventListener("input", () => {
    const pos = el.value.replace(/\D/g, "");
    if (pos !== el.value) el.value = pos;
  }));

  // ---------- show / hide password ----------
  $$(".pw button").forEach(b => b.addEventListener("click", () => {
    const i = b.parentElement.querySelector("input");
    i.type = i.type === "password" ? "text" : "password";
    b.setAttribute("aria-label", i.type === "password" ? "Show password" : "Hide password");
  }));

  // ---------- show fields depending on a select / radio: data-show-when="name=value" ----------
  function refreshConditional(root = document) {
    $$("[data-show-when]", root).forEach(el => {
      const [name, values] = el.dataset.showWhen.split("=");
      const form = el.closest("form") || document;
      const ctl = $$(`[name="${name}"]`, form);
      let v = "";
      ctl.forEach(c => { if ((c.type === "radio" || c.type === "checkbox") ? c.checked : true) v = c.type === "checkbox" ? String(c.checked) : c.value; });
      const show = values.split("|").includes(v);
      el.classList.toggle("hidden", !show);
      $$("input,select,textarea", el).forEach(i => { if (i.dataset.req === "1") i.required = show; i.disabled = !show; });
    });
  }
  $$("[data-show-when] [required]").forEach(i => i.dataset.req = "1");
  document.addEventListener("change", () => refreshConditional());
  refreshConditional();

  // ---------- auto-submit forms (filters, checkout preview) ----------
  $$("form[data-autosubmit]").forEach(f => f.addEventListener("change", () => f.requestSubmit ? f.requestSubmit() : f.submit()));

  // ---------- quantity steppers ----------
  $$(".qty").forEach(q => {
    const i = q.querySelector("input");
    q.querySelectorAll("button").forEach(b => b.addEventListener("click", () => {
      const min = +i.min || 1, max = +i.max || 10;
      i.value = Math.min(max, Math.max(min, (+i.value || 0) + (+b.dataset.step)));
    }));
  });

  // ---------- date range presets: <a data-range="7" data-from="#from" data-to="#to"> ----------
  $$("[data-range]").forEach(a => a.addEventListener("click", e => {
    e.preventDefault();
    const f = a.closest("form");
    const to = new Date();
    const from = new Date();
    if (a.dataset.range === "year") { from.setMonth(0); from.setDate(1); }
    else from.setDate(to.getDate() - (+a.dataset.range - 1));
    const iso = d => new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 10);
    $("[name=from]", f).value = iso(from);
    $("[name=to]", f).value = iso(to);
    f.requestSubmit ? f.requestSubmit() : f.submit();
  }));

  // ---------- charts: <canvas data-chart='{"type":"bar","labels":[],"datasets":[]}'> ----------
  if (window.Chart) {
    Chart.defaults.font.family = "Poppins, system-ui, sans-serif";
    Chart.defaults.color = "#5E6A84";
    Chart.defaults.plugins.legend.labels.usePointStyle = true;
    Chart.defaults.plugins.tooltip.backgroundColor = "#0A1D3E";
    Chart.defaults.plugins.tooltip.padding = 10;
    Chart.defaults.plugins.tooltip.cornerRadius = 10;
    const palette = ["#0A1D3E", "#FDCC06", "#4C6AA8", "#F59E0B", "#94A3C4", "#FFE58A", "#1F3766", "#C99B00"];
    $$("canvas[data-chart]").forEach(c => {
      const cfg = JSON.parse(c.dataset.chart);
      const isRound = cfg.type === "doughnut" || cfg.type === "pie";
      cfg.datasets.forEach((d, i) => {
        if (isRound) d.backgroundColor ??= palette;
        else { d.backgroundColor ??= palette[i % palette.length]; d.borderColor ??= d.backgroundColor; }
        d.borderRadius ??= isRound ? 0 : 8;
        d.borderWidth ??= isRound ? 3 : 0;
        if (isRound) d.borderColor = "#fff";
        d.maxBarThickness ??= 46;
      });
      new Chart(c, {
        type: cfg.type,
        data: { labels: cfg.labels, datasets: cfg.datasets },
        options: {
          responsive: true, maintainAspectRatio: false,
          indexAxis: cfg.horizontal ? "y" : "x",
          cutout: cfg.type === "doughnut" ? "62%" : undefined,
          plugins: { legend: { display: isRound || cfg.datasets.length > 1, position: "bottom" } },
          scales: isRound ? {} : {
            x: { grid: { display: !!cfg.horizontal, color: "#F1EBDA" }, stacked: !!cfg.stacked, ticks: { autoSkip: false, maxRotation: 0 } },
            y: { grid: { display: !cfg.horizontal, color: "#F1EBDA" }, stacked: !!cfg.stacked, beginAtZero: true }
          }
        }
      });
    });
  }
})();
