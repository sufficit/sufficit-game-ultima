import assert from 'node:assert/strict';
import test from 'node:test';
import { performanceReport, reportPerformance, telemetryEnabled } from '../src/wwwroot/js/graphics-telemetry.js';

const build = '88cdde8a';
const stats = (fps, csharpMs) => ({ adapter: 'intel gen-9', fps, csharpMs, encodeMs: 1, gpuMs: 28, passes: { output: 17 }, draws: 353, shadowPassEnabled: false });

test('only a published build in a player browser reports, unless the address says otherwise', () => {
    const page = (search, hostname = 'sufficit.github.io') => ({ search, hostname });
    assert.equal(telemetryEnabled(build, page(''), false), true);
    assert.equal(telemetryEnabled(build, page('?telemetry=0'), false), false);
    assert.equal(telemetryEnabled('dev', page('?telemetry=1'), false), false);
    assert.equal(telemetryEnabled(build, page('', 'localhost'), false), false);
    assert.equal(telemetryEnabled(build, page(''), true), false);
    assert.equal(telemetryEnabled(build, page('?telemetry=1', 'localhost'), true), true);
});

test('a report keeps the medians and the worst stall', () => {
    const report = performanceReport([stats(33, 2), stats(0.2, 956), stats(34, 2.2)].map((entry) => ({ stats: entry, pageFps: 32 })), { build });
    assert.equal(report.fps, 33);
    assert.equal(report.minFps, 0.2);
    assert.equal(report.csharpMs, 2.2);
    assert.equal(report.maxCsharpMs, 956);
    assert.deepEqual(report.passes, { output: 17 });
});

test('reports are retried after a failure and stop when the server lacks the route', async (t) => {
    const saved = {};
    let now = 0;
    const answers = [503, 201, 201, 404], sent = [];
    const fakes = {
        document: { hidden: false }, requestAnimationFrame: () => 1, cancelAnimationFrame() {},
        fetch: async (url, options) => { sent.push({ url, body: JSON.parse(options.body) }); return { status: answers.shift() }; },
    };
    for (const [name, value] of Object.entries(fakes)) { saved[name] = globalThis[name]; globalThis[name] = value; }
    t.mock.timers.enable({ apis: ['setInterval'] });
    t.mock.method(performance, 'now', () => now);
    t.after(() => Object.assign(globalThis, saved));
    const advance = async (seconds) => {
        for (let i = 0; i < seconds; i += 5) {
            now += 5000;
            t.mock.timers.tick(5000);
            for (let turn = 0; turn < 20; turn++) await Promise.resolve();
        }
    };
    reportPerformance({ clientWidth: 1536, clientHeight: 730 }, async () => stats(33, 2), { api: 'https://api.test/', build });
    await advance(25);
    assert.equal(sent.length, 0);
    await advance(5);
    assert.equal(sent.length, 1);
    assert.equal(sent[0].url, 'https://api.test/v1/analytics/performance');
    await advance(60);
    assert.equal(sent.length, 3);
    assert.deepEqual(sent[1].body, sent[0].body);
    await advance(60);
    assert.equal(sent.length, 4);
    await advance(120);
    assert.equal(sent.length, 4);
});
