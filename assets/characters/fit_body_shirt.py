"""Cut a separate, lightly offset shirt from the skinned Innerscene body."""

import argparse
import json
from pathlib import Path
import sys

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from bake_cotton_shirt import mesh_object
from layer_garments import Glb


SHIRT_TRIANGLE_BUDGET = 2700


def clip(polygon, plane):
    """Clip a triangle polygon, interpolating the source skin data at each cut."""
    result = []
    for a, b in zip(polygon[-1:] + polygon[:-1], polygon):
        da, db = plane(*a[:3]), plane(*b[:3])
        if (da >= 0) != (db >= 0):
            result.append(a + da / (da - db) * (b - a))
        if db >= 0:
            result.append(b)
    return result


def source_mesh(glb):
    primitive, = glb.doc["meshes"][0]["primitives"]
    attributes = primitive["attributes"]
    positions = np.asarray(glb.read(attributes["POSITION"], "<fff"))
    joints = np.asarray(glb.read(attributes["JOINTS_0"], "<BBBB"))
    weights = np.asarray(glb.read(attributes["WEIGHTS_0"], "<ffff"))
    dense = np.zeros((len(positions), len(glb.doc["skins"][0]["joints"])))
    np.add.at(dense, (np.arange(len(positions))[:, None], joints), weights)
    index_format = {5123: "<H", 5125: "<I"}[glb.doc["accessors"][primitive["indices"]]["componentType"]]
    triangles = np.asarray(glb.read(primitive["indices"], index_format)).reshape(-1, 3)
    return np.column_stack((positions, dense)), triangles


def cut_shirt(vertices, triangles, long_sleeves=False):
    # Metre-scale cuts in the source A-pose. Shape the front neckline and
    # angle the short cuffs across the arms instead of along a world axis.
    cuts = (
        lambda x, y, z: y - .930,
        lambda x, y, z: 1.452 - y - .50 * max(0, z - .022),
    )
    if long_sleeves:
        # Use the source forearm axis and cut just above the wrist pivot.
        cuts += (lambda x, y, z: .128 * (.456 - abs(x)) + .122 * (y - 1.051) + .181 * (.173 - z),)
    else:
        cuts += (
            lambda x, y, z: .313 - x + .52 * (y - 1.28),
            lambda x, y, z: .313 + x + .52 * (y - 1.28),
        )
    mesh, faces, indices = [], [], {}
    for triangle in triangles:
        polygon = list(vertices[triangle])
        for plane in cuts:
            polygon = clip(polygon, plane)
            if len(polygon) < 3:
                break
        if len(polygon) < 3:
            continue
        face = []
        for vertex in polygon:
            # The source separates some UV vertices at the same position.
            # Weld the shirt around these seams before building its borders.
            key = tuple(np.round(vertex[:3], 6))
            if key not in indices:
                indices[key] = len(mesh)
                mesh.append(vertex)
            face.append(indices[key])
        for i in range(1, len(face) - 1):
            tri = (face[0], face[i], face[i + 1])
            if len(set(tri)) == 3:
                faces.append(tri)
    return np.asarray(mesh), faces


def fit(points, normals):
    normals = normals / np.linalg.norm(normals, axis=1, keepdims=True)
    # Clearance is measured in metres. A small amount of ease at the
    # hem leaves room for the waistband and the existing fabric motion.
    hem = np.clip((1.065 - points[:, 1]) / .135, 0, 1)
    points += normals * (.005 + .006 * hem[:, None])
    x, y, z = points.T
    # Keep the front and back of the hem outside the trousers near the
    # waistband. The correction tapers before reaching the ribcage.
    courses = (.903, .950, .999, 1.115)
    width = np.interp(y, courses, (.197, .187, .172, .154))
    depth = np.interp(y, courses, (.152, .146, .134, .120))
    center = .030
    radius = np.hypot(x / width, (z - center) / depth)
    waistband = np.clip((1.115 - y) / .105, 0, 1)
    waistband = waistband**2 * (3 - 2 * waistband)
    ease = np.maximum(0, 1 / np.maximum(radius, .1) - 1) * waistband
    x *= 1 + ease
    z += (z - center) * ease
    return points


def simplify(points, faces, skin_weights):
    shirt = mesh_object("Body-fitted shirt", points, faces)
    for joint in range(skin_weights.shape[1]):
        group = shirt.vertex_groups.new(name=str(joint))
        for index in np.flatnonzero(skin_weights[:, joint] > 0):
            group.add([int(index)], float(skin_weights[index, joint]), "REPLACE")
    # Collapse connected geometry after welding the source UV seams. This
    # preserves closed garment borders and interpolates the bone groups.
    bpy.context.view_layer.objects.active = shirt
    decimate = shirt.modifiers.new("Shirt triangle budget", "DECIMATE")
    decimate.ratio = min(1, SHIRT_TRIANGLE_BUDGET / len(faces))
    bpy.ops.object.modifier_apply(modifier=decimate.name)
    shirt.data.calc_loop_triangles()
    return shirt


def main(source, output, long_sleeves=False):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    vertices, triangles = source_mesh(Glb(source))
    mesh, faces = cut_shirt(vertices, triangles, long_sleeves)
    shirt = simplify(mesh[:, :3], faces, mesh[:, 3:])
    points = np.asarray([(v.co.x, v.co.z, -v.co.y) for v in shirt.data.vertices])
    normals = np.asarray([(v.normal.x, v.normal.z, -v.normal.y) for v in shirt.data.vertices])
    points = fit(points, normals).tolist()
    faces = [list(face.vertices) for face in shirt.data.loop_triangles]
    weights = []
    for vertex in shirt.data.vertices:
        groups = sorted(((g.weight, g.group) for g in vertex.groups if g.weight >= .001),
                        reverse=True)[:4]
        total = sum(weight for weight, _ in groups)
        if total == 0:
            raise ValueError(f"Unweighted shirt vertex {vertex.index}")
        groups.extend([(0, 0)] * (4 - len(groups)))
        weights.append(([joint for _, joint in groups], [weight / total for weight, _ in groups]))
    garment = dict(positions=points, faces=faces, weights=weights, fit="close")
    if long_sleeves:
        from outfit_hood import make_hood
        garment["hood"] = make_hood()
    output.write_text(json.dumps(garment, separators=(",", ":")))
    print(f"Body-fitted shirt: {len(points)} vertices, {len(faces)} triangles")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--long-sleeve", action="store_true")
    options = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
    main(options.source, options.output, options.long_sleeve)
