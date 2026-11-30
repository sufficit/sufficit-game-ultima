// The ground mask shares the chunk palette UVs. A single lawn texture repeats in world metres.
(function (root) {
    'use strict';

    function paint(B, scene, material, source, alphaPlane, size) {
        const mask = new Uint8Array(size * size);
        for (let i = 0; i < mask.length; i++) mask[i] = alphaPlane[i * 4 + 3];
        const existing = material.pluginManager?.getPlugin('GardenLawnSurface');
        if (existing) {
            existing.mask.update(mask);
            return;
        }

        new class extends B.MaterialPluginBase {
            constructor() {
                super(material, 'GardenLawnSurface', 180, {});
                this.mask = B.RawTexture.CreateRTexture(
                    mask, size, size, scene, false, false, B.Texture.BILINEAR_SAMPLINGMODE, B.Constants.TEXTURETYPE_UNSIGNED_BYTE);
                this.mask.wrapU = this.mask.wrapV = B.Texture.CLAMP_ADDRESSMODE;
                this._enable(true);
            }
            isCompatible() { return true; }
            getSamplers(samplers) { samplers.push('lawnMask', 'lawnSurface'); }
            bindForSubMesh(buffer) {
                buffer.setTexture('lawnMask', this.mask);
                buffer.setTexture('lawnSurface', source.isReady() ? source : this.mask);
                buffer.updateFloat('lawnReady', source.isReady() ? 1 : 0);
            }
            getUniforms(language) {
                return {
                    ubo: [{ name: 'lawnReady', size: 1, type: 'float' }],
                    fragment: language === B.ShaderLanguage.WGSL ? '' : 'uniform float lawnReady;'
                };
            }
            dispose() { this.mask.dispose(); }
            getCustomCode(type, language) {
                if (type !== 'fragment') return null;
                if (language === B.ShaderLanguage.WGSL) return {
                    CUSTOM_FRAGMENT_DEFINITIONS: [
                        'var lawnMask: texture_2d<f32>;', 'var lawnMaskSampler: sampler;',
                        'var lawnSurface: texture_2d<f32>;', 'var lawnSurfaceSampler: sampler;'
                    ].join('\n'),
                    CUSTOM_FRAGMENT_UPDATE_DIFFUSE: `
                        let lawnCoverage = clamp(textureSample(lawnMask, lawnMaskSampler, fragmentInputs.vDiffuseUV).r * 1.30, 0.0, 1.0);
                        let lawnColor = textureSample(lawnSurface, lawnSurfaceSampler, fragmentInputs.vPositionW.xz / 1.4).rgb;
                        baseColor = vec4f(mix(baseColor.rgb, lawnColor * vec3f(0.95, 1.12, 0.94),
                            lawnCoverage * uniforms.lawnReady * 0.93), baseColor.a);
                    `
                };
                return {
                    CUSTOM_FRAGMENT_DEFINITIONS: 'uniform sampler2D lawnMask; uniform sampler2D lawnSurface;',
                    CUSTOM_FRAGMENT_UPDATE_DIFFUSE: `
                        float lawnCoverage = clamp(texture2D(lawnMask, vDiffuseUV).r * 1.30, 0.0, 1.0);
                        vec3 lawnColor = texture2D(lawnSurface, vPositionW.xz / 1.4).rgb;
                        baseColor.rgb = mix(baseColor.rgb, lawnColor * vec3(0.95, 1.12, 0.94),
                            lawnCoverage * lawnReady * 0.93);
                    `
                };
            }
        }();
    }

    root.UltimaGroundLawn = { paint };
})(globalThis);
