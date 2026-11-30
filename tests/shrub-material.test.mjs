import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { runInNewContext } from 'node:vm';

const browser = {};
runInNewContext(readFileSync(new URL('../src/wwwroot/js/game-shrub-material.js', import.meta.url), 'utf8'), browser);
const B = {
    ShaderLanguage: { WGSL: 'wgsl' },
    MaterialPluginBase: class {
        constructor(material) { material.plugin = this; }
    }
};

test('shrub surface shading preserves cutout alpha and limits veins to the close model', () => {
    const near = { diffuseTexture: { gammaSpace: false } };
    browser.UltimaShrubMaterial.apply(B, near, true);
    const fragment = near.plugin.getCustomCode('fragment', 'wgsl');
    assert.match(fragment.CUSTOM_FRAGMENT_UPDATE_ALPHA, /toGammaSpaceVec3.*baseColor\.a/);
    assert.match(fragment.CUSTOM_FRAGMENT_UPDATE_DIFFUSE, /bilberryLeafDetail.*baseColor\.a/);
    assert.match(fragment.CUSTOM_FRAGMENT_DEFINITIONS, /fwidth/);
    assert.match(fragment.CUSTOM_FRAGMENT_BEFORE_FOG, /baseColor\.rgb/);

    const far = { diffuseTexture: { gammaSpace: true } };
    browser.UltimaShrubMaterial.apply(B, far, false);
    const distant = far.plugin.getCustomCode('fragment', 'glsl');
    assert.equal(distant.CUSTOM_FRAGMENT_UPDATE_ALPHA, undefined);
    assert.equal(distant.CUSTOM_FRAGMENT_DEFINITIONS, undefined);
    assert.match(distant.CUSTOM_FRAGMENT_BEFORE_FOG, /baseColor\.rgb/);

    const pbr = { albedoTexture: {} };
    browser.UltimaShrubMaterial.apply(B, pbr, true);
    assert.match(pbr.plugin.getCustomCode('fragment', 'glsl').CUSTOM_FRAGMENT_BEFORE_LIGHTS, /surfaceAlbedo.*bilberryLeafDetail\(vAlbedoUV\)/);
});
