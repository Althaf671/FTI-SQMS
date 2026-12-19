(() => {
  if (window.__sidebarInit) return;
  window.__sidebarInit = true;

  const KEY = "sidebar-collapsed";
  const root = document.documentElement;

  // ---------- collapse (desktop) ----------
  const isCollapsed = () => root.classList.contains("sidebar-collapsed");

  const syncToggle = () => {
    const btn = document.getElementById("sidebarToggle");
    if (!btn) return;
    btn.setAttribute("aria-expanded", String(!isCollapsed()));
    btn.setAttribute("aria-label", isCollapsed() ? "Buka sidebar" : "Ciutkan sidebar");
  };

  const setCollapsed = (collapsed) => {
    root.classList.toggle("sidebar-collapsed", collapsed);
    try { localStorage.setItem(KEY, collapsed ? "1" : "0"); } catch { }
    syncToggle();
  };

  // ---------- menu aktif ----------
  const normalize = (p) => p.replace(/\/+$/, "").toLowerCase() || "/";

  // Sumber kebenaran: URL saat ini. Link dengan path paling spesifik yang cocok yang aktif.
  const syncActive = () => {
    const current = normalize(location.pathname);
    const links = [...document.querySelectorAll("[data-sidebar-link]")];

    const scored = links.map((a) => {
      const p = normalize(a.pathname);
      const hit = current === p || current.startsWith(p + "/");
      return [a, hit ? p.length : -1];
    });
    const best = Math.max(-1, ...scored.map(([, len]) => len));

    scored.forEach(([a, len]) => {
      if (len !== -1 && len === best) a.setAttribute("aria-current", "page");
      else a.removeAttribute("aria-current");
    });
  };

  // Feedback instan saat diklik (tanpa menunggu response). Dikoreksi lagi oleh syncActive().
  const markActive = (link) => {
    document.querySelectorAll("[data-sidebar-link]").forEach((a) => {
      if (a.pathname === link.pathname) a.setAttribute("aria-current", "page");
      else a.removeAttribute("aria-current");
    });
  };

  const refresh = () => { syncActive(); syncToggle(); };

  // ---------- events ----------
  document.addEventListener("click", (e) => {
    const t = e.target instanceof Element ? e.target : null;
    if (!t) return;

    if (t.closest("#sidebarToggle")) {
      setCollapsed(!isCollapsed());
      return;
    }

    const link = t.closest("[data-sidebar-link]");
    if (!link) return;

    const plainClick = e.button === 0 && !e.metaKey && !e.ctrlKey && !e.shiftKey && !e.altKey;
    if (plainClick && link.target !== "_blank") markActive(link);

    // mobile: tutup drawer setelah pilih menu
    const drawer = link.closest("#sidebarOffcanvas");
    if (drawer && drawer.classList.contains("show")) {
      window.bootstrap?.Offcanvas.getOrCreateInstance(drawer).hide();
    }
  });

  // setelah navigasi htmx, tombol Back/Forward, atau gagal request
  ["htmx:afterSettle", "htmx:historyRestore", "htmx:pushedIntoHistory",
   "htmx:responseError", "htmx:sendError"].forEach((name) =>
    document.addEventListener(name, refresh)
  );
  window.addEventListener("popstate", refresh);
  window.addEventListener("pageshow", refresh);

  refresh();
})();