(() => {
    if (window.__cmdkReady) return;    
    window.__cmdkReady = true;

    const ENDPOINT = '/dashboard/search';
    const PAGES = [
        { title: 'Dashboard',         subtitle: 'Main',    url: '/dashboard',              icon: 'house' },

        { title: 'Daftar Pesanan',   subtitle: 'CRM',     url: '/dashboard/inquiries',             icon: 'clipboard-list' },
        { title: 'Jadwal Booking',   subtitle: 'CRM',     url: '/dashboard/booking-schedule',      icon: 'calendar-clock' },
        { title: 'Riwayat Invoices', subtitle: 'CRM',     url: '/dashboard/invoice-history',       icon: 'receipt' },
        { title: 'Tiket Bantuan',    subtitle: "CRM",     url:  '/dashboard/invoice-history',      icon: 'headset' },

        { title: 'Paket Fotografi',  subtitle: 'CMS',     url: '/dashboard/photography-packages',  icon: 'package' },
        { title: 'Blog Portfolio',   subtitle: 'CMS',     url: '/dashboard/blog-portfolios',       icon: 'newspaper' },

        { title: 'Utilitas File',       subtitle: 'Account', url: '/dashboard/dashboard/file-tools',            icon: 'file-cog' },
        { title: 'Pengaturan',         subtitle: 'Account', url: '/dashboard/settings',              icon: 'settings' },
        { title: 'Panduan',       subtitle: 'Account', url: '/dashboard/dashboard/file-tools',            icon: 'info' },
    ];

    let items = [];       // anchor hasil, urut seperti tampilan
    let active = -1;
    let timer = null;
    let ctrl = null;

    const $ = id => document.getElementById(id);
    const modalEl = () => $('cmdk-modal');
    const modal = () => bootstrap.Modal.getOrCreateInstance(modalEl());

    function toggle() {
        const el = modalEl();
        if (!el) return;
        el.classList.contains('show') ? modal().hide() : modal().show();
    }

    function make(tag, cls, text) {
        const e = document.createElement(tag);
        if (cls) e.className = cls;
        if (text) e.textContent = text;   // textContent, bukan innerHTML: data inquiry berasal dari pengunjung
        return e;
    }

    function setActive(i, scroll = true) {
        if (!items.length) { active = -1; return; }
        active = (i + items.length) % items.length;
        items.forEach((a, idx) => a.classList.toggle('active', idx === active));
        if (scroll) items[active].scrollIntoView({ block: 'nearest' });
    }

    function render(groups) {
        const box = $('cmdk-results');
        if (!box) return;
        box.replaceChildren();
        items = [];

        if (!groups.length) {
            box.append(make('div', 'cmdk-empty', 'Tidak ada hasil'));
            return;
        }

        for (const g of groups) {
            box.append(make('div', 'cmdk-group', g.label));
            for (const it of g.items) {
                const a = make('a', 'cmdk-item');
                a.href = it.url;
                a.setAttribute('role', 'option');

                const icon = make('i', 'hdr-icon-sm flex-shrink-0');
                icon.setAttribute('data-lucide', it.icon || 'file');

                const text = make('div', 'd-flex flex-column overflow-hidden');
                text.append(make('span', 'text-truncate', it.title));
                if (it.subtitle) text.append(make('small', 'text-muted text-truncate', it.subtitle));

                a.append(icon, text);
                box.append(a);
                items.push(a);
            }
        }

        window.lucide?.createIcons();
        setActive(0, false);
    }

    function matchPages(q) {
        const s = q.toLowerCase();
        return PAGES.filter(p => !s || p.title.toLowerCase().includes(s));
    }

    async function search(raw) {
        const q = raw.trim();
        const groups = [];

        if (q.length >= 2) {
            ctrl?.abort();
            ctrl = new AbortController();
            try {
                const res = await fetch(`${ENDPOINT}?q=${encodeURIComponent(q)}`, {
                    signal: ctrl.signal,
                    headers: { Accept: 'application/json' }
                });
                if (res.ok) groups.push(...await res.json());
            } catch (e) {
                if (e.name === 'AbortError') return;   // ada query yang lebih baru
            }
        }

        const pages = matchPages(q);
        if (pages.length) groups.push({ label: q ? 'Halaman' : 'Pintasan', items: pages });
        render(groups);
    }

    // Buka: tombol desktop, tombol mobile
    document.addEventListener('click', e => {
        if (e.target.closest('#cmdk-trigger, [data-cmdk-open]')) {
            e.preventDefault();
            toggle();
            return;
        }
        const link = e.target.closest('#cmdk-results .cmdk-item');
        if (link) {
            e.preventDefault();
            location.assign(link.href);
        }
    });

    // Shortcut global + navigasi keyboard di dalam input
    document.addEventListener('keydown', e => {
        if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
            e.preventDefault();
            toggle();
            return;
        }
        if (e.target.id !== 'cmdk-input') return;

        if (e.key === 'ArrowDown') { e.preventDefault(); setActive(active + 1); }
        else if (e.key === 'ArrowUp') { e.preventDefault(); setActive(active - 1); }
        else if (e.key === 'Enter' && items[active]) { e.preventDefault(); location.assign(items[active].href); }
    });

    // Ketik (debounce 200ms)
    document.addEventListener('input', e => {
        if (e.target.id !== 'cmdk-input') return;
        clearTimeout(timer);
        timer = setTimeout(() => search(e.target.value), 200);
    });

    document.addEventListener('mouseover', e => {
        const a = e.target.closest('#cmdk-results .cmdk-item');
        if (a) setActive(items.indexOf(a), false);
    });

    // Lifecycle modal
    document.addEventListener('shown.bs.modal', e => {
        if (e.target.id !== 'cmdk-modal') return;
        const input = $('cmdk-input');
        input.focus();
        input.select();
        search(input.value);
    });
    document.addEventListener('hidden.bs.modal', e => {
        if (e.target.id !== 'cmdk-modal') return;
        ctrl?.abort();
        clearTimeout(timer);
        $('cmdk-input').value = '';
    });
})();