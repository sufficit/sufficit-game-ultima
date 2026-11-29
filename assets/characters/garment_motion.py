"""Bake skin-safe cloth motion into the existing Ultima character GLBs."""

from pathlib import Path
import struct
import sys

import numpy as np


TARGETS = ("fabric-drape", "fabric-settle", "fabric-forward", "fabric-left", "fabric-right")


def ease(value):
    value = np.clip(value, 0, 1)
    return value * value * (3 - 2 * value)


def release_mask(name, points):
    x, y, z = points.T
    if name == "outfit-trousers":
        return .014 * ease((.43 - y) / .27)
    if name == "outfit-hood":
        return .027 * ease((1.446 - y) / .16) * ease((-.045 - z) / .12)

    hem = ease((1.115 - y) / .186) * (1 - ease((np.abs(x) - .21) / .07))
    long_cuff = ease((np.abs(x) - .32) / .145)
    short_cuff = ease((np.abs(x) - .236) / .068) * ease((1.315 - y) / .105)
    return np.maximum(.022 * hem, .017 * np.maximum(long_cuff, .65 * short_cuff))


def offsets(name, points, normals):
    free = release_mask(name, points)
    # Moving each facing surface outwards leaves the body clearance intact
    # while the other side rests on the skin. Shoulder and waist points
    # outside the free regions have an exact zero delta.
    for axis, sign in ((2, -1), (2, 1), (0, -1), (0, 1)):
        if name == "outfit-hood":
            delta = np.zeros_like(points)
            if axis == 0:
                delta[:, 0] = sign * free
            delta[:, 2] = -free * (1 if axis == 2 and sign < 0 else .22)
            delta[:, 1] = free * (.40 if axis == 2 and sign > 0 else .12)
        else:
            exposure = ease(sign * normals[:, axis])
            delta = normals * (free * exposure)[:, None]
            delta[:, 1] += .15 * free * exposure
        yield delta.tolist()


def set_target(glb, previous, data):
    data = np.asarray(data, dtype=np.float32).tolist()
    if previous is None:
        return glb.append(data, "<fff", 5126, "VEC3", bounds=True)
    accessor = glb.doc["accessors"][previous]
    view = glb.doc["bufferViews"][accessor["bufferView"]]
    start = view.get("byteOffset", 0) + accessor.get("byteOffset", 0)
    for index, point in enumerate(data):
        struct.pack_into("<fff", glb.binary, start + 12 * index, *point)
    accessor["min"] = [min(values) for values in zip(*data)]
    accessor["max"] = [max(values) for values in zip(*data)]
    return previous


def bake(glb):
    for mesh in glb.doc["meshes"]:
        name = mesh.get("name")
        if name not in ("outfit-shirt", "outfit-trousers", "outfit-hood"):
            continue
        primitive, = mesh["primitives"]
        attributes = primitive["attributes"]
        points = np.asarray(glb.read(attributes["POSITION"], "<fff"))
        normals = np.asarray(glb.read(attributes["NORMAL"], "<fff"))
        back, front, left, right = offsets(name, points, normals)
        existing = primitive.get("targets", [])
        indices = {key: value["POSITION"] for key, value in
                   zip(mesh.get("extras", {}).get("targetNames", []), existing)}
        # Preserve the tested ground compression targets for shirt and trousers.
        compression = glb.read(indices["fabric-settle"], "<fff") if "fabric-settle" in indices else [
            (0, 0, .022 * value) for value in ease((-.055 - points[:, 2]) / .10)]
        primitive["targets"] = [dict(POSITION=set_target(glb, indices.get(key), data))
                                for key, data in zip(TARGETS, (back, compression, front, left, right))]
        mesh["weights"] = [0] * len(TARGETS)
        mesh.setdefault("extras", {})["targetNames"] = TARGETS


if __name__ == "__main__":
    from layer_garments import Glb

    source, output = map(Path, sys.argv[1:])
    glb = Glb(source)
    bake(glb)
    glb.write(output)
