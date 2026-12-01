import assert from 'node:assert/strict';
import test from 'node:test';
import '../src/wwwroot/js/graphics-budget.js';

const { create, createFluidity, activeFrameMs, idleFrameMs } = globalThis.UltimaGraphicsBudget;

test('Economy targets 30 active and 15 idle draws per second', () => {
    assert.equal(activeFrameMs, 1000 / 30);
    assert.equal(idleFrameMs, 1000 / 15);
});

test('The resolution drops under sustained pressure and recovers gradually', () => {
    const budget = create();
    let now = 0;
    const frames = (duration, count, submit = 4) => {
        for (let i = 0; i < count; i++) {
            now += duration;
            budget.sample(now, duration, submit);
        }
    };

    frames(60, 25);
    assert.equal(budget.scale, 1);
    frames(60, 5);
    assert.equal(budget.scale, .85);
    frames(60, 40);
    assert.equal(budget.scale, .70);
    frames(34, 190);
    assert.equal(budget.scale, .70);
    frames(34, 85);
    assert.equal(budget.scale, .85);
    frames(34, 250);
    assert.equal(budget.scale, 1);
});

test('Reset drops stale timings while keeping the selected scale', () => {
    const budget = create();
    for (let i = 0; i < 30; i++) budget.sample(i * 60, 60, 6);
    assert.equal(budget.scale, .85);
    budget.reset();
    budget.sample(10000, 1000, 28);
    assert.equal(budget.scale, .85);
});

function sampleFrames(budget) {
    let now = 0;
    return (interval, count, submitMs = 4) => {
        for (let i = 0; i < count; i++) {
            now += interval;
            budget.sample(now, interval, submitMs);
        }
    };
}

test('Standard limits pixel area at high DPR and preserves the viewport aspect ratio', () => {
    const budget = createFluidity();
    const ratio = budget.ratio(1200, 720, 2);
    assert.ok(Math.abs(1200 * 720 * ratio ** 2 - 1280 * 720) < 1);
    assert.equal(budget.ratio(480, 270, 2), 2);
    assert.equal(budget.ratio(1280, 720, 1), 1);
});

test('Standard scales down after repeated misses and restores quality slowly', () => {
    const budget = createFluidity();
    const frames = sampleFrames(budget);
    frames(1000 / 60, 120);
    frames(50, 1);
    frames(1000 / 60, 60);
    assert.equal(budget.scale, 1);
    budget.reset();
    frames(1000 / 30, 56);
    assert.equal(budget.scale, .70);
    frames(1000 / 30, 100);
    assert.equal(budget.scale, .70);
    frames(1000 / 60, 150);
    assert.equal(budget.scale, .70);
    frames(1000 / 60, 1000);
    assert.equal(budget.scale, 1);
});

test('Standard needs a sustained high refresh cadence before targeting 90 FPS', () => {
    const budget = createFluidity();
    const frames = sampleFrames(budget);
    frames(1000 / 120, 23);
    frames(1000 / 60, 1);
    frames(1000 / 120, 23);
    assert.equal(budget.targetFps, 60);
    frames(1000 / 120, 1);
    assert.equal(budget.targetFps, 90);
    frames(1000 / 60, 70);
    assert.equal(budget.scale, .85);
    budget.reset();
    assert.equal(budget.targetFps, 60);
    assert.equal(budget.scale, .85);
});

test('Standard preserves detail when recurring short spikes leave the average near 60 FPS', () => {
    const budget = createFluidity();
    const frames = sampleFrames(budget);
    for (let i = 0; i < 30; i++) {
        frames(1000 / 60, 7);
        frames(21, 1);
    }
    assert.equal(budget.scale, 1);
});
