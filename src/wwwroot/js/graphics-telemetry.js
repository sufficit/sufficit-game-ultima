// Automatic frame timing reports of the Sufficit.Graphics scene: the figures of the ?gpuTiming=1 panel, summed up once
// a minute and sent to the game API (POST /v1/analytics/performance). A report holds measurements only; the session id is
// random, lives in memory and changes on every load. ?telemetry=0 turns it off.
const SAMPLE_MS = 5000, FIRST_REPORT_MS = 30000, REPORT_MS = 60000, MAX_PENDING = 5;

// Whether this page reports: a published build in a player's browser. Local copies and automated browsers stay silent
// (?telemetry=1 insists).
export function telemetryEnabled(build, page = globalThis.location, automated = globalThis.navigator?.webdriver) {
    const choice = new URLSearchParams(page?.search ?? '').get('telemetry');
    if (choice === '0' || !/^[0-9a-f]{7,64}$/i.test(build ?? '')) return false;
    return choice === '1' || (!automated && !/^(localhost|127\.|\[::1\]|0\.0\.0\.0)/.test(page?.hostname ?? ''));
}

const finite = (values) => values.filter(Number.isFinite);

function median(values) {
    const known = finite(values).sort((a, b) => a - b);
    return known.length ? known[known.length >> 1] : null;
}

// One report from the samples of an interval: medians, plus the worst frame rate and C# time, which a median hides.
export function performanceReport(samples, page) {
    const last = samples[samples.length - 1].stats, of = (name) => samples.map(({ stats }) => stats[name]);
    const passes = {};
    for (const name of new Set(samples.flatMap(({ stats }) => Object.keys(stats.passes ?? {}))))
        passes[name] = median(samples.map(({ stats }) => stats.passes?.[name]));
    return {
        ...page, adapter: last.adapter ?? '', shadows: !!last.shadowPassEnabled, samples: samples.length,
        fps: median(of('fps')), pageFps: median(samples.map(({ pageFps }) => pageFps)),
        minFps: Math.min(...finite(of('fps'))), csharpMs: median(of('csharpMs')),
        maxCsharpMs: Math.max(...finite(of('csharpMs'))), encodeMs: median(of('encodeMs')),
        gpuMs: median(of('gpuMs')), passes, pixelRatio: last.pixelRatio, draws: last.draws, chunks: last.chunks,
        grass: last.grass, lawn: last.lawn, placements: last.placements,
    };
}

// Samples the scene and reports until the returned function is called. Never throws into the game.
export function reportPerformance(canvas, readStats, { api, build }) {
    const session = Array.from(crypto.getRandomValues(new Uint8Array(16)), (byte) => byte.toString(16).padStart(2, '0')).join('');
    const started = performance.now(), pending = [];
    let samples = [], frames = 0, since = started, due = started + FIRST_REPORT_MS, waiting = false, stopped = false, request = 0;
    const count = () => { frames++; request = requestAnimationFrame(count); };
    request = requestAnimationFrame(count);

    async function send() {
        while (pending.length && !stopped) {
            const response = await fetch(api.replace(/\/+$/, '') + '/v1/analytics/performance', {
                method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(pending[0]),
                credentials: 'omit', cache: 'no-store', signal: AbortSignal.timeout(10000),
            });
            // A busy or failing server gets the same report at the next interval.
            if (response.status === 429 || response.status >= 500) return;
            pending.shift();
            // A server without the route will not learn it while this page is open.
            if (response.status === 404 || response.status === 405) stop();
        }
    }

    const timer = setInterval(async () => {
        const now = performance.now(), pageFps = frames * 1000 / (now - since);
        [frames, since] = [0, now];
        // A hidden page draws nothing: its figures would say the card is slow.
        if (document.hidden) { samples = []; return; }
        if (waiting) return;
        waiting = true;
        try {
            const stats = await readStats();
            if (stopped) return;
            if (Number.isFinite(stats?.fps)) samples.push({ stats, pageFps });
            if (now < due || !samples.length) return;
            due = now + REPORT_MS;
            pending.push(performanceReport(samples, {
                build, session, uptimeS: Math.round((now - started) / 1000),
                width: canvas.clientWidth, height: canvas.clientHeight, ratio: globalThis.devicePixelRatio || 1,
            }));
            samples = [];
            if (pending.length > MAX_PENDING) pending.shift();
            await send();
        } catch { /* Offline or blocked: the report waits for the next interval. */ }
        finally { waiting = false; }
    }, SAMPLE_MS);

    function stop() {
        stopped = true;
        clearInterval(timer);
        cancelAnimationFrame(request);
    }
    return stop;
}
