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

    function makeTracks(B, scene, terrain, groundAt, capacity) {
        const texture = makeTexture(B, scene, 'garden-boot-tread', 32, 64, ctx => {
            // Raised clods catch light around the compressed sole and in its tread channels.
            ctx.beginPath();
            ctx.moveTo(7, 30);
            ctx.bezierCurveTo(3, 22, 3, 10, 8, 6);
            ctx.bezierCurveTo(14, 0, 24, 3, 27, 9);
            ctx.bezierCurveTo(31, 19, 26, 28, 25, 34);
            ctx.bezierCurveTo(22, 41, 23, 47, 25, 52);
            ctx.bezierCurveTo(27, 64, 7, 65, 6, 54);
            ctx.bezierCurveTo(6, 47, 11, 40, 7, 30);
            ctx.closePath();
            ctx.fillStyle = 'rgba(100,71,47,0.74)';
            ctx.fill();
            ctx.save();
            ctx.clip();
            ctx.strokeStyle = 'rgba(138,101,69,0.80)';
            ctx.lineWidth = 3;
            ctx.setLineDash([3.5, 0.9, 2, 0.6]);
            ctx.stroke();
            ctx.setLineDash([]);
            for (let y = 10; y <= 29; y += 6) {
                ctx.beginPath();
                ctx.moveTo(4, y);
                ctx.lineTo(14, y + 4);
                ctx.moveTo(18, y + 4);
                ctx.lineTo(29, y);
                ctx.stroke();
            }
            for (let y = 48; y <= 57; y += 5) {
                ctx.beginPath();
                ctx.moveTo(7, y);
                ctx.lineTo(15, y + 2);
                ctx.lineTo(25, y);
                ctx.stroke();
            }
            ctx.restore();
        });
        const material = new B.StandardMaterial('garden-path-track-material', scene);
        material.diffuseTexture = texture;
        material.useAlphaFromDiffuseTexture = true;
        material.transparencyMode = B.Material.MATERIAL_ALPHABLEND;
        material.disableLighting = true;
        material.emissiveColor.set(1, 1, 1);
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
            uvs.push(0, 0, 1, 0, 1, 1, 0, 1);
            for (let k = 0; k < 4; k++) colors[i * 16 + k * 4 + 3] = 0;
        }
        mesh.setVerticesData(B.VertexBuffer.PositionKind, positions, true);
        mesh.setVerticesData(B.VertexBuffer.ColorKind, colors, true);
        mesh.setVerticesData(B.VertexBuffer.UVKind, uvs);
        mesh.setIndices(indices);

        const impressions = new Float32Array(capacity);
        const fade = new Float32Array(capacity);
        const corners = [[-1, 1], [1, 1], [1, -1], [-1, -1]];
        let cursor = 0, nextUpload = 0, previous = 0, dirty = false;
        let [moisture, fadePerSecond] = terrain.AdvanceDirtTrackWeather(0, 0, 0);
        return {
            stamp(x, z, east, north, opacity) {
                const slot = cursor++ % capacity;
                for (let i = 0; i < corners.length; i++) {
                    const [across, forward] = corners[i];
                    const px = x + north * across * .075 + east * forward * .155;
                    const pz = z - east * across * .075 + north * forward * .155;
                    positions.set([px, groundAt(px, pz) + .014, pz], slot * 12 + i * 3);
                }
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

    function makeDust(B, scene, capacity) {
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
        dust.minLifeTime = .52;
        dust.maxLifeTime = 1.03;
        dust.addSizeGradient(0, .12, .19);
        dust.addSizeGradient(1, .30, .50);
        dust.colorDead = new B.Color4(.45, .35, .26, 0);
        dust.gravity.set(0, -.10, 0);
        const pending = [];
        let emissions = [], cursor = 0;
        dust.startPositionFunction = (_, position) => {
            position.copyFromFloats(...emissions[cursor].position);
        };
        dust.startDirectionFunction = (_, direction) => {
            direction.copyFromFloats(...emissions[cursor++].direction);
        };
        dust.start();
        // WorldWind returns east/north in m/s. Ground drag carries dust at a fraction of that.
        return {
            kick(x, y, z, east, north, dryness) {
                const count = Math.ceil(5 * dryness);
                for (let i = 0; i < count && pending.length < capacity; i++) {
                    const dx = Math.random() - .5, dz = Math.random() - .5;
                    pending.push({
                        position: [x + dx * .14, y + .045, z + dz * .14],
                        direction: [east * .44 + dx * .11, .12 + Math.random() * .21, north * .44 + dz * .11]
                    });
                }
            },
            update(daylight) {
                cursor = 0;
                emissions = pending.splice(0);
                dust.manualEmitCount = emissions.length;
                const light = .38 + .62 * daylight;
                dust.color1.copyFromFloats(.63 * light, .52 * light, .38 * light, .31);
                dust.color2.copyFromFloats(.73 * light, .61 * light, .46 * light, .42);
            }
        };
    }

    function create(B, scene, terrain, groundAt, capped) {
        const tracks = makeTracks(B, scene, terrain, groundAt, capped ? 48 : 96);
        const dust = makeDust(B, scene, capped ? 64 : 144);
        const planted = new WeakMap();
        let epoch = 0, wind = 0, rain = 0;
        return {
            touch(shoe, feet, offset, wetness) {
                const x = feet[offset], y = feet[offset + 1], z = feet[offset + 2];
                const previous = planted.get(shoe);
                const travel = previous ? Math.hypot(x - previous.x, z - previous.z) : Infinity;
                if (travel < .12) return;
                const ground = groundAt(x, z);
                // Check against the rendered terrain. Elevated surfaces and airborne feet cannot stamp it.
                if (y > ground + .105) {
                    if (previous) previous.lifted = true;
                    return;
                }
                if (y < ground - .12) return;
                // Prefer touchdown. A longer interval also supports rigs with a low swing phase.
                if (previous && travel < (previous.lifted ? .28 : .52)) return;
                planted.set(shoe, { x, z, lifted: false });
                if (!previous) return;
                const coverage = terrain.DirtCoverage(x, ground, z);
                if (coverage < .65) return;
                tracks.stamp(x, z, feet[offset + 3], feet[offset + 4], coverage * (.80 + wetness * .14));
                const dryness = 1 - Math.max(rain, wetness);
                if (dryness < .32) return;
                const [east, north] = terrain.SampleWind(x, z, epoch, wind);
                dust.kick(x, ground, z, east, north, dryness * coverage);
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

    root.UltimaPathEffects = { create };
})(globalThis);
