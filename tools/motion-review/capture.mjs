// Purpose: record the Ultima player avatar from a fixed side/front probe camera on a fixed simulation step.
// Usage: node capture.mjs <side|front|quarter> <outdir> [extra-query, e.g. '&outfit=hoodie']; then ffmpeg on the frames (for example the `tile` filter for a contact sheet).
//        PLAYWRIGHT_ROOT, CHROME_PATH and ULTIMA_SITE are optional. Real GPU flags are set; frames are 1/30 s of simulated time.
// Last modified: 2026-11-30
import { createRequire } from 'node:module';
import fs from 'node:fs';
const require = createRequire(process.env.PLAYWRIGHT_ROOT ? process.env.PLAYWRIGHT_ROOT + '/' : import.meta.url);
const { chromium } = require('playwright');
const [view = 'side', out = './side', extra = ''] = process.argv.slice(2);
fs.mkdirSync(out, { recursive: true });
const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || '/usr/bin/google-chrome', headless: true,
  args: ['--headless=new', '--no-sandbox', '--enable-features=Vulkan', '--use-angle=vulkan', '--ignore-gpu-blocklist', '--enable-unsafe-swiftshader'] });
const page = await browser.newPage({ viewport: { width: 960, height: 720 } });
page.on('pageerror', e => console.log('pageerror', String(e).slice(0, 200)));
await page.goto((process.env.ULTIMA_SITE || 'https://sufficit.github.io/sufficit-game-ultima/') + '?live=0&rede=0&api=http%3A%2F%2F127.0.0.1%3A19999&render=main&gpu=0' + extra, { waitUntil: 'load', timeout: 120000 });
for (let i = 0; ; i++) {
  const st = await page.evaluate(async () => { try { return (await globalThis.game?.models?.status?.()) ?? null; } catch { return null; } });
  if (st?.skinPreview === 'ready' && st.queue === 0) break;
  if (i > 300) { await page.screenshot({ path: out + '/timeout.png' }); throw new Error('game did not load: ' + JSON.stringify(st)); }
  await page.waitForTimeout(1000);
}
console.log("build", await page.locator("meta[name=ultima-build]").getAttribute("content"), await page.evaluate(() => [location.href, typeof BABYLON, navigator.gpu ? "gpu" : "nogpu"]), page.workers().length, page.frames().length);
await page.evaluate(() => { game.weather.set('clear'); game.syncWorldTime(Date.UTC(2026, 5, 21, 12, 0, 0)); });
await page.waitForTimeout(5000);
console.log('sky', JSON.stringify(await page.evaluate(() => game.skyStatus())).slice(0, 120));
await page.evaluate(view => {
  const scene = BABYLON.EngineStore.LastCreatedScene, player = scene.getTransformNodeByName('player');
  const cam = new BABYLON.FreeCamera('probe', new BABYLON.Vector3(0, 2, 0), scene);
  cam.minZ = .05; cam.fov = .55;
  Object.defineProperty(scene, 'activeCamera', { get: () => cam, set() {}, configurable: true });
  globalThis.ultimaFixedStep = 1 / 60;
  const P = globalThis.probe = { frame: 0, shots: [], dir: null, last: null, recording: false, renderer: scene.getEngine().getGlInfo?.().renderer };
  const canvas = scene.getEngine().getRenderingCanvas();
  scene.onBeforeRenderObservable.add(() => {
    const p = player.position;
    if (P.last && !P.locked) { const dx = p.x - P.last.x, dz = p.z - P.last.z, l = Math.hypot(dx, dz); if (l > .01) P.dir = { x: dx / l, z: dz / l }; }
    P.last = { x: p.x, z: p.z };
    const d = P.dir ?? { x: 0, z: 1 }, t = new BABYLON.Vector3(p.x, p.y + .95, p.z);
    const o = view === 'front' ? { x: d.x * 4.2, z: d.z * 4.2 } : view === 'quarter' ? { x: (d.x - d.z) * 3, z: (d.z + d.x) * 3 } : { x: -d.z * 4.4, z: d.x * 4.4 };
    cam.position.set(t.x + o.x, t.y + .15, t.z + o.z); cam.setTarget(t);
  });
  scene.onAfterRenderObservable.add(() => { P.frame++; if (P.recording && P.frame % 2 === 0) P.shots.push(canvas.toDataURL('image/jpeg', .82)); });
}, view);
const frame = () => page.evaluate(() => probe.frame);
const until = async n => { for (;;) { if (await frame() >= n) return; await page.waitForTimeout(15); } };
await page.locator('canvas').first().click({ position: { x: 480, y: 360 } }).catch(() => {});
// Find the walking direction once, then lock the probe camera to it and return to the start.
let f0 = await frame(); await page.keyboard.down('w'); await until(f0 + 40); await page.keyboard.up('w'); await until(f0 + 100);
await page.evaluate(() => { probe.locked = true; probe.recording = true; });
const marks = [];
const step = async (label, frames, down = [], up = []) => { marks.push([label, (await page.evaluate(() => probe.shots.length))]); for (const k of down) await page.keyboard.down(k); for (const k of up) await page.keyboard.up(k); await until(await frame() + frames); };
await step('idle', 60);
await step('walk', 240, ['w']);
await step('run', 180, ['Shift']);
await step('walk2', 60, [], ['Shift']);
await step('turn', 120, ['d']);
await step('straight', 60, [], ['d']);
await step('reverse', 120, ['s'], ['w']);
await step('stop', 90, [], ['s']);
await step('walk3', 60, ['w']);
await step('jump', 120, ['Space']);
await step('land', 60, [], ['Space']);
await step('end', 90, [], ['w']);
const info = await page.evaluate(() => ({ n: probe.shots.length, renderer: probe.renderer, dir: probe.dir }));
console.log(JSON.stringify({ info, marks }));
for (let i = 0; i < info.n; i += 20) {
  const part = await page.evaluate(([a, b]) => probe.shots.slice(a, b), [i, i + 20]);
  part.forEach((d, k) => fs.writeFileSync(`${out}/f${String(i + k).padStart(4, '0')}.jpg`, Buffer.from(d.split(',')[1], 'base64')));
}
fs.writeFileSync(`${out}/marks.json`, JSON.stringify(marks));
await browser.close();
