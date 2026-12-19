(() => {
    "use strict";

    const root = document.querySelector(".booking-schedule");
    if (!root) return;

    const searchInput = root.querySelector("[data-booking-search-input]");
    const pills = [...root.querySelectorAll("[data-booking-status-pill]")];
    const items = [...root.querySelectorAll("[data-booking-item]")];
    const countBadge = root.querySelector("[data-booking-visible-count]");
    const emptyState = root.querySelector("[data-booking-filter-empty]");

    if (!items.length) return;

    let activeStatus = "all";
    let query = "";

    function applyFilter() {
        let visible = 0;

        items.forEach(item => {
            const status = (item.dataset.bookingStatus || "").toLowerCase();
            const haystack = (item.dataset.bookingSearch || "").toLowerCase();

            const matchStatus = activeStatus === "all" || status === activeStatus;
            const matchQuery = !query || haystack.includes(query);
            const show = matchStatus && matchQuery;

            item.classList.toggle("d-none", !show);
            if (show) visible++;
        });

        if (countBadge) countBadge.textContent = String(visible);
        if (emptyState) emptyState.classList.toggle("d-none", visible > 0);
    }

    pills.forEach(pill => {
        pill.addEventListener("click", () => {
            activeStatus = (pill.dataset.bookingStatusPill || "all").toLowerCase();
            pills.forEach(p => p.classList.toggle("is-active", p === pill));
            applyFilter();
        });
    });

    if (searchInput) {
        searchInput.addEventListener("input", e => {
            query = e.target.value.trim().toLowerCase();
            applyFilter();
        });
    }
})();
