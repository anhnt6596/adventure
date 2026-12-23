# The admirals as models (Docs/art/ADMIRALS.md): blender -b -P Tools/Blender/admirals.py [-- <Name> ...]
# Run by Tools/Blender/admirals_export.js. Each Tools/Blender/admirals/<Name>.glb (a piece of an admiral from
# Docs/ui-mockups/admirals.html?export: his seated or standing body, his head, his held prop, or his table's things) becomes
# <Name>.fbx, one mesh, and <Name>Skin.png (in the game's folder for them, model_paths.py), its look: the mockup's painted
# pictures laid side by side, and one small square for each plain colour, on which all the faces of that colour lie, so
# their corners stay whole (Docs/art/MODELS.md, Vertices). In Unity the mesh's one
# material slot, ClothNoShadows, takes the skin as its picture (Game/Cloth: lit, casts, receives no shadow).
# In the game the mockup's x, y, z are Unity's own x, y, z, as for the ship (dog_ship.py, through lib.py's u2b and
# turn_for_unity): Unity reads a model's Blender x, y, z as x, z, y, and the glTF import gives the mockup's x, y, z as
# Blender x, -z, y, so y is mirrored back (the faces turned out again). admirals.html?export samples the move and the
# table's place in the same frame, unchanged.

import glob
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from model_paths import model_path

SRC = os.path.join(HERE, "admirals")
SWATCH = 8           # pixels, the side of a plain colour's square: two of a compressed texture's blocks
MARGIN = 4           # pixels a picture's edge runs on past it, so no neighbour shows at a distance


def srgb(c):
    return c * 12.92 if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055


def paint(material):
    """What a material shows, in stored (sRGB) bytes: a picture (h, w, 3), or one colour (3,)."""
    nodes = material.node_tree.nodes
    image = next((n.image for n in nodes if n.type == 'TEX_IMAGE'), None)
    if image is None:
        base = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value
        return np.array([round(255 * srgb(min(1.0, max(0.0, c)))) for c in base[:3]], np.uint8)
    w, h = image.size
    picture = np.empty(w * h * 4, np.float32)
    image.pixels.foreach_get(picture)
    picture = np.rint(picture.reshape(h, w, 4)[..., :3] * 255).astype(np.uint8)
    return picture[0, 0] if (picture == picture[0, 0]).all() else picture


def lay_out(tiles):
    """The smallest skin the tiles fit on, in rows from the tallest down: its size, and each tile's corner."""
    order = sorted(range(len(tiles)), key=lambda i: (-tiles[i].shape[0], -tiles[i].shape[1]))
    for w, h in sorted(((2 ** i, 2 ** j) for i in range(4, 12) for j in range(4, 12) if abs(i - j) < 2), key=lambda s: (s[0] * s[1], s[1])):
        x = y = row = 0
        at = [None] * len(tiles)
        for i in order:
            th, tw = tiles[i].shape[:2]
            if x + tw > w:
                x, y, row = 0, y + row, 0
            if tw > w or y + th > h:
                break
            at[i] = (x, y)
            x, row = x + tw, max(row, th)
        else:
            return w, h, at
    raise RuntimeError("the pictures do not fit on one skin")


def make_skin(ob, name):
    """Lays every face of the mesh on its paint in the skin, and saves the skin."""
    mesh = ob.data
    source = np.zeros((len(mesh.loops), 2), np.float32)
    if mesh.uv_layers:
        mesh.uv_layers[0].data.foreach_get("uv", source.ravel())
    # A picture may repeat over a face: each face starts in the picture's first repeat, and the skin holds as many side by
    # side as the longest face runs over.
    repeats = np.ones((len(mesh.materials), 2), int)
    for face in mesh.polygons:
        loops = list(face.loop_indices)
        source[loops] -= np.floor(source[loops].min(0) + 1e-3)
        repeats[face.material_index] = np.maximum(repeats[face.material_index], np.ceil(source[loops].max(0) - 1e-3))
    tiles, index, of = [], {}, []
    for material, (across, up) in zip(mesh.materials, repeats):
        look = paint(material)
        if look.ndim == 3:
            size, look = look.shape[:2], np.tile(look, (up, across, 1))
        key = (look.shape, look.tobytes())
        if key not in index:
            index[key] = len(tiles)
            if look.ndim == 1:
                tiles.append(np.tile(look, (SWATCH, SWATCH, 1)))
            else:
                h, w = look.shape[:2]          # each tile a whole number of compressed blocks
                tiles.append(np.pad(look, ((MARGIN, MARGIN + -h % 4), (MARGIN, MARGIN + -w % 4), (0, 0)), 'edge'))
        of.append((index[key], size if look.ndim == 3 else None))
    width, height, at = lay_out(tiles)
    skin = np.zeros((height, width, 4), np.float32)
    skin[..., 3] = 1
    for tile, (x, y) in zip(tiles, at):
        skin[y:y + tile.shape[0], x:x + tile.shape[1], :3] = tile / 255.0

    places = []
    for face in mesh.polygons:
        tile, picture = of[face.material_index]
        x, y = at[tile]
        for loop in face.loop_indices:
            if picture is None:
                u, v = x + SWATCH / 2, y + SWATCH / 2
            else:
                su, sv = source[loop]
                u, v = x + MARGIN + su * picture[1], y + MARGIN + sv * picture[0]
            places += (u / width, v / height)
    while mesh.uv_layers:
        mesh.uv_layers.remove(mesh.uv_layers[0])
    mesh.uv_layers.new(name="Skin").data.foreach_set("uv", places)

    image = bpy.data.images.new(name + "Skin", width, height, alpha=False)
    image.pixels.foreach_set(skin.ravel())
    image.filepath_raw = model_path(name + "Skin.png")
    image.file_format = 'PNG'
    image.save()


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

    make_skin(ob, name)

    # One material, named for the Look material it imports as.
    ob.data.materials.clear()
    ob.data.materials.append(bpy.data.materials.new("ClothNoShadows"))

    path = model_path(name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=False, object_types={'MESH'},
        axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL',
        mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, path_mode='STRIP', embed_textures=False)
    d = ob.dimensions
    print("FIGURE_DONE", path, "size x %.3f depth %.3f height %.3f" % (d.x, d.y, d.z))


args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for n in args or sorted(os.path.splitext(os.path.basename(p))[0] for p in glob.glob(os.path.join(SRC, "*.glb"))):
    build(n)
