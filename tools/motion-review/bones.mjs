// Purpose: sample the bones of the rendered (skinned) Ultima avatar while idle, walking and running, on a fixed step.
// Usage: OUT_DIR=<dir> node bones.mjs   (then node gait.mjs <dir>); PLAYWRIGHT_ROOT, CHROME_PATH and ULTIMA_SITE are optional
// Last modified: 2026-11-30
import { createRequire } from 'node:module';
const require = createRequire(process.env.PLAYWRIGHT_ROOT ? process.env.PLAYWRIGHT_ROOT + '/' : import.meta.url);
const { chromium } = require('playwright');
const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || '/usr/bin/google-chrome', headless: true, args: ['--headless=new','--no-sandbox','--enable-features=Vulkan','--use-angle=vulkan','--ignore-gpu-blocklist','--enable-unsafe-swiftshader'] });
const page = await browser.newPage({ viewport: { width: 640, height: 480 } });
await page.goto((process.env.ULTIMA_SITE || 'https://sufficit.github.io/sufficit-game-ultima/') + '?live=0&rede=0&api=http%3A%2F%2F127.0.0.1%3A19999&render=main&gpu=0', { waitUntil: 'load', timeout: 120000 });
for (let i = 0; i < 300; i++) { const st = await page.evaluate(async () => { try { return await game.models.status(); } catch { return null; } }); if (st?.skinPreview === 'ready' && st.queue === 0) break; await page.waitForTimeout(1000); }
console.log(JSON.stringify(await page.evaluate(() => { const s = BABYLON.EngineStore.LastCreatedScene; return s.skeletons.map(k => ({ name: k.name, bones: k.bones.length, sample: k.bones.map(b => b.name).join(' ').slice(0, 700) })); })).slice(0, 2500));
await page.evaluate(() => {
  const scene = BABYLON.EngineStore.LastCreatedScene, root = scene.getTransformNodeByName('player');
  globalThis.ultimaFixedStep = 1 / 60;
  const sk = scene.skeletons.slice().sort((a, b) => b.bones.length - a.bones.length)[0];
  const mesh = scene.meshes.find(m => m.skeleton === sk);
  const find = re => sk.bones.find(b => re.test(b.name));
  const B = { pelvis: find(/pelvis|hips/i), thighR: sk.bones.find(b => b.name === 'thigh_r'), calfR: sk.bones.find(b => b.name === 'calf_r'), footR: sk.bones.find(b => b.name === 'foot_r'), upperarmR: sk.bones.find(b => b.name === 'upperarm_r'), handR: sk.bones.find(b => b.name === 'hand_r'), clavL: sk.bones.find(b => b.name === 'clavicle_l'), clavR: sk.bones.find(b => b.name === 'clavicle_r'), thighL: find(/(thigh|upleg|upperleg).*(l|left)$|^(l|left).*(thigh|upleg)|thigh_l|upperleg_l/i), calfL: find(/(calf|shin|lowerleg|leg).*_l$|calf_l|lowerleg_l|(calf|shin).*left/i), footL: find(/foot.*(_l|left)$|foot_l/i), head: find(/^head$|head/i), spine: find(/spine_03|spine2|chest|spine/i), upperarmL: find(/upperarm_l|(upperarm|arm).*left|shoulder.*l$/i), handL: find(/hand_l|hand.*left/i) };
  const M = globalThis.bm = { on: false, rows: [], found: Object.fromEntries(Object.entries(B).map(([k, v]) => [k, v?.name ?? null])), skeleton: sk.name, mesh: mesh?.name };
  const wp = b => { const p = b.getAbsolutePosition(mesh); return [p.x, p.y, p.z]; };
  scene.onAfterRenderObservable.add(() => { if (!M.on) return; const r = { root: [root.position.x, root.position.y, root.position.z] }; for (const [k, b] of Object.entries(B)) if (b) r[k] = wp(b); M.rows.push(r); });
});
console.log(JSON.stringify(await page.evaluate(() => [bm.found, bm.skeleton, bm.mesh])));
await page.locator('canvas').first().click({ position: { x: 320, y: 240 } }).catch(() => {});
for (const [label, keys] of [['idle', []], ['walk', ['w']], ['run', ['Shift', 'w']]]) {
  for (const k of keys) await page.keyboard.down(k);
  await page.waitForTimeout(1500);
  await page.evaluate(() => { bm.rows = []; bm.on = true; });
  for (;;) { if (await page.evaluate(() => bm.rows.length) >= 180) break; await page.waitForTimeout(20); }
  const rows = await page.evaluate(() => { bm.on = false; return bm.rows; });
  for (const k of keys) await page.keyboard.up(k);
  await page.waitForTimeout(1500);
  (await import('node:fs')).writeFileSync(`${process.env.OUT_DIR || '.'}/rows-${label}.json`, JSON.stringify(rows));
  console.log('saved', label, rows.length, 'frames');   // analyse with gait.mjs: the root node bobs, so heights relative to it mislead
}
await browser.close();
