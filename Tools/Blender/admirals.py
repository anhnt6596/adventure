# The admirals as models (Docs/art/ADMIRALS.md): blender -b -P Tools/Blender/admirals.py [-- <Name> ...]
# Run by Tools/Blender/admirals_export.js. Each Tools/Blender/admirals/<Name>.glb (a piece of an admiral from
# Docs/ui-mockups/admirals.html?export: his seated or standing body, his head, his held prop, or his table's things) becomes
# Resources/Models/<Name>.fbx, one mesh, and Resources/Models/<Name>Skin.png, its look: every face's paint (the
# mockup's colours and painted pictures) baked onto one texture over a fresh UV layout. In Unity the mesh's one
# material slot, ClothNoShadows, takes the skin as its picture (Game/Cloth: lit, casts, receives no shadow).
# In the game the mockup's x, y, z are Unity's own x, y, z, as for the ship (dog_ship.py, through lib.py's u2b and
# turn_for_unity): Unity reads a model's Blender x, y, z as x, z, y, and the glTF import gives the mockup's x, y, z as
# Blender x, -z, y, so y is mirrored back (the faces turned out again). admirals.html?export samples the move and the
# table's place in the same frame, unchanged.

import glob
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from lib import MODELS

SRC = os.path.join(HERE, "admirals")
SKIN = 1024          # the skin's size in pixels
MARGIN = 4           # pixels painted past each island's edge, so no seam shows at a distance


def build(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(SRC, name + ".glb"))
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in list(bpy.context.scene.objects):
        if o is not ob:
            bpy.data.objects.remove(o, do_unlink=True)
    # A face drawn from both sides in the mockup (a parasol's canopy: one thin sheet) is doubled, the copy facing the
    # other way: the game draws each face from its front only.
    both = {i for i, m in enumerate(ob.data.materials) if m and not m.use_backface_culling}
    if both:
        bm = bmesh.new()
        bm.from_mesh(ob.data)
        made = bmesh.ops.duplicate(bm, geom=[f for f in bm.faces if f.material_index in both])['geom']
        bmesh.ops.reverse_faces(bm, faces=[g for g in made if isinstance(g, bmesh.types.BMFace)])
        bm.to_mesh(ob.data)
        bm.free()
    ob.data.transform(Matrix.Scale(-1, 4, (0, 1, 0)))
    ob.data.flip_normals()
    ob.name = ob.data.name = name

    # A fresh UV layout for the skin; the mockup's own UVs stay for the bake to read its pictures through.
    painted = ob.data.uv_layers[0].name if ob.data.uv_layers else None
    skin_uv = ob.data.uv_layers.new(name="Skin").name
    ob.data.uv_layers.active = ob.data.uv_layers[skin_uv]
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.004, scale_to_bounds=True)
    bpy.ops.object.mode_set(mode='OBJECT')

    # Bake every material's base colour (no light) onto the skin.
    size = 256 if name.startswith("Hound") and not name.endswith(("Head", "Body")) else SKIN
    img = bpy.data.images.new(name + "Skin", size, size, alpha=False)
    for m in ob.data.materials:
        if not (m and m.use_nodes):
            continue
        tree = m.node_tree
        for n in list(tree.nodes):
            if n.type == 'BSDF_PRINCIPLED':              # the mockup's Lambert: no metal (it would darken the bake)
                n.inputs['Metallic'].default_value = 0.0
            if n.type == 'TEX_IMAGE' and painted:
                uvn = tree.nodes.new('ShaderNodeUVMap')
                uvn.uv_map = painted
                tree.links.new(uvn.outputs['UV'], n.inputs['Vector'])
        target = tree.nodes.new('ShaderNodeTexImage')
        target.image = img
        tree.nodes.active = target
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.samples = 1
    sc.render.bake.margin = MARGIN
    sc.render.bake.use_pass_direct = False
    sc.render.bake.use_pass_indirect = False
    sc.render.bake.use_pass_color = True
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}, uv_layer=skin_uv)
    os.makedirs(MODELS, exist_ok=True)
    img.filepath_raw = os.path.join(MODELS, name + "Skin.png")
    img.file_format = 'PNG'
    img.save()

    # One material, named for the Look material it imports as; only the skin's UVs go out.
    ob.data.materials.clear()
    ob.data.materials.append(bpy.data.materials.new("ClothNoShadows"))
    if painted:
        ob.data.uv_layers.remove(ob.data.uv_layers[painted])

    path = os.path.join(MODELS, name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=False, object_types={'MESH'},
        axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL',
        mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, path_mode='STRIP', embed_textures=False)
    d = ob.dimensions
    print("FIGURE_DONE", path, "size x %.3f depth %.3f height %.3f" % (d.x, d.y, d.z))


args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for n in args or sorted(os.path.splitext(os.path.basename(p))[0] for p in glob.glob(os.path.join(SRC, "*.glb"))):
    build(n)
