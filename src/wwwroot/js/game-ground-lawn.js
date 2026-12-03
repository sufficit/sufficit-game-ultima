// The coverage mask shares the chunk palette UVs. Detail textures repeat in world metres.
(function (root) {
    'use strict';

    function paint(B, scene, material, lawn, dirt, grassPlane, dirtPlane, size, footprints) {
        const mask = new Uint8Array(size * size * 4);
        for (let i = 0; i < mask.length; i += 4) {
            mask[i] = grassPlane[i + 3];
            mask[i + 1] = dirtPlane[i + 3];
            mask[i + 2] = grassPlane[i + 2];
            mask[i + 3] = 255;
        }
        const existing = material.pluginManager?.getPlugin('GardenLawnSurface');
        if (existing) {
            existing.mask.update(mask);
            return;
        }

        new class extends B.MaterialPluginBase {
            constructor() {
                super(material, 'GardenLawnSurface', 180, {});
                this.mask = B.RawTexture.CreateRGBATexture(
                    mask, size, size, scene, false, false, B.Texture.BILINEAR_SAMPLINGMODE, B.Constants.TEXTURETYPE_UNSIGNED_BYTE);
                this.mask.wrapU = this.mask.wrapV = B.Texture.CLAMP_ADDRESSMODE;
                this.registerForExtraEvents = true;
                this._enable(true);
            }
            isCompatible() { return true; }
            getSamplers(samplers) { samplers.push('lawnMask', 'lawnSurface', 'dirtSurface', 'lawnPressure'); }
            hardBindForSubMesh(buffer) { footprints.bind(buffer); }
            bindForSubMesh(buffer) {
                buffer.setTexture('lawnMask', this.mask);
                const lawnReady = lawn.isReady(), dirtReady = dirt.isReady();
                buffer.setTexture('lawnSurface', lawnReady ? lawn : this.mask);
                buffer.setTexture('dirtSurface', dirtReady ? dirt : this.mask);
                buffer.updateFloat('lawnReady', Number(lawnReady));
                buffer.updateFloat('dirtReady', Number(dirtReady));
            }
            getUniforms(language) {
                return {
                    ubo: [{ name: 'lawnReady', size: 1, type: 'float' },
                        { name: 'dirtReady', size: 1, type: 'float' }, root.UltimaGrassContacts.uniform],
                    fragment: language === B.ShaderLanguage.WGSL ? '' : 'uniform float lawnReady; uniform float dirtReady; uniform vec4 pressureArea;'
                };
            }
            dispose() { this.mask.dispose(); }
            getCustomCode(type, language) {
                if (type !== 'fragment') return null;
                if (language === B.ShaderLanguage.WGSL) return {
                    CUSTOM_FRAGMENT_DEFINITIONS: [
                        'var lawnMask: texture_2d<f32>;', 'var lawnMaskSampler: sampler;',
                        'var lawnSurface: texture_2d<f32>;', 'var lawnSurfaceSampler: sampler;',
                        'var dirtSurface: texture_2d<f32>;', 'var dirtSurfaceSampler: sampler;', root.UltimaGrassContacts.shader(true)
                    ].join('\n'),
                    CUSTOM_FRAGMENT_UPDATE_DIFFUSE: `
                        let coverage = textureSample(lawnMask, lawnMaskSampler, fragmentInputs.vDiffuseUV).rgb;
                        let lawnCoverage = clamp(coverage.r * 1.30, 0.0, 1.0);
                        let dirtColor = textureSample(dirtSurface, dirtSurfaceSampler, (fragmentInputs.vPositionW.xz + vec2f(.57, .83) * fragmentInputs.vPositionW.y * coverage.b) / mix(2.2, .65, coverage.b)).rgb;
                        let grain = dot(dirtColor, vec3f(.30, .55, .15));
                        let ground = mix(baseColor.rgb * mix(1.0, .68 + grain, coverage.b * uniforms.dirtReady), dirtColor, clamp(coverage.g * 1.386, 0.0, 1.0) * uniforms.dirtReady * 0.95);
                        let lawnColor = textureSample(lawnSurface, lawnSurfaceSampler, fragmentInputs.vPositionW.xz / 1.4).rgb;
                        let pressure = lawnCompression(fragmentInputs.vPositionW.xz) * lawnCoverage;
                        baseColor = vec4f(mix(ground, lawnColor * vec3f(0.95, 1.12, 0.94),
                            lawnCoverage * uniforms.lawnReady * 0.93) * (1.0 - pressure * 0.28), baseColor.a);
                    `
                };
                return {
                    CUSTOM_FRAGMENT_DEFINITIONS: 'uniform sampler2D lawnMask; uniform sampler2D lawnSurface; uniform sampler2D dirtSurface;\n' +
                        root.UltimaGrassContacts.shader(false),
                    CUSTOM_FRAGMENT_UPDATE_DIFFUSE: `
                        vec3 coverage = texture2D(lawnMask, vDiffuseUV).rgb;
                        float lawnCoverage = clamp(coverage.r * 1.30, 0.0, 1.0);
                        vec3 dirtColor = texture2D(dirtSurface, (vPositionW.xz + vec2(.57, .83) * vPositionW.y * coverage.b) / mix(2.2, .65, coverage.b)).rgb;
                        float grain = dot(dirtColor, vec3(.30, .55, .15));
                        baseColor.rgb = mix(baseColor.rgb * mix(1.0, .68 + grain, coverage.b * dirtReady), dirtColor, clamp(coverage.g * 1.386, 0.0, 1.0) * dirtReady * 0.95);
                        vec3 lawnColor = texture2D(lawnSurface, vPositionW.xz / 1.4).rgb;
                        baseColor.rgb = mix(baseColor.rgb, lawnColor * vec3(0.95, 1.12, 0.94),
                            lawnCoverage * lawnReady * 0.93) * (1.0 - lawnCompression(vPositionW.xz) * lawnCoverage * 0.28);
                    `
                };
            }
        }();
    }

    root.UltimaGroundLawn = { paint };
})(globalThis);
