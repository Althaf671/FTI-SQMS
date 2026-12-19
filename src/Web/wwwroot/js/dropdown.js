(() => {
    if (window.__appDropdownInit) return;
    window.__appDropdownInit = true;

    document.addEventListener('click', (e) => {
        const item = e.target.closest('.app-dropdown__item');
        if (!item) return;

        const root = item.closest('.app-dropdown');
        if (!root) return;

        const value = item.dataset.value ?? '';
        const label = item.dataset.label ?? '';
        const hidden = root.querySelector('.app-dropdown__input');
        const textEl = root.querySelector('.app-dropdown__trigger-text');

        if (hidden) {
            hidden.value = value;
            hidden.dispatchEvent(new Event('change', { bubbles: true }));
        }

        if (textEl) {
            textEl.textContent = label || root.dataset.placeholder || 'Pilih opsi';
            textEl.classList.toggle('is-placeholder', !value);
        }

        root.querySelectorAll('.app-dropdown__item').forEach((el) => {
            el.classList.toggle('is-selected', el === item);
        });

        const trigger = root.querySelector('.app-dropdown__trigger');
        if (trigger && window.bootstrap) {
            bootstrap.Dropdown.getOrCreateInstance(trigger).hide();
        }
    });

    document.addEventListener('input', (e) => {
        const search = e.target.closest('.app-dropdown__search');
        if (!search) return;

        const root = search.closest('.app-dropdown');
        if (!root) return;

        const query = search.value.trim().toLowerCase();
        const items = root.querySelectorAll('.app-dropdown__item');
        let visibleCount = 0;

        items.forEach((item) => {
            const haystack = (item.dataset.search ?? '').toLowerCase();
            const match = !query || haystack.includes(query);
            item.classList.toggle('d-none', !match);
            if (match) visibleCount++;
        });

        const emptyEl = root.querySelector('.app-dropdown__empty');
        if (emptyEl) {
            emptyEl.classList.toggle('d-none', visibleCount > 0);
        }
    });

    document.addEventListener('shown.bs.dropdown', (e) => {
        const root = e.target.closest('.app-dropdown');
        const search = root?.querySelector('.app-dropdown__search');
        if (search) {
            search.value = '';
            search.dispatchEvent(new Event('input', { bubbles: true }));
            search.focus();
        }
    });
})();
