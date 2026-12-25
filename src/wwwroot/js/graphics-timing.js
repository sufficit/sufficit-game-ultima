// On-screen measurement of the Sufficit.Graphics scene (?gpuTiming=1): a small panel over the game with the frame rate,
// the time each side takes and a button that copies the report, so a player can send it without the browser console.
const number = (value) => Number.isFinite(value) ? value.toFixed(1) : 'n/d';

// Page frames the percentile covers: ten seconds at 60 Hz.
const WINDOW = 600;

// The interval 95% of the frames stay within (nearest rank); null before the first one.
export function frameP95(intervals) {
    const sorted = intervals.filter(Number.isFinite).sort((a, b) => a - b);
    return sorted.length ? sorted[Math.ceil(sorted.length * .95) - 1] : null;
}

// The report of one statistics sample; page holds what the browser itself knows.
export function timingReport(stats, page = {}) {
    if (!stats) return 'Aguardando o primeiro quadro…';
    const passes = Object.entries(stats.passes ?? {}).sort((a, b) => b[1] - a[1])
        .map(([name, ms]) => `${name} ${number(ms)}`).join(', ');
    return [
        `Placa: ${stats.adapter || 'n/d'}`,
        `Quadros/s: ${number(stats.fps)} (página ${number(page.fps)})`,
        `Intervalo entre quadros da cena, ms: p95 ${number(stats.frameP95Ms)} em ${stats.frameCount ?? 0} quadros`,
        `Intervalo entre quadros da página, ms: p95 ${number(page.p95)} em ${page.frames ?? 0} quadros`,
        `Tempo por quadro, ms: C# ${number(stats.csharpMs)} | envio ${number(stats.encodeMs)} | placa ${number(stats.gpuMs)}`,
        `Etapas da placa, ms: ${passes || 'n/d'}`,
        `Tela: ${page.width}x${page.height}, escala ${number(page.ratio)}, desenho ${number(stats.pixelRatio)}`,
        `Cena: ${stats.draws} desenhos, ${stats.chunks} blocos, ${stats.grass}+${stats.lawn} gramas, ${stats.placements} objetos, sombras ${stats.shadowPassEnabled ? 'sim' : 'não'}`,
    ].join('\n');
}

// Shows the panel over the page and refreshes it once a second; returns the function that removes it.
export function showTiming(canvas, readStats) {
    const panel = document.createElement('div'), text = document.createElement('pre'), copy = document.createElement('button');
    panel.id = 'graphics-timing';
    panel.style.cssText = 'position:fixed;left:8px;bottom:8px;z-index:2147483647;max-width:min(560px,calc(100vw - 16px));padding:8px;background:#000c;color:#fff;font:12px/1.4 monospace;border-radius:6px';
    text.style.cssText = 'margin:0 0 6px;white-space:pre-wrap;user-select:text';
    copy.type = 'button';
    copy.textContent = 'Copiar medição';
    copy.addEventListener('click', async () => {
        try { await navigator.clipboard.writeText(text.textContent); copy.textContent = 'Copiado'; }
        catch { copy.textContent = 'Selecione o texto e copie'; }
        setTimeout(() => { copy.textContent = 'Copiar medição'; }, 2000);
    });
    panel.append(text, copy);
    document.body.append(panel);
    text.textContent = timingReport(null);
    let frames = 0, since = performance.now(), waiting = false, request = 0, last = 0;
    const intervals = [];
    const count = (now) => {
        // A hidden page draws nothing: the gap until it returns is not a slow frame.
        if (last && !document.hidden) intervals.push(now - last);
        if (intervals.length > WINDOW) intervals.shift();
        last = document.hidden ? 0 : now;
        frames++;
        request = requestAnimationFrame(count);
    };
    const visibility = () => { last = 0; };
    document.addEventListener('visibilitychange', visibility);
    request = requestAnimationFrame(count);
    const timer = setInterval(async () => {
        const now = performance.now(), fps = frames * 1000 / (now - since);
        [frames, since] = [0, now];
        // A slow worker answers late: one question at a time, so measuring does not add to the load.
        if (waiting) return;
        waiting = true;
        try {
            text.textContent = timingReport(await readStats(),
                { fps, p95: frameP95(intervals), frames: intervals.length, width: canvas.clientWidth, height: canvas.clientHeight, ratio: globalThis.devicePixelRatio || 1 });
        } finally { waiting = false; }
    }, 1000);
    return () => { clearInterval(timer); cancelAnimationFrame(request); document.removeEventListener('visibilitychange', visibility); panel.remove(); };
}
