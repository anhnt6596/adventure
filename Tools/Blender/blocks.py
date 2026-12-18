# The code-built figures as models: for each Tools/Blender/blocks/<Figure>.json (written by Unity's
# DogvsCat/Models/Dump figures, see BlockBake.cs) one Resources/Models/<Figure>.fbx, the same boxes the code builds.
# One mesh per pivot, named "@<path>" (the pivot's path from the figure's root, as BlockBake.Key writes it), its
# vertices in that pivot's frame; and "#<path>", the boxes of that pivot that cast a ground shadow. Unity hangs each
# on its pivot (FigureModel.Attach).

import glob
import json
import math
import os

import bmesh
import bpy
from mathutils import Matrix, Vector

from lib import MODELS, ROOT, Figure, Frame, Obj, box, turn_for_unity, _lin

BLOCKS = os.path.join(ROOT, "blocks")


def names():
    return sorted(os.path.splitext(os.path.basename(p))[0] for p in glob.glob(os.path.join(BLOCKS, "*.json")))


def build(name):
    with open(os.path.join(BLOCKS, name + ".json"), encoding="utf-8") as f:
        data = json.load(f)
    fig = Figure(name, 1.0)
    meshes = {}

    def mesh(prefix, key):
        if (prefix, key) not in meshes:
            meshes[(prefix, key)] = Obj(fig, prefix + key, (0, 0, 0))
        return meshes[(prefix, key)]

    for c in data["cubes"]:
        e = c["m"]
        m = Matrix([e[0:4], e[4:8], e[8:12], e[12:16]])
        r, g, b, a = c["c"]
        color = (r, g, b, a)
        box(Frame(m, mesh("@", c["key"])), (0, 0, 0), (1, 1, 1), color)
        if c["s"]:
            box(Frame(m, mesh("#", c["key"])), (0, 0, 0), (1, 1, 1), color)
    return export(name, list(meshes.values()))


def export(name, objs):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mat = bpy.data.materials.new("Figure")
    root = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(root)
    made = []
    for o in objs:
        bmesh.ops.recalc_face_normals(o.bm, faces=o.bm.faces[:])
        me = bpy.data.meshes.new(o.name)
        o.bm.to_mesh(me)
        o.bm.free()
        me.materials.append(mat)
        me.color_attributes.active_color_name = "Col"
        me.color_attributes.render_color_index = me.color_attributes.find("Col")
        # The colours as written are the figure's own numbers (as C# Colors): stored linear, written back out as sRGB.
        for d in me.color_attributes["Col"].data:
            r, g, b, a = d.color
            d.color = (_lin(r), _lin(g), _lin(b), a)
        ob = bpy.data.objects.new(o.name, me)
        if ob.name != o.name:
            raise RuntimeError("Blender renamed %s to %s (too long?)" % (o.name, ob.name))
        bpy.context.collection.objects.link(ob)
        ob.parent = root
        made.append(ob)
    for ob in made:
        ob.select_set(True)
        bpy.context.view_layer.objects.active = ob
    if made:
        bpy.ops.object.shade_auto_smooth(angle=math.radians(40))
    turn_for_unity(made)
    os.makedirs(MODELS, exist_ok=True)
    path = os.path.join(MODELS, name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=False, object_types={'EMPTY', 'MESH'},
        axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL',
        mesh_smooth_type='FACE', add_leaf_bones=False, use_mesh_modifiers=True, bake_anim=False,
        colors_type='SRGB')
    print("FIGURE_DONE", path)
    return path
