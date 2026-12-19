(() => {
    const TOOLBAR = [
        ['bold', 'italic', 'underline', 'strike'],
        [{ script: 'sub' }, { script: 'super' }],
        ['link', { header: 2 }, { header: 3 }],
        [{ align: [] }],
        ['blockquote', 'code-block'],
        [{ list: 'bullet' }, { list: 'ordered' }],
        ['clean']
    ];

    function initEditor(textarea) {
        if (textarea.dataset.rtInitialized === 'true' || !window.Quill) return;
        textarea.dataset.rtInitialized = 'true';

        const wrapper = document.createElement('div');
        wrapper.className = 'rt-editor';

        const host = document.createElement('div');
        host.className = 'rt-editor__surface';
        wrapper.appendChild(host);

        textarea.classList.add('d-none');
        textarea.parentNode.insertBefore(wrapper, textarea.nextSibling);

        const quill = new window.Quill(host, {
            theme: 'snow',
            placeholder: textarea.getAttribute('placeholder') || 'Tulis konten di sini...',
            modules: { toolbar: TOOLBAR }
        });

        // Load initial value (JSON { delta, html } or plain text)
        const initial = (textarea.value || '').trim();
        if (initial) {
            if (initial.startsWith('{')) {
                try {
                    const parsed = JSON.parse(initial);
                    if (parsed && parsed.delta) {
                        quill.setContents(parsed.delta);
                    } else if (parsed && parsed.html) {
                        quill.clipboard.dangerouslyPasteHTML(parsed.html);
                    }
                } catch {
                    quill.setText(initial);
                }
            } else {
                quill.setText(initial);
            }
        }

        const sync = () => {
            const plain = quill.getText().trim();
            if (!plain) {
                textarea.value = '';
                return;
            }
            const payload = {
                delta: quill.getContents(),
                html: typeof quill.getSemanticHTML === 'function'
                    ? quill.getSemanticHTML()
                    : quill.root.innerHTML
            };
            textarea.value = JSON.stringify(payload);
        };

        quill.on('text-change', sync);

        const form = textarea.closest('form');
        if (form) {
            form.addEventListener('submit', sync);
        }
    }

    function scan(root = document) {
        if (!window.Quill) return;
        root.querySelectorAll('textarea[data-richtext]').forEach(initEditor);
    }

    if (!window.__rtBound) {
        window.__rtBound = true;
        document.addEventListener('DOMContentLoaded', () => scan());
        document.addEventListener('htmx:afterSettle', () => scan());
        document.addEventListener('shown.bs.offcanvas', e => scan(e.target));
        document.addEventListener('shown.bs.modal', e => scan(e.target));
    }

    scan();
})();
