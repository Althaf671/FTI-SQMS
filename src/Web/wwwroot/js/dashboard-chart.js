(() => {
    "use strict";

    const root = document.getElementById("trendCard");
    const chartEl = document.getElementById("trendChart");
    const emptyEl = document.getElementById("trendEmpty");
    const dataEl = document.getElementById("dashboard-chart-data");

    if (!root || !chartEl || !dataEl || !window.echarts) return;

    // Sisa instance dari halaman sebelumnya (hx-boost)
    window.__dashboardChart?.dispose();

    let payload;
    try {
        payload = JSON.parse(dataEl.textContent);
    } catch {
        return;
    }

    const trend = payload?.trend ?? {};
    const packages = payload?.packages?.topPackages ?? [];
    const lang = document.documentElement.lang || "id";

    const SERIES = {
        revenue: {
            "7d": trend.revenue7Days,
            "4w": trend.revenue4Weeks,
            "12m": trend.revenue12Months
        },
        inquiries: {
            "7d": trend.inquiries7Days,
            "4w": trend.inquiries4Weeks,
            "12m": trend.inquiries12Months
        },
        packages: {
            title: "Paket Terlaris",
            info: "Paket yang paling sering dibuka atau dipesan pelanggan, dihitung sepanjang waktu.",
            series: "Dibuka atau dipesan"
        }
    };

    const state = { metric: "revenue", range: "7d" };
    let chart = null;

    /* ---------- format ---------- */

    const fmtWeekday = new Intl.DateTimeFormat(lang, { weekday: "short", day: "numeric" });
    const fmtDayMonth = new Intl.DateTimeFormat(lang, { day: "numeric", month: "short" });
    const fmtMonthYear = new Intl.DateTimeFormat(lang, { month: "short", year: "2-digit" });
    const fmtCompact = new Intl.NumberFormat(lang, { notation: "compact", maximumFractionDigits: 1 });
    const fmtInt = new Intl.NumberFormat(lang);
    const fmtRupiah = new Intl.NumberFormat(lang, {
        style: "currency",
        currency: "IDR",
        maximumFractionDigits: 0
    });

    const fmtFull = new Intl.DateTimeFormat(lang, { day: "numeric", month: "short", year: "numeric" });
    const fmtMonthYearLong = new Intl.DateTimeFormat(lang, { month: "short", year: "numeric" });
    const fmtAverage = new Intl.NumberFormat(lang, { maximumFractionDigits: 1 });

    // "2026-11-15" -> Date lokal (tanpa pergeseran zona waktu)
    const parseDate = (value) => {
        const [y, m, d] = value.split("-").map(Number);
        return new Date(y, m - 1, d);
    };

    const labelFor = (range, value) => {
        const date = parseDate(value);

        switch (range) {
            case "7d":
                return fmtWeekday.format(date);
            case "4w": {
                const end = new Date(date);
                end.setDate(end.getDate() + 6);
                return `${fmtDayMonth.format(date)} –\n${fmtDayMonth.format(end)}`;
            }
            case "12m":
                return fmtMonthYear.format(date);
            default:
                return fmtDayMonth.format(date);
        }
    };

    const css = (name, fallback) =>
        getComputedStyle(document.documentElement).getPropertyValue(name).trim() || fallback;

    /* ---------- kontrol ---------- */

    const syncControls = () => {
        root.querySelectorAll("[data-metric]").forEach((btn) => {
            const on = btn.dataset.metric === state.metric;
            btn.classList.toggle("active", on);
            btn.setAttribute("aria-pressed", String(on));
        });

        root.querySelectorAll("[data-range]").forEach((btn) => {
            const allowed = (btn.dataset.metrics ?? "").split(" ").includes(state.metric);
            const on = allowed && btn.dataset.range === state.range;
            btn.classList.toggle("d-none", !allowed);
            btn.classList.toggle("active", on);
            btn.setAttribute("aria-pressed", String(on));
        });
    };

    /* ---------- header, ringkasan, footer ---------- */

    const META = {
        revenue: {
            title: "Tren Pendapatan",
            info: "Total nilai invoice yang diterbitkan pada setiap periode.",
            series: "Pendapatan"
        },
        inquiries: {
            title: "Tren Pesanan Masuk",
            info: "Jumlah pesanan baru yang masuk pada setiap periode.",
            series: "Pesanan masuk"
        },
        packages: {
            title: "Paket Terlaris",
            info: "Paket dengan pesanan terbanyak, dihitung sepanjang waktu.",
            series: "Pesanan"
        }
    };

    const UNIT = { "7d": "hari", "4w": "minggu", "12m": "bulan", "30d": "hari" };

    const ui = {
        title: document.getElementById("trendTitle"),
        badge: document.getElementById("trendBadge"),
        legend: document.getElementById("trendLegend"),
        period: document.getElementById("trendPeriod"),
        total: document.getElementById("statTotal"),
        totalSub: document.getElementById("statTotalSub"),
        average: document.getElementById("statAverage"),
        averageSub: document.getElementById("statAverageSub"),
        peak: document.getElementById("statPeak"),
        peakSub: document.getElementById("statPeakSub")
    };

    const formatValue = (value, average = false) => {
        if (state.metric === "revenue") return fmtRupiah.format(value);
        return (average ? fmtAverage : fmtInt).format(value);
    };

    const periodText = (points) => {
        const first = parseDate(points[0].date);
        const last = parseDate(points[points.length - 1].date);

        if (state.range === "12m") {
            return `${fmtMonthYearLong.format(first)} – ${fmtMonthYearLong.format(last)}`;
        }

        if (state.range === "4w") last.setDate(last.getDate() + 6);
        return `${fmtDayMonth.format(first)} – ${fmtFull.format(last)}`;
    };

    const renderMeta = (points) => {
        const meta = META[state.metric];
        const isPackages = state.metric === "packages";
        const unit = isPackages ? "paket" : UNIT[state.range];
        const activeRange = root.querySelector(`[data-range="${state.range}"]`);

        ui.title.textContent = meta.title;
        ui.badge.textContent = isPackages ? "Sepanjang waktu" : activeRange?.textContent.trim() ?? "";
        ui.legend.textContent = meta.series;

        // dicari ulang tiap render: lucide mengganti <i> dengan <svg> setelah script ini dimuat
        const info = document.getElementById("trendInfo");
        if (info && info.getAttribute("data-bs-title") !== meta.info) {
            info.setAttribute("data-bs-title", meta.info);
            window.bootstrap?.Tooltip.getInstance(info)?.setContent({ ".tooltip-inner": meta.info });
        }

        if (points.length === 0) {
            [ui.total, ui.average, ui.peak].forEach((e) => (e.textContent = "-"));
            [ui.totalSub, ui.averageSub, ui.peakSub].forEach((e) => (e.textContent = "\u00a0"));
            ui.period.textContent = "";
            return;
        }

        const values = points.map((p) => p.value);
        const total = values.reduce((sum, v) => sum + v, 0);
        const max = Math.max(...values);
        const peak = points[values.indexOf(max)];

        ui.total.textContent = formatValue(total);
        ui.totalSub.textContent = isPackages
            ? "pesanan"
            : `dalam ${points.length} ${unit}`;
        ui.average.textContent = formatValue(total / points.length, true);
        ui.averageSub.textContent = `per ${unit}`;
        ui.peak.textContent = max > 0 ? formatValue(max) : "-";
        ui.peakSub.textContent = max > 0
            ? (isPackages ? peak.name : labelFor(state.range, peak.date).replace("\n", " "))
            : "Belum ada data";
        ui.period.textContent = isPackages ? "Sepanjang waktu" : periodText(points);
    };

    /* ---------- chart ---------- */

    const buildOption = (points) => {
        const isRevenue = state.metric === "revenue";
        const muted = css("--bs-secondary-color", "oklch(56% 0.021 213.5)");
        const border = css("--bs-border-color", "#dee2e6");
        const color = css("oklch(56% 0.021 213.5)", "oklch(56% 0.021 213.5)");

        if (state.metric === "packages") {
            const ranked = [...points].reverse();

            return {
                animationDuration: 400,
                grid: { top: 16, left: 8, right: 32, bottom: 8, containLabel: true },
                tooltip: {
                    trigger: "axis",
                    axisPointer: { type: "shadow" },
                    valueFormatter: (v) => `${fmtInt.format(v)} pesanan`
                },
                xAxis: {
                    type: "value",
                    minInterval: 1,
                    axisLabel: { color: muted, formatter: (v) => fmtInt.format(v) },
                    splitLine: { lineStyle: { color: border, type: "dashed" } }
                },
                yAxis: {
                    type: "category",
                    data: ranked.map((p) => p.name),
                    axisTick: { show: false },
                    axisLine: { lineStyle: { color: border } },
                    axisLabel: { color: muted, width: 170, overflow: "truncate" }
                },
                series: [
                    {
                        name: META.packages.series,
                        type: "bar",
                        data: ranked.map((p) => p.value),
                        barMaxWidth: 28,
                        itemStyle: { color, borderRadius: [0, 6, 6, 0] },
                        label: {
                            show: true,
                            position: "right",
                            color: muted,
                            formatter: (p) => fmtInt.format(p.value)
                        }
                    }
                ]
            };
        }

        return {
            animationDuration: 400,
            grid: { top: 16, left: 8, right: 8, bottom: 8, containLabel: true },
            tooltip: {
                trigger: "axis",
                axisPointer: { type: "shadow" },
                valueFormatter: (v) => (isRevenue ? fmtRupiah.format(v) : fmtInt.format(v))
            },
            xAxis: {
                type: "category",
                data: points.map((p) => labelFor(state.range, p.date)),
                axisTick: { show: false },
                axisLine: { lineStyle: { color: border } },
                axisLabel: { color: muted, interval: 0 }
            },
            yAxis: {
                type: "value",
                minInterval: isRevenue ? undefined : 1,
                axisLabel: {
                    color: muted,
                    formatter: (v) => (isRevenue ? `Rp ${fmtCompact.format(v)}` : fmtInt.format(v))
                },
                splitLine: { lineStyle: { color: border, type: "dashed" } }
            },
            series: [
                {
                    name: META[state.metric].series,
                    type: "bar",
                    data: points.map((p) => p.value),
                    barMaxWidth: 36,
                    itemStyle: { color, borderRadius: [6, 6, 0, 0] }
                }
            ]
        };
    };

    const render = () => {
        const isPackages = state.metric === "packages";

        if (!isPackages && !SERIES[state.metric]?.[state.range]) state.range = "7d";

        const points = isPackages
            ? packages.map((p) => ({ name: p.name, value: p.inquiryCount }))
            : SERIES[state.metric]?.[state.range] ?? [];
        const empty = points.length === 0 || points.every((p) => p.value === 0);

        syncControls();
        renderMeta(points);
        emptyEl?.classList.toggle("d-none", !empty);
        chartEl.style.visibility = empty ? "hidden" : "visible";

        if (chart) chart.setOption(buildOption(points), true);
    };

    root.addEventListener("click", (e) => {
        const btn = e.target.closest("[data-metric], [data-range]");
        if (!btn || !root.contains(btn)) return;

        if (btn.dataset.metric) state.metric = btn.dataset.metric;
        else state.range = btn.dataset.range;

        render();
    });

    /* ---------- lifecycle ---------- */

    // Chart dibuat saat container punya lebar (tab Grafik terbuka). Observer yang sama
    // juga menangani resize saat sidebar collapse atau mode fokus.
    const observer = new ResizeObserver(() => {
        if (chartEl.clientWidth === 0) return;

        if (!chart) {
            chart = echarts.getInstanceByDom(chartEl) ?? echarts.init(chartEl);
            render();
        } else {
            chart.resize();
        }
    });
    observer.observe(chartEl);

    const dispose = () => {
        observer.disconnect();
        chart?.dispose();
        chart = null;
    };

    window.__dashboardChart = { el: chartEl, dispose };

    // Pasang sekali saja, walau script ini dijalankan ulang oleh hx-boost
    if (!window.__dashboardChartBound) {
        window.__dashboardChartBound = true;

        document.addEventListener("htmx:afterSwap", () => {
            const current = window.__dashboardChart;
            if (current && !current.el.isConnected) {
                current.dispose();
                window.__dashboardChart = null;
            }
        });
    }

    render();
})();