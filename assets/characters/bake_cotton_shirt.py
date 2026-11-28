"""Sew a cotton shirt in Blender and bake a skinned, game-ready rest shape."""

import json
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
from cotton_pattern import make_pattern
from garment_geometry import make_trousers
from layer_garments import Glb


def coordinates(points):
    return [(x, -z, y) for x, y, z in points]


def mesh_object(name, points, faces, edges=()):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(coordinates(points), edges, faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def body_collider(source):
    glb = Glb(source)
    primitive, = glb.doc["meshes"][0]["primitives"]
    attributes = primitive["attributes"]
    points = glb.read(attributes["POSITION"], "<fff")
    index_format = {5123: "<H", 5125: "<I"}[glb.doc["accessors"][primitive["indices"]]["componentType"]]
    indices = [i for (i,) in glb.read(primitive["indices"], index_format)]
    faces = [indices[i:i + 3] for i in range(0, len(indices), 3)]
    body = mesh_object("Body", points, faces)
    body.modifiers.new("Cotton collision", "COLLISION")
    body.collision.thickness_outer = .004
    joints = glb.read(attributes["JOINTS_0"], "<BBBB")
    weights = glb.read(attributes["WEIGHTS_0"], "<ffff")
    groups = [body.vertex_groups.new(name=str(index)) for index in range(len(glb.doc["skins"][0]["joints"]))]
    for i, (row, strength) in enumerate(zip(joints, weights)):
        for joint, weight in zip(row, strength):
            if weight > 0:
                groups[joint].add([i], weight, "REPLACE")
    return body


def waistband_collider():
    trousers = make_trousers()
    faces = [face for face in trousers.faces if all(trousers.positions[i][1] > .76 for i in face)]
    waistband = mesh_object("Trouser waist", trousers.positions, faces)
    waistband.modifiers.new("Waistband collision", "COLLISION")
    waistband.collision.thickness_outer = .004


def bake(shirt):
    collar = shirt.vertex_groups.new(name="Collar and shoulder pins")
    for vert in shirt.data.vertices:
        x, _, height = vert.co
        if height >= 1.405:
            # Keep the collar fixed and guide the upper shoulder as the sleeves settle.
            weight = 1 if abs(x) < .115 else min(.85, (height - 1.397) * 34)
            collar.add([vert.index], weight, "REPLACE")
    cloth = shirt.modifiers.new("Cotton", "CLOTH")
    settings = cloth.settings
    settings.quality = 10
    settings.mass = .15
    settings.tension_stiffness = settings.compression_stiffness = 22
    settings.shear_stiffness = 16
    settings.bending_stiffness = .38
    settings.air_damping = 4
    settings.vertex_group_mass = collar.name
    settings.use_sewing_springs = True
    settings.sewing_force_max = 18
    cloth.collision_settings.distance_min = .005
    cloth.collision_settings.collision_quality = 5
    scene = bpy.context.scene
    scene.render.fps = 24
    cloth.point_cache.frame_start = 1
    cloth.point_cache.frame_end = 38
    for frame in range(1, 39):
        scene.frame_set(frame)
        evaluated = shirt.evaluated_get(bpy.context.evaluated_depsgraph_get())
        positions = np.array([tuple(v.co) for v in evaluated.data.vertices])
    return positions


def transfer(shirt, body):
    for source in body.vertex_groups:
        shirt.vertex_groups.new(name=source.name)
    weights = shirt.modifiers.new("Barycentric skin weights", "DATA_TRANSFER")
    weights.object = body
    weights.use_vert_data = True
    weights.data_types_verts = {"VGROUP_WEIGHTS"}
    weights.vert_mapping = "POLYINTERP_NEAREST"
    weights.layers_vgroup_select_src = "ALL"
    weights.layers_vgroup_select_dst = "NAME"
    bpy.context.view_layer.objects.active = shirt
    bpy.ops.object.modifier_apply(modifier=weights.name)
    result = []
    for vertex in shirt.data.vertices:
        active = sorted(((group.weight, group.group) for group in vertex.groups if group.weight >= .001),
                        reverse=True)[:4]
        if not active:
            raise ValueError(f"Unweighted cotton vertex {vertex.index}")
        total = sum(weight for weight, _ in active)
        active.extend([(0, 0)] * (4 - len(active)))
        result.append(([joint for _, joint in active], [weight / total for weight, _ in active]))
    return result


def relax_seams(points, quads, shared):
    neighbors = [set() for _ in points]
    for face in quads:
        for a, b in zip(face, face[1:] + face[:1]):
            neighbors[a].add(b)
            neighbors[b].add(a)
    # Smooth only the sewn edge and its first course. Preserve the volume
    # of the shoulder and the larger folds that the simulation produced.
    near = set(shared)
    near.update(neighbor for i in shared for neighbor in neighbors[i])
    for _ in range(2):
        relaxed = points.copy()
        for i in near:
            blend = .25 if i in shared else .10
            relaxed[i] += blend * (np.mean(points[sorted(neighbors[i])], axis=0) - points[i])
        points = relaxed
    return points


def clear_body(points, body):
    # Restore local clearance after sewing. Fitted cotton needs little ease
    # at the torso; the shoulder needs extra space when the upper arm rotates.
    surface = BVHTree.FromPolygons([v.co for v in body.data.vertices],
                                   [p.vertices for p in body.data.polygons],
                                   all_triangles=True)
    for i, (x, y, z) in enumerate(points):
        if y < .96 or y > 1.42:
            continue
        shoulder = min(1, max(0, (abs(x) - .10) / .055), max(0, (y - 1.155) / .095))
        clearance_target = .010 + .024 * shoulder
        position = Vector((x, -z, y))
        nearest, normal, _, _ = surface.find_nearest(position)
        clearance = (position - nearest).dot(normal)
        if clearance < clearance_target:
            offset = normal * (clearance_target - clearance)
            points[i] += (offset.x, offset.z, -offset.y)


def main(source, output):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    body = body_collider(source)
    waistband_collider()
    original, panels, points, faces, stitches, sewing_map = make_pattern()
    pattern = mesh_object("Cut cotton panels", points, faces, stitches)
    baked = bake(pattern)
    bv = baked[:, [0, 2, 1]] * (1, 1, -1)
    # Merge the sewn edges so the game never renders an opening between panels.
    moved = np.zeros((len(original), 3))
    counts = np.zeros(len(original))
    np.add.at(moved, sewing_map, bv)
    np.add.at(counts, sewing_map, 1)
    sewn = moved[counts > 0] / counts[counts > 0, None]
    order = np.cumsum(counts > 0) - 1
    quads = [tuple(int(order[i]) for i in face) for panel in panels for face in panel]
    shared = {int(order[i]) for i in np.flatnonzero(counts > 1) if original[i][1] >= 1.185}
    sewn = relax_seams(sewn, quads, shared)
    clear_body(sewn, body)
    if not np.isfinite(sewn).all():
        raise ValueError("The cloth solve returned non-finite vertices")
    fit = mesh_object("Sewn cotton shirt", sewn, quads)
    weights = transfer(fit, body)
    data = dict(positions=sewn.tolist(), faces=quads, weights=weights)
    output.write_text(json.dumps(data, separators=(",", ":")))
    displacement = np.linalg.norm(sewn - np.asarray(original)[counts > 0], axis=1)
    print(f"Sewn {len(stitches)} edges, {len(sewn)} vertices, {len(quads)} quads, "
          f"median gravity displacement {np.median(displacement):.4f} m")


if __name__ == "__main__":
    main(*map(Path, sys.argv[sys.argv.index("--") + 1:]))
