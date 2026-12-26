import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import vm from 'node:vm';

function page() {
    const texts = [], queue = new Map();
    let id = 0, time = 0;
    const ctx = new Proxy({}, {
        get: (own, name) => name in own ? own[name] : name === 'fillText' ? text => texts.push(text) : () => {},
        set: (own, name, value) => { own[name] = value; return true; }
    });
    const caption = { textContent: '' }, element = { hidden: true, style: {}, querySelector: name => name === 'canvas' ? { getContext: () => ctx } : caption };
    const window = {
        requestAnimationFrame: next => { queue.set(++id, next); return id; },
        cancelAnimationFrame: old => queue.delete(old)
    };
    vm.runInNewContext(readFileSync(new URL('../src/wwwroot/js/push-gauge.js', import.meta.url), 'utf8'),
        { window, document: { getElementById: () => element } });
    const run = frames => {
        for (let i = 0; i < frames; i++) {
            const due = [...queue.values()];
            queue.clear();
            time += 16;
            due.forEach(next => next(time));
        }
    };
    return { draw: window.UltimaPushGauge.draw, texts, queue, caption, element, run };
}

function gauge(changes = {}) {
    const values = [-1.5, -.3, 1.5, -.3, 1.5, .3, -1.5, .3, -1.4, 0, 1.5, -.4, 1.5, .2, -1.4, .6,
        -1.4, -.3, 0, 1, .5, 0, 1, .3, -.4, 1, 0, 0, -1.5, 0, 1.5, 0, .4, 1.8, .3, 1.2, 0, 0, 1, 0];
    for (const [at, value] of Object.entries(changes)) values[at] = value;
    return values;
}

test('a hit is announced once and its text leaves', () => {
    const { draw, texts, run } = page();
    draw(gauge());
    run(3);
    draw(gauge({ 36: 1, 37: 1 }));
    run(5);
    assert.ok(texts.includes('BAM!'));
    draw(gauge({ 36: 1, 37: 1 }));
    run(80);
    texts.length = 0;
    run(3);
    assert.ok(!texts.includes('BAM!'));
    assert.ok(texts.includes('×1,8') && texts.includes('40%') && texts.includes('1,2 m'));
});

test('one frame loop runs while a load is held and none after the release', () => {
    const { draw, queue, element, caption, run } = page();
    draw(gauge({ 20: NaN, 21: NaN, 25: 0 }));
    assert.equal(caption.textContent, 'Vai reto');
    draw([]);
    draw(gauge());
    run(4);
    assert.equal(queue.size, 1);
    assert.equal(element.hidden, false);
    draw([]);
    run(2);
    draw([]);
    assert.equal(element.hidden, false, 'the wheel is still flying away');
    run(30);
    assert.equal(queue.size, 0);
    assert.equal(element.hidden, true);
    draw([]);
    draw(gauge());
    draw([]);
    draw(gauge());
    run(40);
    assert.equal(queue.size, 1);
    assert.equal(element.hidden, false, 'a load taken again keeps its wheel');
});
