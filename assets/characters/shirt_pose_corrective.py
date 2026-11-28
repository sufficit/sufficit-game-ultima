"""Relax the sleeve in the game's lowered-arm pose, then undo linear skinning."""

import math

import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

from layer_garments import Glb


# Match the upper arm rest correction in character-skin-preview.js.
ARM_DROP_RADIANS = .575


def lowered_arm_transforms(glb):
    skin, = glb.doc["skins"]
    nodes = glb.doc["nodes"]
    joint_ids = skin["joints"]
    bind = np.asarray(glb.read(skin["inverseBindMatrices"], "<16f")).reshape(-1, 4, 4).transpose(0, 2, 1)
    pivots = np.linalg.inv(bind)[:, :3, 3]
    transforms = np.repeat(np.eye(4)[None, :, :], len(joint_ids), axis=0)
    for side, sign in (("l", -1), ("r", 1)):
        arm = next(i for i in joint_ids if nodes[i]["name"] == f"upperarm_{side}")
        pivot = pivots[joint_ids.index(arm)]
        c, s = math.cos(ARM_DROP_RADIANS), sign * math.sin(ARM_DROP_RADIANS)
        rotation = np.array(((c, -s, 0), (s, c, 0), (0, 0, 1)))
        branch = [arm]
        while branch:
            bone = branch.pop()
            transform = transforms[joint_ids.index(bone)]
            transform[:3, :3] = rotation
            transform[:3, 3] = pivot - rotation @ pivot
            branch.extend(nodes[bone].get("children", []))
    return transforms


def blend(transforms, joints, weights):
    return np.einsum("vk,vkij->vij", weights, transforms[joints])


def pose(points, matrices):
    return np.einsum("vij,vj->vi", matrices[:, :3, :3], points) + matrices[:, :3, 3]


def body_surface(glb, transforms):
    primitive, = glb.doc["meshes"][0]["primitives"]
    attributes = primitive["attributes"]
    points = np.asarray(glb.read(attributes["POSITION"], "<fff"))
    joints = np.asarray(glb.read(attributes["JOINTS_0"], "<BBBB"))
    weights = np.asarray(glb.read(attributes["WEIGHTS_0"], "<ffff"))
    triangles = np.asarray(glb.read(primitive["indices"], "<H")).reshape(-1, 3)
    return BVHTree.FromPolygons(pose(points, blend(transforms, joints, weights)), triangles,
                                all_triangles=True)


def armhole_patch(points, faces):
    neighbors = [set() for _ in points]
    edges = {}
    for face in faces:
        for a, b in zip(face, face[1:] + face[:1]):
            neighbors[a].add(b)
            neighbors[b].add(a)
            key = min(a, b), max(a, b)
            edges[key] = edges.get(key, 0) + 1
    boundary = {i for edge, count in edges.items() if count == 1 for i in edge}
    for i, (x, y, _) in enumerate(points):
        # Keep the cuff, collar, and underarm-to-torso transition anchored.
        if i in boundary:
            continue
        sleeve = max(0, 1 - abs(abs(x) - .205) / .100)
        height = max(0, 1 - abs(y - 1.267) / .085)
        if sleeve * height > .02:
            yield i, sorted(neighbors[i]), sleeve * height


def correct_lowered_arms(source, points, quads, weights):
    glb = Glb(source)
    transforms = lowered_arm_transforms(glb)
    indices, strengths = zip(*weights)
    matrices = blend(transforms, np.asarray(indices), np.asarray(strengths))
    bind = np.asarray(points)
    lowered = pose(bind, matrices)
    fitted = lowered.copy()
    skin = body_surface(glb, transforms)
    patch = list(armhole_patch(bind, quads))
    for _ in range(10):
        next_fit = fitted.copy()
        for vertex, neighbors, influence in patch:
            delta = .62 * influence * (fitted[neighbors].mean(axis=0) - fitted[vertex])
            point = fitted[vertex] + delta
            nearest, normal, _, _ = skin.find_nearest(Vector(point))
            clearance = (Vector(point) - nearest).dot(normal)
            if clearance < .009:
                point += np.asarray(normal) * min(.009 - clearance, .008) * min(1, 2 * influence)
            movement = point - lowered[vertex]
            length = np.linalg.norm(movement)
            next_fit[vertex] = lowered[vertex] + movement * min(1, .022 / max(length, 1e-9))
        fitted = next_fit
    # A vertex delta transforms with the linear part of its blended matrix.
    # Baking its inverse into the bind positions keeps the runtime rig intact.
    delta = np.linalg.solve(matrices[:, :3, :3], (fitted - lowered)[..., None])[..., 0]
    print(f"Lowered-arm corrective: {len(patch)} vertices, max {np.max(np.linalg.norm(delta, axis=1)):.4f} m")
    return (bind + delta).tolist()
