import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { runInNewContext } from 'node:vm';

const script = readFileSync(new URL('../src/wwwroot/js/startup.js', import.meta.url), 'utf8');
const route = 'https://example.test/ultima/graphics/?outfit=hoodie#view';
const failed = () => Promise.reject(new TypeError('Failed to fetch dynamically imported module'));

async function start(href, boot, platformError) {
    const navigations = [];
    const replacements = [];
    const eventHandlers = new Map();
    const reload = { addEventListener: (name, action) => eventHandlers.set(name, action) };
    const banner = { style: {}, querySelector: () => reload };
    const state = { historyEntry: 1 };
    const windowEvents = new Map();
    let prevented = false;
    runInNewContext(script, {
        URL,
        console: { error() {} },
        document: { getElementById: () => banner },
        window: {
            addEventListener: (name, action) => windowEvents.set(name, action),
            removeEventListener: name => windowEvents.delete(name),
            Blazor: boot && { start: boot },
            location: { href, replace: url => navigations.push(url) },
            history: { state, replaceState: (value, _, url) => replacements.push({ value, url }) }
        }
    });
    if (platformError) {
        windowEvents.get('unhandledrejection')?.({
            reason: new Error(platformError), preventDefault: () => { prevented = true; }
        });
    }
    await new Promise(resolve => setImmediate(resolve));
    return { banner, navigations, reload, replacements, state, eventHandlers, prevented };
}

test('a missing framework module retries the same route once with a fresh URL', async () => {
    for (const boot of [failed, null]) {
        const result = await start(route, boot);
        assert.equal(result.navigations.length, 1);
        const retry = new URL(result.navigations[0]);
        assert.equal(retry.pathname, '/ultima/graphics/');
        assert.equal(retry.searchParams.get('outfit'), 'hoodie');
        assert.equal(retry.hash, '#view');
        assert.match(retry.searchParams.get('_ultimaBoot'), /^\d+$/);
    }
});

test('a persistent startup failure offers a manual retry without looping', async () => {
    const retry = route.replace('#', '&_ultimaBoot=1#');
    const result = await start(retry, failed);
    assert.deepEqual(result.navigations, []);
    assert.equal(result.banner.style.display, 'block');
    assert.notEqual(new URL(result.reload.href).searchParams.get('_ultimaBoot'), '1');
    assert.equal(typeof result.eventHandlers.get('click'), 'function');
});

test('successful recovery removes only the retry marker and preserves history state', async () => {
    const result = await start(route.replace('#', '&_ultimaBoot=1#'), () => Promise.resolve());
    assert.deepEqual(result.navigations, []);
    assert.deepEqual(result.replacements, [{ value: result.state, url: route }]);
});

test('an inner platform failure recovers when the start promise stays pending', async () => {
    const pending = () => new Promise(() => {});
    const result = await start(route, pending, 'Failed to start platform. Reason: TypeError');
    assert.equal(result.navigations.length, 1);
    assert.equal(result.prevented, true);

    const unrelated = await start(route, pending, 'An unrelated request failed.');
    assert.deepEqual(unrelated.navigations, []);
    assert.equal(unrelated.prevented, false);
});
