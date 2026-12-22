"""Run with Blender after build.py -- CatForts. Compare imported FBX faces to the source blocks."""
import json
from pathlib import Path
import subprocess
import sys

import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import lib
from dog_ship import Quads


def check(data):
    name = data["name"]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=lib.model_path(name + ".fbx"), colors_type='SRGB',
                             bake_space_transform=True)
    scene = bpy.context.scene.objects
    # Undo the half turn that lib.finish applies just before export.
    lib.turn_for_unity(scene)
    bpy.context.view_layer.update()
    fig = lib.Figure(name)
    names = {None: name}
    for m in data["movers"]:
        names[m["name"]] = m["name"] + ("<" + m["parent"] if m["parent"] else "")
    assert len(scene) == len(names) + len(data["spots"]), name
    for m in data["movers"] + data["spots"]:
        obj = scene[names.get(m["name"], m["name"])]
        assert (obj.matrix_world.translation - fig.u2b(m["at"])).length < .0001, (name, obj.name)
    faces = {key: [] for key in names}
    for p in data["parts"]:
        matrix = Matrix([p["m"][i:i+4] for i in range(0, 16, 4)]).transposed()
        corners = [fig.u2b(matrix @ Vector(((i >> 2) - .5, (i >> 1 & 1) - .5, (i & 1) - .5))) for i in range(8)]
        for k, quad in enumerate(Quads):
            if p["h"] & (1 << k):
                continue
            verts = [corners[i] for i in quad]
            center = sum(verts, Vector()) / 4
            faces[p["mover"]].append((center, verts, p, center - fig.u2b(matrix.translation)))
    for key, expected in faces.items():
        obj = scene[names[key]]
        mesh = obj.data
        assert len(mesh.polygons) == len(expected), (name, key)
        colors = mesh.color_attributes["Col"].data
        for face in mesh.polygons:
            pos = obj.matrix_world @ face.center
            idx = min(range(len(expected)), key=lambda i: (expected[i][0] - pos).length_squared)
            center, verts, p, outward = expected.pop(idx)
            assert (center - pos).length < .0001, (name, key, center, pos)
            assert (obj.matrix_world.to_3x3() @ face.normal).dot(outward) > 0, (name, key, "normal", center)
            mat = mesh.materials[face.material_index].name
            assert mat == ("Figure" if p["t"] else "FigureNoShadows"), (name, key, mat)
            for i in face.loop_indices:
                point = obj.matrix_world @ mesh.vertices[mesh.loops[i].vertex_index].co
                assert min((v - point).length for v in verts) < .0001, (name, key, point)
                rgba = lib.SIDE if p["side"] else lib.rgb(*p["c"])
                assert max(abs(a-b) for a,b in zip(colors[i].color_srgb,rgba)) < .0041, (name, key, rgba, tuple(colors[i].color_srgb))
    return sum(len(o.data.polygons) * 2 for o in scene if o.type == 'MESH')


models = json.loads(subprocess.check_output(["node", str(Path(lib.ROOT, "cat_forts_dump.mjs"))]))
assert len(models) == 19
for data in models.values():
    print(data["name"], len(data["parts"]) * 12, "->", check(data))
