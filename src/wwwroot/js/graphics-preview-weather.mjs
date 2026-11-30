import { createCanopy, createContacts } from "./graphics-preview-canopy.mjs";

// Lightweight WebGL equivalents for the native WebGPU weather and water passes.
export function createWeather(B, scene, model, bounds, vegetation, shapes, leafContacts) {
    const center = bounds.min.add(bounds.max).scale(.5);
    const size = bounds.max.subtract(bounds.min);
    const scale = Math.max(.25, size.length());
    const extent = Math.max(size.x, size.z) * 2.5;
    const base = new B.Vector3(center.x, bounds.min.y, center.z);
    const pivot = new B.TransformNode('preview-wind', scene);
    pivot.position.copyFrom(base);
    for (const root of model.rootNodes) root.setParent(pivot);
    let water, rain, contacts;
    const animateCanopy = createCanopy(B, model, shapes, vegetation);
    const modelRoot = model.rootNodes.find(root => root.name === "__root__") ?? pivot;
    let time = 0, sinceLastUpdate = 0, lastUpdate = 0;

    return {
        update(effects, seconds) {
            time += Math.min(seconds, .05);
            sinceLastUpdate += seconds;
            if (sinceLastUpdate < 1 / 30) return;
            const step = Math.min(time - lastUpdate, .075);
            lastUpdate = time;
            sinceLastUpdate %= 1 / 30;
            animateCanopy(time, step, effects.wind, effects.rain);
            const gust = 1 + .35 * (.6 * Math.sin(time * Math.PI / 2) + .4 * Math.sin(time * Math.PI * 1.15 + 1.7));
            // The preview wind blows along +X. Keep the plant pivot on the ground.
            pivot.rotation.z = effects.wind && vegetation ? -.09 * gust : 0;
            if (effects.water) water ??= createWater(B, scene, base, extent, scale);
            if (effects.rain) rain ??= createRain(B, scene, base, extent, scale);
            if (effects.rain && leafContacts?.length) contacts ??= createContacts(B, scene, modelRoot, leafContacts, size.y);
            water?.mesh.setEnabled(effects.water);
            rain?.mesh.setEnabled(effects.rain);
            contacts?.mesh.setEnabled(effects.rain);
            if (effects.water) water.update(time, effects.wind, effects.rain);
            if (effects.rain) rain.update(time, effects.wind);
            if (effects.rain) contacts?.update(time, effects.wind);
        },
        dispose() {
            water?.mesh.dispose(false, true);
            rain?.mesh.dispose();
            contacts?.mesh.dispose();
            pivot.dispose();
        }
    };
}

function createWater(B, scene, base, extent, scale) {
    const mesh = B.MeshBuilder.CreateGround('preview-water', { width: extent, height: extent, subdivisions: 24, updatable: true }, scene);
    mesh.position.copyFrom(base);
    mesh.position.y += scale * .025;
    const material = new B.StandardMaterial('preview-water-surface', scene);
    material.diffuseColor = new B.Color3(.11, .46, .48);
    material.specularColor = new B.Color3(.65, .87, .91);
    material.specularPower = 45;
    material.alpha = .88;
    mesh.material = material;

    const vertices = mesh.getVerticesData(B.VertexBuffer.PositionKind);
    const normals = mesh.getVerticesData(B.VertexBuffer.NormalKind);
    const indices = mesh.getIndices();
    return {
        mesh,
        update(time, wind, rain) {
            const amplitude = scale * (wind ? .012 : .003);
            for (let i = 0; i < vertices.length; i += 3) {
                const x = vertices[i] / scale, z = vertices[i + 2] / scale;
                const waves = Math.sin(15 * x - time * 3) + .45 * Math.sin(26 * (.55 * x - .83 * z) - time * 4);
                const ripples = rain ? .12 * Math.sin(82 * x + 3 * Math.sin(37 * z) - 19 * time) : 0;
                vertices[i + 1] = amplitude * (waves + ripples);
            }
            B.VertexData.ComputeNormals(vertices, indices, normals);
            mesh.updateVerticesData(B.VertexBuffer.PositionKind, vertices);
            mesh.updateVerticesData(B.VertexBuffer.NormalKind, normals);
        }
    };
}

function createRain(B, scene, base, extent, scale) {
    const drops = Array.from({ length: 120 }, () => ({
        x: (Math.random() - .5) * extent, z: (Math.random() - .5) * extent, phase: Math.random(),
        speed: .95 + Math.random() * .35,
        points: [new B.Vector3(), new B.Vector3()]
    }));
    const lines = drops.map(drop => drop.points);
    const mesh = B.MeshBuilder.CreateLineSystem('preview-rain', { lines, updatable: true }, scene);
    mesh.color = new B.Color3(.70, .85, 1);
    mesh.alpha = .55;
    // The moving lines start with empty bounds, so keep them active while rain is enabled.
    mesh.alwaysSelectAsActiveMesh = true;
    return {
        mesh,
        update(time, wind) {
            for (const { x, z, phase, speed, points } of drops) {
                const age = (phase + time * speed) % 1;
                const drift = wind ? (age - .5) * scale * .3 : 0;
                points[0].set(base.x + x + drift, base.y + (1 - age) * scale * 1.25, base.z + z);
                points[1].set(points[0].x + (wind ? scale * .018 : 0), points[0].y - scale * .07, points[0].z);
            }
            B.MeshBuilder.CreateLineSystem(null, { lines, instance: mesh });
        }
    };
}
