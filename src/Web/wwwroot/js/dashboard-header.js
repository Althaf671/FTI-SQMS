// Barcelle — dashboard header behaviours (theme toggle)
// Delegated listener + guard, aman walau script ke-load ulang tiap hx-boost swap.
(() => {
    if (window.__dsHeaderBound) return;
    window.__dsHeaderBound = true;

    var KEY = "theme";

    document.addEventListener("click", function (e) {
        var btn = e.target.closest("[data-theme-toggle]");
        if (!btn) return;

        var root = document.documentElement;
        var next = root.dataset.theme === "dark" ? "light" : "dark";
        root.dataset.theme = next;

        try { localStorage.setItem(KEY, next); } catch (err) { }
    });
})();
