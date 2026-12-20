(() => {
    const canvas = document.getElementById('mlWorkflowCanvas');
    const svg = document.getElementById('mlWorkflowSvg');
    if (!canvas || !svg) return;

    const ANIM_FLAG_KEY = 'fti_ml_animate_retrain';

    const EDGES = [
        ['node-source', 'node-worker'],
        ['node-worker', 'node-trainer'],
        ['node-trainer', 'node-output']
    ];

    const DEFAULT_POSITIONS = {
        'node-source': { left: 28, top: 96 },
        'node-worker': { left: 295, top: 96 },
        'node-trainer': { left: 562, top: 96 },
        'node-output': { left: 829, top: 96 }
    };

    let state = window.__ML_WORKFLOW_INITIAL__ || {
        isTrained: false,
        sampleCount: 0,
        meanAbsoluteError: 0,
        rootMeanSquaredError: 0,
        lastTrainedAt: null,
        currentStage: 'ColdStart',
        nextRunAtUtc: null
    };

    let isAnimating = false;
    let animTimers = [];

    function clearNodeStates() {
        canvas.querySelectorAll('.ml-drag-node').forEach((n) => {
            n.classList.remove('is-current', 'is-processing');
        });
    }

    function drawEdges() {
        const rect = canvas.getBoundingClientRect();
        svg.setAttribute('viewBox', `0 0 ${rect.width} ${rect.height}`);

        let paths = `<defs>
            <marker id="ml-arrowhead" markerWidth="8" markerHeight="6" refX="7" refY="3" orient="auto">
                <polygon points="0 0, 8 3, 0 6" fill="#94a3b8" />
            </marker>
        </defs>`;

        EDGES.forEach(([fromId, toId]) => {
            const fromEl = document.getElementById(fromId);
            const toEl = document.getElementById(toId);
            if (!fromEl || !toEl) return;

            const x1 = fromEl.offsetLeft + fromEl.offsetWidth / 2;
            const y1 = fromEl.offsetTop + fromEl.offsetHeight / 2;
            const x2 = toEl.offsetLeft + toEl.offsetWidth / 2;
            const y2 = toEl.offsetTop + toEl.offsetHeight / 2;

            const cx = (x1 + x2) / 2;
            paths += `<path d="M ${x1} ${y1} C ${cx} ${y1}, ${cx} ${y2}, ${x2} ${y2}"
                            fill="none" stroke="#94a3b8" stroke-width="2"
                            stroke-dasharray="5 4" marker-end="url(#ml-arrowhead)" />`;
        });

        svg.innerHTML = paths;
    }

    function initDrag() {
        const nodes = canvas.querySelectorAll('.ml-drag-node');
        nodes.forEach((node) => {
            let startX = 0, startY = 0, origLeft = 0, origTop = 0, dragging = false;

            node.addEventListener('pointerdown', (e) => {
                dragging = true;
                startX = e.clientX;
                startY = e.clientY;
                origLeft = node.offsetLeft;
                origTop = node.offsetTop;
                node.setPointerCapture(e.pointerId);
            });

            node.addEventListener('pointermove', (e) => {
                if (!dragging) return;
                const dx = e.clientX - startX;
                const dy = e.clientY - startY;
                const maxLeft = canvas.clientWidth - node.offsetWidth - 8;
                const maxTop = canvas.clientHeight - node.offsetHeight - 8;
                node.style.left = `${Math.max(8, Math.min(maxLeft, origLeft + dx))}px`;
                node.style.top = `${Math.max(8, Math.min(maxTop, origTop + dy))}px`;
                drawEdges();
            });

            node.addEventListener('pointerup', (e) => {
                dragging = false;
                try { node.releasePointerCapture(e.pointerId); } catch { }
            });
        });

        document.getElementById('wfResetLayoutBtn')?.addEventListener('click', () => {
            Object.entries(DEFAULT_POSITIONS).forEach(([id, pos]) => {
                const el = document.getElementById(id);
                if (el) {
                    el.style.left = `${pos.left}px`;
                    el.style.top = `${pos.top}px`;
                }
            });
            drawEdges();
        });
    }

    function applyIdleNodeHighlight() {
        clearNodeStates();
        const workerLabel = document.getElementById('nodeWorkerStatus');
        if (workerLabel) workerLabel.textContent = 'Posisi saat ini';

        if (!state.isTrained || (state.sampleCount ?? 0) < 20) {
            document.getElementById('node-source')?.classList.add('is-current');
        } else {
            document.getElementById('node-worker')?.classList.add('is-current');
        }
    }

    function playRetrainSequence() {
        animTimers.forEach((id) => clearTimeout(id));
        animTimers = [];
        isAnimating = true;

        // 0s - 2s: Box 2 (Worker) kuning warning "Memproses worker..."
        clearNodeStates();
        const workerNode = document.getElementById('node-worker');
        const workerLabel = document.getElementById('nodeWorkerStatus');
        if (workerLabel) workerLabel.textContent = 'Memproses worker...';
        workerNode?.classList.add('is-processing');

        // 2s - 7s (5 detik): Box 3 (Trainer) kuning warning "Melatih model..."
        animTimers.push(setTimeout(() => {
            clearNodeStates();
            const trainerNode = document.getElementById('node-trainer');
            const trainerLabel = document.getElementById('nodeTrainerStatus');
            if (trainerLabel) trainerLabel.textContent = 'Melatih model...';
            trainerNode?.classList.add('is-processing');
        }, 2000));

        // 7s - 10s (3 detik): Box 4 (Inference) hijau aktif "Model aktif & hot-swap"
        animTimers.push(setTimeout(() => {
            clearNodeStates();
            const outputNode = document.getElementById('node-output');
            const outputLabel = document.getElementById('nodeOutputStatus');
            if (outputLabel) outputLabel.textContent = 'Model aktif & hot-swap';
            outputNode?.classList.add('is-current');
        }, 7000));

        // 10s+: Kembali ke Box 2 (atau Box 1 jika sampel < 20)
        animTimers.push(setTimeout(() => {
            isAnimating = false;
            applyIdleNodeHighlight();
        }, 10000));
    }

    function updateRealTimeMetrics(next) {
        state = { ...state, ...next };

        const sampleCount = state.sampleCount ?? 0;
        const sampleEl = document.getElementById('nodeSampleCount');
        if (sampleEl) sampleEl.textContent = sampleCount;

        const outSamples = document.getElementById('outSamples');
        if (outSamples) outSamples.textContent = `${sampleCount} / 20`;

        const outStatus = document.getElementById('outStatus');
        if (outStatus) outStatus.textContent = state.isTrained ? 'Aktif (FastForest)' : 'Cold-Start';

        const maeEl = document.getElementById('nodeMae');
        if (maeEl) maeEl.textContent = state.isTrained ? `${Number(state.meanAbsoluteError || 0).toFixed(2)}m` : '-';

        const sideMae = document.getElementById('sideMaeRmse');
        if (sideMae) {
            sideMae.textContent = state.isTrained
                ? `${Number(state.meanAbsoluteError || 0).toFixed(2)} / ${Number(state.rootMeanSquaredError || 0).toFixed(2)} mnt`
                : '-';
        }

        const outLastTrained = document.getElementById('outLastTrained');
        if (outLastTrained && state.lastTrainedAt) {
            outLastTrained.textContent = new Date(state.lastTrainedAt).toLocaleTimeString('id-ID', { hour12: false }) + ' WIB';
        }

        const triggerBtn = document.getElementById('wfTriggerNowBtn');
        if (triggerBtn) triggerBtn.disabled = sampleCount < 20;

        const badge = document.getElementById('wfStatusBadge');
        const badgeText = document.getElementById('wfStatusText');
        if (badge && badgeText) {
            badge.className = `badge rounded-pill d-inline-flex align-items-center gap-1 ${state.isTrained ? 'bg-success-subtle text-success-emphasis' : 'bg-info-subtle text-info-emphasis'} fw-medium`;
            badgeText.textContent = state.isTrained ? 'Prediksi Aktif' : 'Mode Awal';
        }

        if (!isAnimating) {
            applyIdleNodeHighlight();
        }
    }

    function updateCountdown() {
        const el1 = document.getElementById('nodeCountdown');
        const el2 = document.getElementById('sideCountdown');
        if (!state.nextRunAtUtc) {
            if (el1) el1.textContent = '--:--';
            if (el2) el2.textContent = '--:--';
            return;
        }
        const diffSec = Math.max(0, Math.floor((new Date(state.nextRunAtUtc).getTime() - Date.now()) / 1000));
        const mins = String(Math.floor(diffSec / 60)).padStart(2, '0');
        const secs = String(diffSec % 60).padStart(2, '0');
        const formatted = `${mins}:${secs}`;
        if (el1) el1.textContent = formatted;
        if (el2) el2.textContent = formatted;
    }

    document.getElementById('wfTriggerNowForm')?.addEventListener('submit', () => {
        try { sessionStorage.setItem(ANIM_FLAG_KEY, '1'); } catch { }
    });

    initDrag();
    updateRealTimeMetrics(state);
    drawEdges();
    updateCountdown();
    setInterval(updateCountdown, 1000);
    window.addEventListener('resize', drawEdges);

    try {
        if (sessionStorage.getItem(ANIM_FLAG_KEY) === '1') {
            sessionStorage.removeItem(ANIM_FLAG_KEY);
            playRetrainSequence();
        }
    } catch { }

    if (window.signalR) {
        const conn = new signalR.HubConnectionBuilder()
            .withUrl('/hubs/queue')
            .withAutomaticReconnect()
            .build();

        conn.on('MlPipelineUpdated', (metrics) => {
            const stage = (metrics?.currentStage || '').toLowerCase();
            updateRealTimeMetrics(metrics);
            updateCountdown();
            if ((stage === 'loadingdata' || stage === 'training') && !isAnimating) {
                playRetrainSequence();
            }
        });

        conn.start()
            .then(() => conn.invoke('JoinMlMonitorGroup'))
            .catch(console.error);
    }
})();
