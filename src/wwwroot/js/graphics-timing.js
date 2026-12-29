// On-screen measurement of the Sufficit.Graphics scene (?gpuTiming=1): a small panel over the game with the frame rate,
// the time each side takes and a button that copies the report, so a player can send it without the browser console.
const number = (value) => Number.isFinite(value) ? value.toFixed(1) : 'n/d';

const PARTS = { player: 'jogador', characters: 'personagens', terrain: 'terreno', grass: 'grama', effects: 'efeitos', camera: 'câmera',
    crowd: 'multidão', light: 'luz', labels: 'rótulos' };

// What a frame does for the ground, whether or not it builds a block.
const TERRAIN = { window: 'janela', start: 'início', heights: 'alturas', colours: 'cores', blend: 'mistura', build: 'bloco' };

// What the frame that builds a block of ground does.
const CHUNK = { surface: 'relevo', material: 'pintura', mesh: 'malha', excavation: 'escavação', grass: 'grama' };

// The layers of grass around the player.
const COVER = { near: 'perto', lawn: 'gramado', far: 'longe' };

// Stages of the frame the renderer builds in C#.
const BUILD = { scene: 'cena', world: 'posições', collect: 'coleta', objects: 'objetos', culling: 'recorte', shadows: 'sombras', lights: 'luzes', packet: 'pacote' };

// What the frames that had to wait were waiting for.
const WAIT = { start: 'início', callback: 'jogo', environment: 'ambiente', reload: 'recarga', textures: 'texturas', materials: 'materiais',
    meshes: 'malhas', pipelines: 'pipelines', other: 'outros' };

// What rebuilding the draw lists was spent on.
const REBUILD = { resources: 'recursos', release: 'liberação', sets: 'conjuntos na placa', parts: 'lista de desenhos' };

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
    // C# time = the game's own update, by part, plus the frame the renderer prepares (and the wait to reach C#).
    const parts = Object.entries(stats.advance ?? {}).sort((a, b) => b[1] - a[1])
        .map(([name, ms]) => `${PARTS[name] ?? name} ${number(ms)}`).join(', ');
    const build = Object.entries(stats.build ?? {}).sort((a, b) => b[1] - a[1])
        .map(([name, ms]) => `${BUILD[name] ?? name} ${number(ms)}`).join(', ');
    const wait = Object.entries(stats.wait ?? {}).sort((a, b) => b[1] - a[1])
        .map(([name, ms]) => `${WAIT[name] ?? name} ${number(ms)}`).join(', ');
    const rebuild = Object.entries(stats.rebuild ?? {}).sort((a, b) => b[1] - a[1])
        .map(([name, ms]) => `${REBUILD[name] ?? name} ${number(ms)}`).join(', ');
    // A peak that a garbage collection interrupted says so: the pause is not that part's own work.
    const peaks = (values, names, collections) => Object.entries(values ?? {}).sort((a, b) => b[1] - a[1])
        .map(([name, ms]) => `${names[name] ?? name} ${number(ms)}${collections?.[name] ? ` (limpezas de memória: ${collections[name]})` : ''}`).join(', ') || 'n/d';
    const drawing = Number.isFinite(stats.csharpMs) && Number.isFinite(stats.advanceMs) ? Math.max(0, stats.csharpMs - stats.advanceMs) : null;
    return [
        `Placa: ${stats.adapter || 'n/d'}`,
        `Quadros/s: ${number(stats.fps)} (página ${number(page.fps)})`,
        `Intervalo entre quadros da cena, ms: p95 ${number(stats.frameP95Ms)} em ${stats.frameCount ?? 0} quadros`,
        `Intervalo entre quadros da página, ms: p95 ${number(page.p95)} em ${page.frames ?? 0} quadros`,
        `Página ocupada: ${number(page.busy)}% em tarefas longas, maior ${number(page.longest)} ms | atraso de resposta p95 ${number(page.lag)} ms`,
        `Tempo por quadro, ms: C# ${number(stats.csharpMs)} | envio ${number(stats.encodeMs)} | placa (média) ${number(stats.gpuMs)}`,
        `Dentro do C#, ms: jogo ${number(stats.advanceMs)} | preparo do desenho ${number(drawing)} (céu ${number(stats.skyMs)})`,
        `Quadro medido no .NET, ms: ${number(stats.frameMs)} | quadros que esperaram: ${stats.asyncFrames ?? 'n/d'}`,
        `Acumulado desde o início: espera ${number(stats.asyncWaitMs)} ms | reconstruções da cena: ${stats.rebuilds ?? 'n/d'} em ${number(stats.rebuildMs)} ms`,
        `Espera acumulada por motivo, ms: ${wait || 'n/d'}`,
        `Reconstrução acumulada por etapa, ms: ${rebuild || 'n/d'} | busca de mudanças por quadro ${number(stats.scanMs)} ms`,
        `Etapas do jogo, ms: ${parts || 'n/d'}`,
        `Maior quadro recente por etapa do jogo, ms: ${peaks(stats.advancePeak, PARTS, stats.advancePeakCollections)}`,
        `Maior quadro recente por etapa do terreno, ms: ${peaks(stats.terrainPeak, TERRAIN, stats.terrainPeakCollections)}`,
        `Maior quadro recente ao montar um bloco de chão, ms: ${peaks(stats.chunkPeak, CHUNK, stats.chunkPeakCollections)}`,
        `Maior quadro recente por camada de grama, ms: ${peaks(stats.coverPeak, COVER, stats.coverPeakCollections)}`,
        `Etapas do preparo do desenho, ms: ${build || 'n/d'}`,
        `Etapas da placa, ms (média de até 32 quadros medidos): ${passes || 'n/d'}`,
        `Tela: ${page.width}x${page.height}, escala ${number(page.ratio)}, desenho ${number(stats.pixelRatio)}`,
        `Cena: ${stats.draws} desenhos, ${stats.chunks} blocos, ${stats.grass}+${stats.lawn} gramas, ${stats.placements} objetos, ${stats.obstacles ?? 'n/d'} obstáculos, sombras ${stats.shadowPassEnabled ? 'sim' : 'não'}`,
        `Grama perto: ${stats.grassEmpty ?? 'n/d'} blocos vazios, ${stats.grassPending == null ? 'n/d' : stats.grassPending ? 'faltam blocos' : 'completa'} | posição ${number(stats.player?.[0])}, ${number(stats.player?.[1])}`,
    ].join('\n');
}

// Tells a busy page from a page the browser presents late: long tasks and late timers mean its thread is occupied, while
// few page frames without either point at the presentation. read() sums up the time since the previous call.
export function watchPage() {
    const STEP = 50;
    let busy = 0, longest = 0, lags = [], due = performance.now() + STEP, since = performance.now(), observer = null;
    const add = (entries) => { for (const { duration } of entries) { busy += duration; longest = Math.max(longest, duration); } };
    // Browsers without the measurement show n/d instead of an idle page.
    if (globalThis.PerformanceObserver?.supportedEntryTypes?.includes('longtask')) {
        observer = new PerformanceObserver((list) => add(list.getEntries()));
        observer.observe({ type: 'longtask' });
    }
    const timer = setInterval(() => {
        const now = performance.now();
        if (!globalThis.document?.hidden) lags.push(Math.max(0, now - due));
        due = now + STEP;
    }, STEP);
    return {
        read() {
            if (observer) add(observer.takeRecords());
            const now = performance.now();
            const result = { busy: observer ? Math.min(100, busy * 100 / Math.max(1, now - since)) : null, longest: observer ? longest : null, lag: frameP95(lags) };
            [busy, longest, lags, since] = [0, 0, [], now];
            return result;
        },
        stop() { clearInterval(timer); observer?.disconnect(); },
    };
}

// The stick of the measuring walk after some seconds: always full, turning once per lap, so the player walks a wide
// circle that keeps loading ground and leaves any obstacle it meets by itself.
export const WALK_LAP = 40;
export const WALK_LEG = 6;
// With a heading (degrees clockwise from straight ahead) it walks that way for one leg and back for the next, to run
// into one chosen obstacle and leave it again.
export function walkStick(seconds, heading = NaN) {
    if (seconds < 0) return [0, 0];
    if (Number.isFinite(heading)) {
        const way = heading * Math.PI / 180 + (Math.floor(seconds / WALK_LEG) % 2) * Math.PI;
        return [Math.sin(way), Math.cos(way)];
    }
    const angle = seconds * 2 * Math.PI / WALK_LAP;
    return [Math.sin(angle), Math.cos(angle)];
}

// Walks the player without a keyboard (?walk=1), after standing for some seconds; returns the function that stops it.
export function startWalk(sendStick, heading = NaN, wait = 0) {
    const since = performance.now() + wait * 1000;
    const step = () => sendStick(...walkStick((performance.now() - since) / 1000, heading));
    step();
    const timer = setInterval(step, 100);
    return () => { clearInterval(timer); sendStick(0, 0); };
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
    const intervals = [], watch = watchPage();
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
        const load = watch.read();
        // A slow worker answers late: one question at a time, so measuring does not add to the load.
        if (waiting) return;
        waiting = true;
        try {
            text.textContent = timingReport(await readStats(),
                { ...load, fps, p95: frameP95(intervals), frames: intervals.length, width: canvas.clientWidth, height: canvas.clientHeight, ratio: globalThis.devicePixelRatio || 1 });
        } finally { waiting = false; }
    }, 1000);
    return () => { clearInterval(timer); watch.stop(); cancelAnimationFrame(request); document.removeEventListener('visibilitychange', visibility); panel.remove(); };
}
