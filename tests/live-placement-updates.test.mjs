import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { runInNewContext } from 'node:vm';
import test from 'node:test';

const source = await readFile(new URL('../src/wwwroot/js/live.js', import.meta.url), 'utf8');

function fixture(apply = async () => true) {
    const calls = [];
    const game = {
        applyWorldOp(op) { calls.push(['operation', op.rev]); return apply(op); },
        setMapTiles() { calls.push(['tiles']); },
        setMapJobs() { calls.push(['jobs']); },
        setWorldEdits(_, revision) { calls.push(['terrain', revision]); },
        setPlacements() { calls.push(['placements']); }
    };
    const window = { game, addEventListener() {} };
    runInNewContext(source, { window, game, URLSearchParams, location: { search: '' } });
    return { live: game.live, calls };
}

test('placement revisions apply without replaying terrain or fetching an entire map', async () => {
    const { live, calls } = fixture();
    assert.equal(await live.paintPlacementUpdate({ rev: 11 }), false);
    live.paintMap({ revision: 10 });
    calls.length = 0;
    assert.equal(await live.paintPlacementUpdate({ rev: 11 }), true);
    assert.equal(await live.paintPlacementUpdate({ rev: 11 }), true);
    live.paintMap({ revision: 10 });
    assert.equal(await live.paintPlacementUpdate({ rev: 13 }), false);
    assert.deepEqual(calls, [['operation', 11]]);
    live.paintMap({ revision: 13 });
    assert.equal(await live.paintPlacementUpdate({ rev: 14 }), true);
    assert.deepEqual(calls, [['operation', 11], ['tiles'], ['jobs'], ['terrain', 13], ['placements'], ['operation', 14]]);
});

test('a pending worker update rejects older snapshots and allows fallback on failure', async () => {
    let complete;
    const { live, calls } = fixture(() => new Promise(resolve => { complete = resolve; }));
    live.paintMap({ revision: 10 });
    calls.length = 0;

    const pending = live.paintPlacementUpdate({ rev: 11 });
    live.paintMap({ revision: 10 });
    assert.deepEqual(calls, [['operation', 11]]);
    complete({ error: "renderer unavailable" });
    assert.equal(await pending, false);
    assert.equal(await live.paintPlacementUpdate({ rev: 12 }), false);
    live.paintMap({ revision: 11 });
    assert.deepEqual(calls, [['operation', 11], ['tiles'], ['jobs'], ['terrain', 11], ['placements']]);
});


test('periodic snapshots update jobs without reloading a current map', async () => {
    const { live, calls } = fixture();
    assert.equal(live.needsMapForSnapshot(10, []), true);
    live.paintMap({ revision: 10 });
    calls.length = 0;
    assert.equal(await live.paintPlacementUpdate({ rev: 11 }), true);
    assert.equal(live.needsMapForSnapshot(10, []), false);
    assert.equal(live.needsMapForSnapshot(11, []), false);
    assert.equal(live.needsMapForSnapshot(13, []), true);
    assert.equal(live.needsMapForSnapshot(null, []), true);
    assert.deepEqual(calls, [['operation', 11], ['jobs']]);
});
