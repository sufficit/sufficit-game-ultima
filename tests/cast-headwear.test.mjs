import assert from 'node:assert/strict';
import test from 'node:test';
import '../src/wwwroot/js/cast-headwear.js';

test('glasses require paired lower rims, outside edges and a bridge', () => {
    const rgba=new Uint8Array(96*96*4).fill(255);
    const bar=(x1,x2,y1,y2,shade)=>{
        for(let y=y1;y<=y2;y++) for(let x=x1;x<=x2;x++)
            rgba.set([shade,shade,shade,255],(y*96+x)*4);
    };
    for(const [a,b] of [[17,47],[53,81]]) {
        bar(a,b,31,33,35);
        bar(a,a+2,32,52,35);
        bar(b-2,b,32,52,35);
    }
    bar(46,56,32,35,35);
    assert.equal(globalThis.castPortraitFeatures(rgba).glasses,false);
    bar(17,47,51,53,35);bar(53,81,51,53,35);
    assert.equal(globalThis.castPortraitFeatures(rgba).glasses,true);
    // Slight tilt in the source crop can place a top rim closer to the brow.
    bar(59,79,30,35,255);bar(59,79,25,27,35);
    assert.equal(globalThis.castPortraitFeatures(rgba).glasses,true);
    bar(48,52,29,40,255);
    assert.equal(globalThis.castPortraitFeatures(rgba).glasses,false);
});
