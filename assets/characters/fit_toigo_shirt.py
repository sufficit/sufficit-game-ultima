"""Fit the CC0 Toigo shirt to the Innerscene preview's metre-scale bind pose."""

import json
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
from bake_cotton_shirt import body_collider, mesh_object, transfer
from shirt_pose_corrective import correct_lowered_arms


def read_source(path):
    points, faces = [], []
    for line in path.read_text().splitlines():
        fields = line.split()
        if fields[:1] == ["v"]:
            points.append(tuple(map(float, fields[1:])))
        if fields[:1] == ["f"]:
            faces.append(tuple(int(value.split("/")[0]) - 1 for value in fields[1:]))
    if len(points) != 1391 or len(faces) != 1350 or any(len(face) != 4 for face in faces):
        raise ValueError("Expected the original quad mesh of the CC0 Toigo Basic Tucked T-Shirt")
    return np.asarray(points), faces


def fit_pattern(points):
    # MakeHuman OBJ coordinates are in decimetres, with Y up and the
    # floor below the origin. Keep the authored collar and armhole loops.
    points = points * .1 + (0, .8175, 0)
    x, height, z = points.T
    hem = np.clip((1.195 - height) / .16, 0, 1)
    shoulder = np.clip((height - 1.25) / .20, 0, 1)
    back = np.clip((.05 - z) / .105, 0, 1)
    x *= 1 + .15 * hem
    z += .013 * hem
    height -= (.102 + .064 * back) * hem**2 + .027 * shoulder
    # Let the original tucked hem fall over the trousers. Keep their
    # clearance in the lower courses, leaving the authored chest intact.
    lower = np.clip((1.055 - height) / .10, 0, 1)
    direction = np.arctan2((z - .024) / .144, x / .190)
    radius = np.hypot(x / .190, (z - .024) / .144)
    ease = np.maximum(0, 1 - radius) * lower
    x += ease * .190 * np.cos(direction)
    z += ease * .144 * np.sin(direction)
    # Keep room at the underarm when the game lowers the upper arm from
    # the bind pose. Fade to the source silhouette at the cuff and chest.
    armhole = np.maximum(0, 1 - np.abs(np.abs(x) - .205) / .075)
    armhole *= np.maximum(0, 1 - np.abs(height - 1.26) / .10)
    z += .021 * armhole * np.clip((z - .018) / .035, -1, 1)
    return points


def dress(points, faces, body):
    # Push points out along the intended cloth surface direction. Match
    # facing normals so the armhole never snaps to the opposite surface.
    skin = BVHTree.FromPolygons([v.co for v in body.data.vertices],
                               [p.vertices for p in body.data.polygons],
                               all_triangles=True)
    garment = mesh_object("Fitted Toigo shirt", points, faces)
    coordinates_local = [vertex.co.copy() for vertex in garment.data.vertices]
    normals = [vertex.normal.copy() for vertex in garment.data.vertices]
    for index, (position, normal) in enumerate(zip(coordinates_local, normals)):
        height = position.z
        shoulder = min(1, max(0, (abs(position.x) - .105) / .070), max(0, (height - 1.18) / .085))
        target = .012 + .010 * shoulder
        # Cast from outside the cloth toward the body; an aligned hit can
        # be ahead of or behind the unmoved cloth vertex.
        nearest, facing, _, distance = skin.ray_cast(position + normal * .07, -normal, .13)
        if nearest is not None and facing.dot(normal) > .25 and distance < .07 + target:
            position += normal * (.07 + target - distance)
        else:
            nearest, facing, _, distance = skin.find_nearest(position)
            if facing.dot(normal) > .35:
                offset = target - (position - nearest).dot(facing)
                if offset > 0:
                    position += facing * offset
        garment.data.vertices[index].co = position
    garment.data.update()
    return garment


def smooth_armhole_weights(garment, weights, joint_count):
    # Average only the seam transition between the chest and the sleeve.
    # The separate collar, side seam and outer cuffs keep their transfer.
    neighbors = [[] for _ in weights]
    for a, b in (edge.vertices for edge in garment.data.edges):
        neighbors[a].append(b)
        neighbors[b].append(a)
    dense = np.zeros((len(weights), joint_count))
    for index, (joints, strength) in enumerate(weights):
        np.add.at(dense[index], joints, strength)
    for _ in range(3):
        next_weights = dense.copy()
        for vert, connected in zip(garment.data.vertices, neighbors):
            x = abs(vert.co.x)
            if .125 < x < .255 and 1.16 < vert.co.z < 1.38:
                blend = .48 * (1 - abs(x - .19) / .065)
                next_weights[vert.index] += blend * (dense[connected].mean(axis=0) - dense[vert.index])
        dense = next_weights
    result = []
    for row in dense:
        ids = np.argsort(-row)[:4]
        value = row[ids]
        result.append((np.where(value > 0, ids, 0).tolist(), (value / sum(value)).tolist()))
    return result


def main(source, obj, output):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    body = body_collider(source)
    points, faces = read_source(obj)
    garment = dress(fit_pattern(points), faces, body)
    weights = smooth_armhole_weights(garment, transfer(garment, body), len(body.vertex_groups))
    game_points = [(v.co.x, v.co.z, -v.co.y) for v in garment.data.vertices]
    corrected = correct_lowered_arms(source, game_points, faces, weights)
    output.write_text(json.dumps(dict(positions=corrected, faces=faces, weights=weights)))
    print(f"Fitted {len(game_points)} vertices and {2 * len(faces)} triangles")


if __name__ == "__main__":
    main(*map(Path, sys.argv[sys.argv.index("--") + 1:]))
