// Detail for the pinned Bilberry color atlas. Each leaf occupies one of
// four columns and two rows below the stem and berry strip.
(function (root) {
    'use strict';

    function veinCode(wgsl) {
        const define = (type, name, expression) => wgsl ? `let ${name} = ${expression};` : `${type} ${name} = ${expression};`;
        const float = wgsl ? 'f32' : 'float';
        const vec2 = wgsl ? 'vec2f' : 'vec2';
        const fn = wgsl ? 'fn bilberryLeafDetail(uv: vec2f) -> f32' : 'float bilberryLeafDetail(vec2 uv)';
        return `${fn} {
            ${define(vec2, 'atlasCell', `${vec2}(uv.x * 4.0, (uv.y - 0.145) / 0.428)`)}
            ${define(vec2, 'leaf', 'fract(atlasCell)')}
            ${define(float, 'across', 'abs(leaf.x - 0.51 + 0.028 * sin(leaf.y * 6.2832))')}
            ${define(float, 'footprint', 'max(fwidth(atlasCell.x), fwidth(atlasCell.y))')}
            ${define(float, 'visible', '(1.0 - smoothstep(0.045, 0.14, footprint)) * smoothstep(0.145, 0.17, uv.y)')}
            ${define(float, 'interior', '(1.0 - smoothstep(0.25, 0.44, across)) * smoothstep(0.0, 0.15, leaf.y) * (1.0 - smoothstep(0.84, 1.0, leaf.y))')}
            ${define(float, 'midrib', '1.0 - smoothstep(0.013, 0.055 + footprint, across)')}
            ${define(float, 'ribs', '1.0 - smoothstep(0.038, 0.15 + footprint, abs(fract(leaf.y * 7.0 + across * (1.75 + leaf.y * 1.05)) - 0.5))')}
            ${define(float, 'grain', 'sin(leaf.x * 35.0 + leaf.y * 31.0) * sin(leaf.y * 58.0 - leaf.x * 17.0)')}
            return 1.0 + visible * interior * (0.28 * midrib + 0.22 * ribs - 0.10 + grain * 0.055);
        }`;
    }

    function apply(B, material, detailed) {
        const pbr = !!material.albedoTexture;
        if (pbr && !detailed) return;
        new class extends B.MaterialPluginBase {
            constructor() { super(material, 'BilberryLeafSurface', 182, {}, true, true); }
            isCompatible() { return true; }
            getCustomCode(type, language) {
                if (type !== 'fragment') return null;
                const wgsl = language === B.ShaderLanguage.WGSL;
                const uv = (wgsl ? 'fragmentInputs.' : '') + (pbr ? 'vAlbedoUV' : 'vDiffuseUV');
                if (pbr) return {
                    CUSTOM_FRAGMENT_DEFINITIONS: veinCode(wgsl),
                    CUSTOM_FRAGMENT_BEFORE_LIGHTS: '#ifdef ALBEDO\nsurfaceAlbedo *= bilberryLeafDetail(' + uv + ');\n#endif'
                };
                return {
                    // glTF may provide a hardware-decoded sRGB texture. StandardMaterial
                    // expects gamma-space samples before its lighting and image processing.
                    ...(!material.diffuseTexture.gammaSpace ? {
                        CUSTOM_FRAGMENT_UPDATE_ALPHA: wgsl
                            ? 'baseColor = vec4f(toGammaSpaceVec3(baseColor.rgb), baseColor.a);'
                            : 'baseColor.rgb = toGammaSpace(baseColor.rgb);'
                    } : {}),
                    ...(detailed ? {
                        CUSTOM_FRAGMENT_DEFINITIONS: veinCode(wgsl),
                        CUSTOM_FRAGMENT_UPDATE_DIFFUSE: wgsl
                            ? `baseColor = vec4f(baseColor.rgb * bilberryLeafDetail(${uv}), baseColor.a);`
                            : `baseColor.rgb *= bilberryLeafDetail(${uv});`
                    } : {}),
                    // Shade fill follows the atlas, so it retains separate leaf and stem colors.
                    CUSTOM_FRAGMENT_BEFORE_FOG: wgsl
                        ? 'color = vec4f(max(color.rgb, baseColor.rgb * vec3f(0.73, 0.78, 0.72)), color.a);'
                        : 'color.rgb = max(color.rgb, baseColor.rgb * vec3(0.73, 0.78, 0.72));'
                };
            }
        }();
    }

    root.UltimaShrubMaterial = { apply };
})(globalThis);
