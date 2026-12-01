import assert from 'node:assert/strict';
import test from 'node:test';
import { sliceAt, wheelCentre } from '../src/wwwroot/js/touch-wheel.js';

test('the wheel picks the slice the finger was dragged toward', () => {
    // Seven slices, the first at the top and the rest clockwise.
    assert.equal(sliceAt(0, -80, 7), 0);
    assert.equal(sliceAt(80, 0, 7), 2);
    assert.equal(sliceAt(0, 80, 7), 4);
    assert.equal(sliceAt(-80, 0, 7), 5);
    assert.equal(sliceAt(-10, -80, 7), 0);
    // Four slices follow the compass.
    assert.deepEqual([[0, -50], [50, 0], [0, 50], [-50, 0]].map(([x, y]) => sliceAt(x, y, 4)), [0, 1, 2, 3]);
});

test('releasing in the middle of the wheel selects nothing', () => {
    assert.equal(sliceAt(0, 0, 7), -1);
    assert.equal(sliceAt(20, -20, 7), -1);
    assert.equal(sliceAt(22, -22, 7), 1);
    assert.equal(sliceAt(100, 0, 0), -1);
});

test('the wheel stays whole on the screen', () => {
    assert.deepEqual(wheelCentre(400, 300, 148, 800, 600), [400, 300]);
    assert.deepEqual(wheelCentre(40, 580, 148, 800, 600), [148, 452]);
    assert.deepEqual(wheelCentre(790, 10, 148, 800, 600), [652, 148]);
    // A screen narrower than the wheel centres it.
    assert.deepEqual(wheelCentre(10, 300, 148, 260, 600), [130, 300]);
});
