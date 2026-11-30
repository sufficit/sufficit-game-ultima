import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { runInNewContext } from 'node:vm';

const source = readFileSync(new URL('../src/wwwroot/js/game-path-effects.js', import.meta.url), 'utf8');
const defaults = { intensity: .42, spread: .38, variation: .65 };

test('footstep dust settings are bounded, partial, and persist across reloads', () => {
    const values = new Map();
    const context = {
        localStorage: { getItem: key => values.get(key), setItem: (key, value) => values.set(key, value) }
    };
    const calls = [];
    runInNewContext(source, context);
    const dust = context.UltimaPathEffects.dustControls((name, args) => calls.push([name, { ...args[0] }]));
    assert.deepEqual({ ...dust.get() }, defaults);
    assert.deepEqual({ ...dust.set({ intensity: -.2, spread: 5, variation: NaN, other: 4 }) },
        { intensity: 0, spread: 1.5, variation: .65 });
    assert.deepEqual(calls.at(-1), ['setDustSettings', { intensity: 0, spread: 1.5, variation: .65 }]);
    dust.get().spread = 0;
    runInNewContext(source, context);
    const reloaded = context.UltimaPathEffects.dustControls(() => {});
    assert.deepEqual({ ...reloaded.get() }, { intensity: 0, spread: 1.5, variation: .65 });
    assert.deepEqual({ ...dust.reset() }, defaults);
    assert.deepEqual(calls.at(-1), ['setDustSettings', defaults]);
});
