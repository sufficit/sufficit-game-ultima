/** Apply the same verified leaf card shapes used by the WebGPU scene to Babylon meshes. */
export function createCanopy(B, model, shapes, vegetation) {
    const parts = [];
    for (const mesh of model.meshes) {
        if (!mesh.getTotalVertices()) continue;
        const shape = shapes?.find(([name, a]) => name === mesh.material?.name && a.length === mesh.getTotalVertices() * 3);
        if (!shape) continue;
        const rest = Float32Array.from(mesh.getVerticesData(B.VertexBuffer.PositionKind));
        const current = rest.slice();
        mesh.setVerticesData(B.VertexBuffer.PositionKind, current, true);
        parts.push({ mesh, rest, current, a: shape[1], b: shape[2] });
    }
    const materials = vegetation ? model.materials.filter(material => material.albedoColor && Number.isFinite(material.roughness))
        .map(material => ({ material, color: material.albedoColor.clone(), roughness: material.roughness })) : [];
    let previousA = 0, previousB = 0, wetness = 0;

    return (time, step, wind, rain) => {
        const a = (wind ? .7 * Math.sin(3.7 * time) + .17 * Math.sin(8.1 * time) : 0)
            + (rain ? .19 * Math.sin(10.3 * time) * Math.max(0, Math.sin(4.2 * time)) ** 3 : 0);
        const b = (wind ? .68 * Math.cos(4.9 * time) : 0)
            + (rain ? .16 * Math.sin(13.1 * time) * Math.max(0, Math.cos(5.3 * time)) ** 3 : 0);
        if (a !== previousA || b !== previousB) {
            for (const part of parts) {
                for (let i = 0; i < part.current.length; i++) part.current[i] = part.rest[i] + a * part.a[i] + b * part.b[i];
                part.mesh.updateVerticesData(B.VertexBuffer.PositionKind, part.current);
            }
            previousA = a;
            previousB = b;
        }

        const next = Math.max(0, Math.min(.92, wetness + (rain ? .29 : -.16) * step));
        if (next !== wetness) {
            wetness = next;
            for (const { material, color, roughness } of materials) {
                color.scaleToRef(1 - .32 * wetness, material.albedoColor);
                material.roughness = roughness * (1 - wetness) + .18 * wetness;
            }
        }
    };
}

/** Draw incoming drops and short splashes at sampled contacts on the canopy. */
export function createContacts(B, scene, root, points, height) {
    const contacts = [];
    for (let i = 0; i < points.length; i += 3) contacts.push(new B.Vector3(points[i], points[i + 1], points[i + 2]));
    const lines = Array.from({ length: contacts.length * 3 }, () => [new B.Vector3(), new B.Vector3()]);
    const mesh = B.MeshBuilder.CreateLineSystem('preview-rain-contacts', { lines, updatable: true }, scene);
    mesh.alwaysSelectAsActiveMesh = true;
    mesh.alpha = .72;
    mesh.color = new B.Color3(.66, .86, 1);
    const offsets = [[-.55, .72, .36], [.68, .54, .22], [.21, .85, -.48]];
    const world = new B.Vector3();

    return {
        mesh,
        update(time, wind) {
            const transform = root.computeWorldMatrix(true);
            for (let i = 0; i < contacts.length; i++) {
                B.Vector3.TransformCoordinatesToRef(contacts[i], transform, world);
                const phase = (time * 1.23 + i * .618034) % 1;
                const beforeHit = (1 - phase) * height;
                for (let j = 0; j < 3; j++) {
                    const [start, end] = lines[3 * i + j];
                    if (phase < .17) {
                        const [x, y, z] = offsets[j];
                        const spread = height * (.012 + phase * .07);
                        start.copyFrom(world);
                        end.set(world.x + spread * x, world.y + spread * y, world.z + spread * z);
                    } else if (phase > .67 && j === 0) {
                        const drift = wind ? .45 : 0;
                        start.set(world.x - drift * beforeHit, world.y + beforeHit, world.z);
                        const tip = Math.max(0, beforeHit - height * .045);
                        end.set(world.x - drift * tip, world.y + tip, world.z);
                    } else {
                        start.copyFrom(world);
                        end.copyFrom(world);
                    }
                }
            }
            B.MeshBuilder.CreateLineSystem(null, { lines, instance: mesh });
        }
    };
}
