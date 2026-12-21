import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { runInNewContext } from 'node:vm';

const script = readFileSync(new URL('../src/wwwroot/js/ai-cpu.js', import.meta.url), 'utf8');

function openTab(storage) {
    const window = { game: {} };
    runInNewContext(script, {
        window, localStorage: storage, URLSearchParams, location: { search: '' }, performance,
        setTimeout, clearTimeout, console,
    });
    return window.game.aiCpu;
}

function browserProfile(values = new Map()) {
    return {
        getItem: (key) => values.get(key) ?? null,
        setItem: (key, value) => values.set(key, String(value)),
        removeItem: (key) => values.delete(key),
    };
}

// Private modes and embedded frames can refuse the storage on every call.
function blockedStorage() {
    const refused = () => { throw new DOMException('The storage is blocked.', 'SecurityError'); };
    return { getItem: refused, setItem: refused, removeItem: refused };
}

test('with the browser storage blocked the local engine still starts, stays off and switches off', async () => {
    const ai = openTab(blockedStorage());
    await ai.init(null);
    const status = ai.status();
    assert.equal(status.state, 'off');
    assert.equal(status.modelKey, 'qwen05tools');
    assert.equal(await ai.setModel('lfm350'), true);
    assert.equal(ai.status().modelKey, 'lfm350');
    assert.equal(ai.resume(), false);
    ai.disable();
    assert.equal(ai.status().state, 'off');
});

test('the chosen model survives a new tab when the storage works, and a removed model falls back', async () => {
    const profile = browserProfile();
    const first = openTab(profile);
    await first.init(null);
    assert.equal(await first.setModel('lfm350'), true);
    assert.equal(profile.getItem('ultima-ia-cpu-modelo'), 'lfm350');
    const reopened = openTab(profile);
    await reopened.init(null);
    assert.equal(reopened.status().modelKey, 'lfm350');

    profile.setItem('ultima-ia-cpu-modelo', 'a-model-that-was-removed');
    const stale = openTab(profile);
    await stale.init(null);
    assert.equal(stale.status().modelKey, 'qwen05tools');
});
