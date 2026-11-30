import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { runInNewContext } from 'node:vm';

const context = {};
runInNewContext(readFileSync(new URL('../src/wwwroot/js/game-vegetation-view.js', import.meta.url), 'utf8'), context);
const { create, takeTile } = context.UltimaVegetationView;

test('visible tiles outrank a closer tile behind the camera', () => {
    const queue = [{ id: 'far-background', rank: 0 }, { id: 'visible', rank: 2 }, { id: 'bridge', rank: 1 }];
    const rank = tile => tile.rank;
    assert.equal(takeTile(queue, rank, false).id, 'visible');
    assert.equal(takeTile(queue, rank, false).id, 'bridge');
    assert.equal(takeTile(queue, rank, false), undefined);
    assert.equal(takeTile(queue, rank, true).id, 'far-background');
});

test('padded camera planes retain edge coverage and react to a camera reversal', () => {
    const B = {
        Matrix: { Identity: () => ({}) },
        Frustum: {
            GetPlanes: () => [{ normal: { x: 1, y: 0, z: 0 }, d: 0 }],
            GetPlanesToRef: (direction, planes) => { planes[0].normal.x = direction; }
        }
    };
    const view = create(B);
    const camera = { globalPosition: { x: 0, z: 0 }, getTransformationMatrix: () => direction };
    let direction = 1;
    view.update(camera);
    assert(view.includes(-3.5, 0, 0, 1));
    assert(!view.includes(-9, 0, 0, 1));
    assert(view.near(-3, 0, 4));
    direction = -1;
    view.update(camera);
    assert(view.includes(-9, 0, 0, 1));
    assert(!view.includes(9, 0, 0, 1));
});
