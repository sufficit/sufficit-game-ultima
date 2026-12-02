import test from 'node:test';
import assert from 'node:assert/strict';
import '../src/wwwroot/js/worker-frame-clock.js';

function fixture() {
    let now = 0, serial = 0;
    const native = new Map(), timers = new Map(), messages = [], draws = [];
    const clock = globalThis.UltimaWorkerFrames.create({
        performance: { now: () => now, timeOrigin: 1000 },
        requestAnimationFrame(fn) { native.set(++serial, fn); return serial; },
        cancelAnimationFrame(id) { native.delete(id); },
        setTimeout(fn) { timers.set(++serial, fn); return serial; },
        clearTimeout(id) { timers.delete(id); },
        postMessage(msg) { messages.push(msg); }
    });
    function fire(queue, time) {
        now = time;
        const pending = Array.from(queue.values());
        queue.clear();
        pending.forEach(fn => fn(time));
    }
    return { clock, draws, messages, timers, native,
        request: () => clock.requestAnimationFrame(t => draws.push(t)),
        tick: t => fire(native, t), check: t => fire(timers, t) };
}

test('responsive worker uses native frames and sends no requests to the window', () => {
    const f = fixture();
    for (let t = 10; t <= 500; t += 10) {
        f.request();
        if (t % 150 === 0) f.check(t);
        f.tick(t);
    }
    assert.equal(f.draws.length, 50);
    assert.equal(f.messages.length, 0);
    assert.equal(f.timers.size, 1);
});

test('late worker uses window timestamps once, ignores stale replies and resumes native pacing', () => {
    const f = fixture();
    const first = f.request();
    f.check(151);
    assert.deepEqual(f.messages, [{ type: 'requestWindowFrame', id: first }]);
    f.clock.windowFrame(first, 1160);
    assert.equal(f.native.size, 0);
    const second = f.request();
    f.clock.windowFrame(first, 1161);
    f.clock.windowFrame(second, 1170);
    assert.deepEqual(f.draws, [160, 170]);
    f.tick(3200);
    const probe = f.request();
    f.tick(3210);
    f.clock.windowFrame(probe, 4211);
    const messages = f.messages.length;
    f.request();
    assert.equal(f.messages.length, messages);
    assert.deepEqual(f.draws, [160, 170, 3210]);
});

test('stopping a pending frame releases its timer and ignores a delayed window tick', () => {
    const f = fixture();
    const id = f.request();
    f.check(160);
    f.clock.cancelAnimationFrame(id);
    f.clock.windowFrame(id, 1170);
    assert.equal(f.native.size + f.timers.size + f.draws.length, 0);
    f.request();
    f.tick(200);
    assert.deepEqual(f.draws, [200]);
});

test('a native tick coalesced with the watchdog probes both clocks on the following draw', () => {
    const f = fixture();
    f.request();
    f.tick(1000);
    const id = f.request();
    assert.deepEqual(f.messages, [{ type: 'requestWindowFrame', id }]);
    assert.equal(f.native.size, 1);
    f.tick(1010);
    f.clock.windowFrame(id, 2020);
    assert.deepEqual(f.draws, [1000, 1010]);
});

test('window coalesces queued tickets and translates its display timestamp to a shared origin', () => {
    const messages = [], pending = [];
    const relay = UltimaWorkerFrames.relay({ requestAnimationFrame: cb => pending.push(cb), performance: { timeOrigin: 500 } },
        { postMessage: msg => messages.push(msg) });
    relay(1);
    relay(2);
    assert.equal(pending.length, 1);
    pending.shift()(40);
    assert.deepEqual(messages, [{ type: 'windowFrame', id: 2, timestamp: 540 }]);
    relay(3);
    assert.equal(pending.length, 1);
});
