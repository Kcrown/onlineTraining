(() => {
  const defaults = { "/": "trainee-demo", "/index.html": "trainee-demo", "/designer.html": "expert-demo", "/trainer.html": "trainer-demo", "/reports.html": "trainer-demo", "/audit.html": "admin-demo", "/organization.html": "admin-demo" };
  const path = window.location.pathname;
  const headerUser = localStorage.getItem("trainingUser") || defaults[path];
  const headers = headerUser ? { "X-Training-User": headerUser } : {};
  function applyRoleVisibility(identity) {
    const roles = identity.roles || [];
    document.querySelectorAll("[data-required-roles]").forEach(element => { const required = element.dataset.requiredRoles.split(","); element.hidden = !required.some(role => roles.includes(role)); });
    const destinations = identity.destinations || [];
    document.querySelectorAll("header nav a[href]").forEach(link => { const href = new URL(link.href, window.location.origin).pathname; const destination = href === "/index.html" ? "/" : href; link.hidden = !destinations.includes(destination); });
  }
  function addSignOut(identity) {
    if (document.getElementById("portal-signout")) return;
    const button = document.createElement("button"); button.id = "portal-signout"; button.type = "button"; button.textContent = `Sign out ${identity.displayName || ""}`.trim(); button.title = "Sign out";
    button.addEventListener("click", async () => { button.disabled = true; await fetch("/api/auth/signout", { method: "POST", credentials: "same-origin" }); window.location.assign("/login.html"); });
    const nav = document.querySelector("header nav");
    if (nav) { button.className = "portal-signout-nav"; nav.append(button); }
    else { button.className = "portal-signout-floating"; document.body.append(button); }
    const style = document.createElement("style"); style.textContent = ".portal-signout-nav,.portal-signout-floating{min-height:2.2rem;padding:.42rem .75rem;border:1px solid #b9ccd9;border-radius:.45rem;background:#fff;color:#294258;font:inherit;font-weight:750;cursor:pointer}.portal-signout-nav:hover,.portal-signout-floating:hover{border-color:#159f7d;color:#0b654e}.portal-signout-floating{position:fixed;z-index:10;top:1rem;right:1rem;box-shadow:0 4px 14px rgba(16,39,61,.16)}.portal-signout-nav:disabled,.portal-signout-floating:disabled{opacity:.65;cursor:wait}"; document.head.append(style);
  }
  fetch("/api/auth/config").then(response => response.json()).then(async config => {
    if (config.mode === "Hybrid") {
      const response = await fetch("/api/auth/me", { credentials: "same-origin", redirect: "manual" });
      if (!response.ok || response.type === "opaqueredirect") { window.location.assign(`/login.html?returnUrl=${encodeURIComponent(path)}`); return; }
      const identity = await response.json(); const current = path === "/index.html" ? "/" : path;
      if (!identity.destinations.includes(current)) window.location.replace(identity.destinations[0] || "/");
      else { applyRoleVisibility(identity); addSignOut(identity); }
      return;
    }
    if (config.mode === "Oidc" && !headerUser) {
      const response = await fetch("/api/auth/me", { credentials: "same-origin", redirect: "manual" });
      if (!response.ok || response.type === "opaqueredirect") { window.location.assign(config.mode === "Hybrid" ? `/login.html?returnUrl=${encodeURIComponent(path)}` : `/api/auth/signin?returnUrl=${encodeURIComponent(path)}`); return; }
    }
    const response = await fetch("/api/auth/me", { headers, credentials: "same-origin" });
    if (!response.ok) return;
    const identity = await response.json(); const current = path === "/index.html" ? "/" : path;
    if (!identity.destinations.includes(current)) window.location.replace(identity.destinations[0] || "/");
    else applyRoleVisibility(identity);
  }).catch(() => {});
})();
