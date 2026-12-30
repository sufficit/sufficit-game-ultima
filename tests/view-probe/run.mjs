// Opens the probe in the installed Chrome and prints its result. Usage: node tests/view-probe/run.mjs <chrome>
import { spawn } from 'node:child_process';
import { mkdtempSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const page = new URL('index.html', import.meta.url).href;
const profile = mkdtempSync(join(tmpdir(), 'view-probe-'));
const chrome = spawn(process.argv[2], ['--headless=new', '--no-sandbox', '--remote-debugging-port=9333',
  '--enable-unsafe-swiftshader', `--user-data-dir=${profile}`, page], { stdio: 'ignore' });
const pause = (ms) => new Promise((done) => setTimeout(done, ms));
let result;
try {
  let target;
  for (let i = 0; i < 60 && !target; i++) {
    await pause(500);
    const list = await fetch('http://127.0.0.1:9333/json').then((r) => r.json()).catch(() => []);
    target = list.find((one) => one.type === 'page' && one.url === page);
  }
  if (!target) throw new Error('Chrome did not open the probe');
  const socket = new WebSocket(target.webSocketDebuggerUrl);
  await new Promise((done, fail) => { socket.onopen = done; socket.onerror = fail; });
  let id = 0;
  const read = () => new Promise((done) => {
    const mine = ++id;
    socket.onmessage = ({ data }) => { const m = JSON.parse(data); if (m.id === mine) done(m.result?.result?.value); };
    socket.send(JSON.stringify({ id: mine, method: 'Runtime.evaluate', params: { expression: 'JSON.stringify(window.result ?? null)', returnByValue: true } }));
  });
  for (let i = 0; i < 300 && !result; i++) { await pause(1000); result = JSON.parse(await read() ?? 'null'); }
  socket.close();
} finally { chrome.kill(); }
console.log('VIEW_PROBE ' + JSON.stringify(result ?? null));
process.exit(result && !result.error ? 0 : 1);
