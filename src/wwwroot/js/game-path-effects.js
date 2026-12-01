// Garden-only rendering for contacts on the exposed dirt layer.
(function (root) {
    'use strict';

    function makeTexture(B, scene, name, width, height, paint) {
        const texture = new B.DynamicTexture(name, { width, height }, scene, false);
        paint(texture.getContext());
        texture.hasAlpha = true;
        texture.update(false);
        return texture;
    }

    const trackWidth = 64, trackHeight = 128, trackVariants = 4;

    // The engine (TerrainTrackMasks) rasterizes the boot print atlas.
    function paintTrackMasks(terrain) {
        return ctx => {
            const pixels = terrain.RasterizeTrackMasks();
            const atlas = ctx.createImageData(trackWidth * trackVariants, trackHeight);
            atlas.data.set(pixels);
            ctx.putImageData(atlas, 0, 0);
        };
    }

    function makeTracks(B, scene, terrain, capacity) {
        const texture = makeTexture(B, scene, 'garden-boot-tread', trackWidth * trackVariants, trackHeight, paintTrackMasks(terrain));
        texture.wrapU = texture.wrapV = B.Texture.CLAMP_ADDRESSMODE;
        const material = new B.StandardMaterial('garden-path-track-material', scene);
        material.diffuseTexture = texture;
        material.useAlphaFromDiffuseTexture = true;
        material.transparencyMode = B.Material.MATERIAL_ALPHABLEND;
        material.disableLighting = true;
        // Let the lit terrain show through the compressed center and the scattered grains.
        material.emissiveColor.set(1, 1, 1);
        material.ambientColor.set(0, 0, 0);
        material.specularColor.set(0, 0, 0);
        material.backFaceCulling = false;
        material.disableDepthWrite = true;

        const mesh = new B.Mesh('garden-path-tracks', scene);
        mesh.material = material;
        mesh.isPickable = false;
        mesh.alwaysSelectAsActiveMesh = true;
        mesh.hasVertexAlpha = true;
        mesh.setEnabled(false);
        const positions = new Float32Array(capacity * 12);
        const colors = new Float32Array(capacity * 16).fill(1);
        const indices = [], uvs = [];
        for (let i = 0; i < capacity; i++) {
            const vertex = i * 4;
            indices.push(vertex, vertex + 1, vertex + 2, vertex, vertex + 2, vertex + 3);
            const left = (i % trackVariants) / trackVariants;
            const right = left + 1 / trackVariants;
            uvs.push(left, 0, right, 0, right, 1, left, 1);
            for (let k = 0; k < 4; k++) colors[i * 16 + k * 4 + 3] = 0;
        }
        mesh.setVerticesData(B.VertexBuffer.PositionKind, positions, true);
        mesh.setVerticesData(B.VertexBuffer.ColorKind, colors, true);
        mesh.setVerticesData(B.VertexBuffer.UVKind, uvs);
        mesh.setIndices(indices);

        const impressions = new Float32Array(capacity);
        const fade = new Float32Array(capacity);
        let cursor = 0, nextUpload = 0, previous = 0, dirty = false;
        let [moisture, fadePerSecond] = terrain.AdvanceDirtTrackWeather(0, 0, 0);
        return {
            // corners: four [x, y, z] already on the drawn ground (WorldFootsteps).
            stamp(corners, opacity) {
                const slot = cursor++ % capacity;
                positions.set(corners, slot * 12);
                impressions[slot] = opacity;
                fade[slot] = 1;
                dirty = true;
            },
            update(time, rain) {
                if (time < nextUpload) return;
                const elapsed = Math.min(.25, time - previous);
                previous = time;
                nextUpload = time + .07;
                if (rain > 0 || moisture > 0) {
                    [moisture, fadePerSecond] = terrain.AdvanceDirtTrackWeather(moisture, rain, elapsed);
                }
                let active = false;
                for (let i = 0; i < capacity; i++) {
                    if (fade[i] === 0) continue;
                    active = true;
                    fade[i] = Math.max(0, fade[i] - elapsed * fadePerSecond);
                    for (let k = 0; k < 4; k++) colors[i * 16 + k * 4 + 3] = impressions[i] * Math.sqrt(fade[i]);
                }
                if (dirty) mesh.updateVerticesData(B.VertexBuffer.PositionKind, positions);
                if (active || dirty) mesh.updateVerticesData(B.VertexBuffer.ColorKind, colors);
                mesh.setEnabled(active);
                dirty = false;
            }
        };
    }

    const defaultDust = Object.freeze({ intensity: .42, spread: .38, variation: .65 });
    const dustKey = 'ultima.dirt-dust.v1';

    function dustSettings(input, previous = defaultDust) {
        const read = (key, limit) => Number.isFinite(input?.[key])
            ? Math.min(limit, Math.max(0, input[key])) : previous[key];
        return { intensity: read('intensity', 1), spread: read('spread', 1.5), variation: read('variation', 1) };
    }

    function dustControls(post) {
        let settings = { ...defaultDust };
        try { settings = dustSettings(JSON.parse(root.localStorage.getItem(dustKey))); }
        catch { /* Storage is optional. */ }
        function apply(next) {
            settings = next;
            try { root.localStorage.setItem(dustKey, JSON.stringify(settings)); }
            catch { /* Storage is optional. */ }
            post('setDustSettings', [settings]);
            return { ...settings };
        }
        return {
            get() { return { ...settings }; },
            set(options) { return apply(dustSettings(options, settings)); },
            reset() { return apply({ ...defaultDust }); }
        };
    }

    function makeDust(B, scene, terrain, capacity, initialSettings) {
        const texture = makeTexture(B, scene, 'garden-dust-sprite', 32, 32, ctx => {
            for (const [x, y, radius] of [[15, 16, 14], [11, 12, 9], [21, 18, 9]]) {
                const gradient = ctx.createRadialGradient(x, y, 0, x, y, radius);
                gradient.addColorStop(0, 'rgba(255,255,255,0.5)');
                gradient.addColorStop(.55, 'rgba(255,255,255,0.18)');
                gradient.addColorStop(1, 'rgba(255,255,255,0)');
                ctx.fillStyle = gradient;
                ctx.fillRect(0, 0, 32, 32);
            }
        });
        const dust = new B.ParticleSystem('garden-path-dust', capacity, scene);
        dust.particleTexture = texture;
        dust.emitter = new B.Vector3();
        dust.emitRate = dust.manualEmitCount = 0;
        dust.updateSpeed = 1 / 60;
        dust.blendMode = B.ParticleSystem.BLENDMODE_STANDARD;
        dust.minEmitPower = dust.maxEmitPower = 1;
        dust.addSizeGradient(0, .15, .22);
        dust.addSizeGradient(1, .30, .48);
        dust.colorDead = new B.Color4(.45, .35, .26, 0);
        dust.gravity.set(0, -.10, 0);
        const pending = [];
        let emissions = [], cursor = 0, settings;
        function configure(options) {
            settings = dustSettings(options);
            terrain.ConfigureDust(settings.intensity, settings.spread, settings.variation);
            dust.minLifeTime = .70 - .27 * settings.variation;
            dust.maxLifeTime = .70 + .42 * settings.variation;
        }
        configure(initialSettings);
        dust.startPositionFunction = (_, position) => {
            position.copyFromFloats(...emissions[cursor].position);
        };
        dust.startDirectionFunction = (_, direction) => {
            direction.copyFromFloats(...emissions[cursor++].direction);
        };
        dust.start();
        // WorldWind returns east/north in m/s. Ground drag carries dust at a fraction of that.
        return {
            configure,
            // particles: [x, y, z, dx, dy, dz] each, laid out by the engine (WorldFootsteps).
            kick(particles) {
                for (let i = 0; i + 5 < particles.length && pending.length < capacity; i += 6) {
                    pending.push({ position: [particles[i], particles[i + 1], particles[i + 2]],
                        direction: [particles[i + 3], particles[i + 4], particles[i + 5]] });
                }
            },
            update(daylight) {
                cursor = 0;
                emissions = pending.splice(0);
                dust.manualEmitCount = emissions.length;
                const light = .38 + .62 * daylight;
                const alpha = .36 * settings.intensity;
                const variation = .40 * settings.variation;
                dust.color1.copyFromFloats(.63 * light, .52 * light, .38 * light, alpha * (1 - variation));
                dust.color2.copyFromFloats(.73 * light, .61 * light, .46 * light, alpha * (1 + variation));
            }
        };
    }

    // The ground follows the engine's drawn surface, so the renderer's ground function is no longer needed here.
    function create(B, scene, terrain, _groundAt, capped, initialDust) {
        const tracks = makeTracks(B, scene, terrain, capped ? 48 : 96);
        const dust = makeDust(B, scene, terrain, capped ? 64 : 144, initialDust);
        let epoch = 0, wind = 0, rain = 0;
        return {
            configureDust: dust.configure,
            // The engine (WorldFootsteps) decides touchdown, the print corners and the dust; this applies them.
            touch(shoe, feet, offset, wetness) {
                const result = terrain.TouchDirtTrack(shoe.uniqueId, feet[offset], feet[offset + 1], feet[offset + 2],
                    feet[offset + 3], feet[offset + 4], wetness, rain, epoch, wind);
                if (!result.length) return;
                tracks.stamp(result.slice(1, 13), result[0]);
                if (result[13] > 0) dust.kick(result.slice(14));
            },
            update(time, worldSeconds, rainLevel, windLevel, daylight) {
                epoch = worldSeconds;
                wind = windLevel;
                rain = rainLevel;
                tracks.update(time, rain);
                dust.update(daylight);
            }
        };
    }

    root.UltimaPathEffects = { create, dustControls };
})(globalThis);
