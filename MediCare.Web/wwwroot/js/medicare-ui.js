/* Shared UI behaviour: theme toggle, account menu, "coming soon" toasts, password eye, register role tabs.
   No data access here. Theme is stored in localStorage under the key "theme" ("light" | "dark", default "light").
   The <html data-bs-theme> value is applied by the tiny inline script in _Layout <head> before first paint. */
(() => {
  const root = document.documentElement;

  function toast(msg) {
    const t = document.createElement("div");
    t.className = "mc-toast"; t.setAttribute("role", "status"); t.textContent = msg;
    document.body.appendChild(t); setTimeout(() => t.remove(), 2200);
  }

  function setTheme(t) {
    root.setAttribute("data-bs-theme", t);
    try { localStorage.setItem("theme", t); } catch (e) {}
    document.querySelectorAll("[data-theme-toggle]").forEach(b => b.setAttribute("aria-pressed", String(t === "dark")));
  }
  document.querySelectorAll("[data-theme-toggle]").forEach(b =>
    b.setAttribute("aria-pressed", String(root.getAttribute("data-bs-theme") === "dark")));

  // account menu
  const btn = document.getElementById("mcAcb"), menu = document.getElementById("mcAcm");
  const closeMenu = () => { if (menu) { menu.hidden = true; btn.setAttribute("aria-expanded", "false"); } };

  document.addEventListener("click", e => {
    const tg = e.target.closest("[data-theme-toggle]");
    if (tg) { setTheme(root.getAttribute("data-bs-theme") === "dark" ? "light" : "dark"); return; }

    if (btn && e.target.closest("#mcAcb")) {
      menu.hidden = !menu.hidden; btn.setAttribute("aria-expanded", String(!menu.hidden)); return;
    }
    closeMenu();

    const soon = e.target.closest("[data-soon]");
    if (soon) { e.preventDefault(); toast(soon.getAttribute("data-soon")); return; }

    const eye = e.target.closest(".auth-eye");
    if (eye) { const i = eye.parentElement.querySelector("input"); i.type = i.type === "password" ? "text" : "password"; return; }

    const tab = e.target.closest("[data-role-tab]");
    if (tab) selectRole(tab.getAttribute("data-role-tab"));
  });
  document.addEventListener("keydown", e => e.key === "Escape" && closeMenu());

  // Register page: Patient / Doctor tabs
  function selectRole(role) {
    const hidden = document.getElementById("Role"); if (!hidden) return;
    hidden.value = role;
    document.querySelectorAll("[data-role-tab]").forEach(b => b.setAttribute("aria-selected", String(b.getAttribute("data-role-tab") === role)));
    document.querySelectorAll("[data-role-section]").forEach(s => { s.hidden = s.getAttribute("data-role-section") !== role; });
    const sub = document.getElementById("authSub");
    if (sub) sub.textContent = role === "Doctor" ? "Register as a doctor" : "Register as a patient";
  }
  const initial = document.getElementById("Role");
  if (initial) selectRole(initial.value || "Patient");

  // disable submit button after click to avoid double posts
  document.querySelectorAll("form[data-once]").forEach(f => f.addEventListener("submit", () => {
    const b = f.querySelector(".auth-go"); if (b) setTimeout(() => { b.disabled = true; }, 0);
  }));
})();
