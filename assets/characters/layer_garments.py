"""Build separately skinned garments from a single-primitive Innerscene GLB."""

import json
from pathlib import Path
import struct
import sys

from garment_motion import bake
from garment_geometry import Surface, make_boots, make_shirt, make_trousers, transfer_weights


class Glb:
    def __init__(self, source):
        raw = source.read_bytes()
        size = struct.unpack_from("<I", raw, 12)[0]
        self.doc = json.loads(raw[20:20 + size])
        self.binary = bytearray(raw[28 + size:])

    def read(self, index, layout):
        accessor = self.doc["accessors"][index]
        view = self.doc["bufferViews"][accessor["bufferView"]]
        offset = view.get("byteOffset", 0) + accessor.get("byteOffset", 0)
        stride = struct.calcsize(layout)
        return list(struct.iter_unpack(layout, self.binary[offset:offset + stride * accessor["count"]]))

    def append(self, values, layout, component, kind, bounds=False, target=34962):
        self.binary.extend(b"\0" * (-len(self.binary) % 4))
        offset = len(self.binary)
        for value in values:
            self.binary.extend(struct.pack(layout, *value))
        views = self.doc["bufferViews"]
        views.append(dict(buffer=0, byteOffset=offset, byteLength=len(self.binary) - offset, target=target))
        accessors = self.doc["accessors"]
        accessor = dict(bufferView=len(views) - 1, componentType=component, count=len(values), type=kind)
        if bounds:
            axes = tuple(zip(*values))
            accessor.update(min=[min(a) for a in axes], max=[max(a) for a in axes])
        accessors.append(accessor)
        return len(accessors) - 1

    def write(self, output):
        self.binary.extend(b"\0" * (-len(self.binary) % 4))
        self.doc["buffers"][0]["byteLength"] = len(self.binary)
        metadata = json.dumps(self.doc, separators=(",", ":")).encode()
        metadata += b" " * (-len(metadata) % 4)
        output.write_bytes(struct.pack("<4sIIII", b"glTF", 2, 28 + len(metadata) + len(self.binary),
                                       len(metadata), 0x4e4f534a) + metadata
                           + struct.pack("<II", len(self.binary), 0x004e4942) + self.binary)


def layer(glb, surface, weights, animated):
    joint_ids, influences = weights
    indices = [(i,) for face in surface.faces for i in face]
    materials = glb.doc["materials"]
    primitive = dict(attributes=dict(
        POSITION=glb.append(surface.positions, "<fff", 5126, "VEC3", bounds=True),
        NORMAL=glb.append(surface.normals(), "<fff", 5126, "VEC3"),
        JOINTS_0=glb.append(joint_ids, "<BBBB", 5121, "VEC4"),
        WEIGHTS_0=glb.append(influences, "<ffff", 5126, "VEC4")),
        indices=glb.append(indices, "<H", 5123, "SCALAR", target=34963), material=len(materials))
    materials.append(dict(name=surface.name, alphaMode="OPAQUE", doubleSided=True,
        pbrMetallicRoughness=dict(baseColorFactor=[1, 1, 1, 1], metallicFactor=0, roughnessFactor=.88)))
    if animated:
        primitive["targets"] = [
            dict(POSITION=glb.append(shape, "<fff", 5126, "VEC3", bounds=True))
            for shape in (surface.morph, surface.settle)]
    print(f"{surface.name}: {len(surface.positions)} vertices, {len(surface.faces)} triangles")
    return primitive


def build(source, shirt_bake, output):
    glb = Glb(source)
    mesh, = glb.doc["meshes"]
    skin, = mesh["primitives"]
    attributes = skin["attributes"]
    body = tuple(glb.read(attributes[key], layout) for key, layout in (
        ("POSITION", "<fff"), ("JOINTS_0", "<BBBB"), ("WEIGHTS_0", "<ffff")))
    material = glb.doc["materials"][skin["material"]]
    material.update(name="avatar-skin", alphaMode="OPAQUE")
    material["pbrMetallicRoughness"]["roughnessFactor"] = .72
    shirt = json.loads(shirt_bake.read_text())
    surfaces = [make_shirt(shirt), make_trousers(), make_boots()]
    if "hood" in shirt:
        hood = Surface("outfit-hood")
        hood.ring(shirt["hood"]["positions"])
        hood.faces = shirt["hood"]["faces"]
        surfaces.append(hood)
    for surface in surfaces:
        name = surface.name
        if name == "outfit-shirt":
            weights = tuple(zip(*shirt["weights"]))
        elif name == "outfit-hood":
            # The lowered hood rests on the upper back and follows the chest.
            joint = next(i for i, node in enumerate(glb.doc["skins"][0]["joints"])
                         if glb.doc["nodes"][node]["name"] == "spine_03")
            weights = ([(joint, 0, 0, 0)] * len(surface.positions),
                       [(1, 0, 0, 0)] * len(surface.positions))
        else:
            weights = transfer_weights(surface, body)
        garment = layer(glb, surface, weights, animated=name in ("outfit-shirt", "outfit-trousers"))
        # glTF requires equal morph target counts within a mesh. Separate skinned nodes
        # keep animation local to the cloth and keep the body geometry intact.
        meshes = glb.doc["meshes"]
        mesh_index = len(meshes)
        meshes.append(dict(name=name, primitives=[garment]))
        if "targets" in garment:
            meshes[-1].update(weights=[0, 0], extras=dict(targetNames=["fabric-drape", "fabric-settle"]))
        nodes = glb.doc["nodes"]
        skin_node = next(node for node in nodes if node.get("mesh") == 0)
        node_index = nodes.index(skin_node)
        parent = next((node for node in nodes if node_index in node.get("children", [])), None)
        siblings = glb.doc["scenes"][glb.doc["scene"]]["nodes"] if parent is None else parent["children"]
        siblings.append(len(nodes))
        nodes.append({**skin_node, "name": name, "mesh": mesh_index})
    bake(glb)
    glb.write(output)


if __name__ == "__main__":
    build(*map(Path, sys.argv[1:]))
