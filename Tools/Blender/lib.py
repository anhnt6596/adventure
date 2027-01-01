# Shared helpers for the figure scripts (see Docs/MODELS.md). A script authors its figure in Unity's axes and its own
# units, in frames like the C# figures' pivots, then calls finish(), which turns it into Blender objects (one per
# moving part, origin on its pivot), exports the FBX and renders the preview.
#
# Colour is per face, written into the vertex colour: alpha 1 keeps it; alpha 0 takes the side colour in Unity, its
# rgb then a shade over it (SIDE is the plain side colour, SIDE_DARK a darker band of it).

import bmesh
import bpy
import math
import os
from mathutils import Matrix, Vector
from model_paths import model_path

ROOT = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.normpath(os.path.join(ROOT, "..", ".."))
PREVIEWS = os.path.join(ROOT, "previews")

SIDE = (1.0, 1.0, 1.0, 0.0)
SIDE_DARK = (0.66, 0.66, 0.66, 0.0)
PREVIEW_SIDE = (0.2, 0.5, 0.95)   # the dogs' colour, only for the preview


def rgb(r, g, b): return (r, g, b, 1.0)


def rot(e):
    """Unity's Quaternion.Euler(x, y, z): z first, then x, then y."""
    x, y, z = (math.radians(a) for a in e)
    return Matrix.Rotation(y, 4, 'Y') @ Matrix.Rotation(x, 4, 'X') @ Matrix.Rotation(z, 4, 'Z')


def T(v): return Matrix.Translation(Vector(v))


def frange(a, b, step):
    out, x = [], a
    while x < b - 1e-6:
        out.append(x)
        x += step
    out.append(b)
    return out


class Obj:
    """One exported object: its pivot in the figure's frame (a translation only) and its mesh, built in place."""
    def __init__(self, fig, name, at, parent=None):
        self.fig, self.name, self.at, self.parent = fig, name, Vector(at), parent
        self.bm = bmesh.new()
        self.col = self.bm.loops.layers.float_color.new("Col")
        self.uv = self.bm.loops.layers.uv.new("UV")
        self.casts, self.joined, self.crowd = True, False, False   # crowd: many of it are drawn as one (ModelCrowd)
        self.slots = [fig.base]   # its material slots, each named for the Look material it imports as (ModelImport)

    def slot(self, name):
        if name not in self.slots:
            self.slots.append(name)
        return self.slots.index(name)

    def local(self, p):
        return self.fig.u2b(Vector(p) - self.at)


class Frame:
    """A pivot inside an object, where parts are placed (Unity axes, the figure's units)."""
    def __init__(self, m, obj): self.m, self.obj = m, obj

    def pivot(self, at, euler=(0, 0, 0), scale=(1, 1, 1)):
        return Frame(self.m @ T(at) @ rot(euler) @ Matrix.Diagonal((*scale, 1)), self.obj)


class Figure:
    """A figure under construction. scale: Unity units per figure unit."""
    def __init__(self, name, scale=1.0, base="Figure"):
        """base: the Look material of its faces that are not boxed otherwise: Figure (takes shadows) or
        FigureNoShadows (Docs/RENDER.md, Nhận bóng)."""
        self.name, self.scale, self.base = name, scale, base
        root = Obj(self, name, (0, 0, 0))
        self.objects = [root]
        self.root = Frame(Matrix.Identity(4), root)
        self.spots = []

    def u2b(self, v):
        # Unity (x, y, z) -> Blender: the model as it is meant to sit in Unity (the FBX is turned for Unity's
        # import on the way out, see turn_for_unity).
        return Vector((-v[0], -v[2], v[1])) * self.scale

    def mover(self, parent, name, at, casts=True, joined=False):
        """A moving part: an object of its own at at (in parent), its parts built about its pivot. casts: a shadow.
        joined: drawn as one with the model's other joined parts, each still turned and moved by its own name."""
        world = (parent.m @ T(at)).to_translation()
        o = Obj(self, name, world, parent.obj)
        o.casts, o.joined = casts, joined
        self.objects.append(o)
        return Frame(T(world), o)

    def spot(self, name, at):
        self.spots.append((name, Vector(at)))


# ---------------------------------------------------------------- primitives
def _face(o, verts, color, smooth=False):
    try:
        f = o.bm.faces.new(verts)
    except ValueError:
        return None
    for loop in f.loops:
        loop[o.col] = color
    f.smooth = smooth
    return f


def box(fr, c, size, color, euler=(0, 0, 0), picture=False, takes=False):
    """picture: its two faces across z (a cloth's) take ClothNoShadows, the whole picture laid over each (u along x,
    v along y). takes: all its faces take Figure, which takes shadows, whatever the figure's base."""
    o, m = fr.obj, fr.m @ T(c) @ rot(euler)
    sx, sy, sz = (s / 2 for s in size)
    pts = [m @ Vector((x * sx, y * sy, z * sz)) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
    vs = [o.bm.verts.new(o.local(p)) for p in pts]
    quads = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    for k, q in enumerate(quads):
        f = _face(o, [vs[i] for i in q], color)
        if takes and f is not None:
            f.material_index = o.slot("Figure")
        if picture and k >= 4 and f is not None:
            f.material_index = o.slot("ClothNoShadows")
            for loop, i in zip(f.loops, q):
                loop[o.uv].uv = ((i >> 2) & 1, (i >> 1) & 1)


# A block's faces, as box makes them: -x, +x, -y, +y, -z, +z (corner i at x = i >> 2, y = i >> 1 & 1, z = i & 1).
Quads = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]


def open_box(fr, color, hide, picture=0, takes=False):
    """box for the unit block under fr, without the faces in hide (bits in Quads' order). Each face is wound
    outward from the block's centre; finish() keeps that (wound).
    picture: 1 both faces across z take ClothNoShadows, 2 only the -z one."""
    o, m = fr.obj, fr.m
    centre = o.local(m @ Vector((0, 0, 0)))
    vs = {}

    def vert(i):
        if i not in vs:
            vs[i] = o.bm.verts.new(o.local(m @ Vector(((i >> 2) - 0.5, (i >> 1 & 1) - 0.5, (i & 1) - 0.5))))
        return vs[i]
    for k, q in enumerate(Quads):
        if hide >> k & 1:
            continue
        pts = [vert(i) for i in q]
        n = (pts[1].co - pts[0].co).cross(pts[2].co - pts[0].co)
        if n.dot(sum((p.co for p in pts), Vector()) / 4 - centre) < 0:
            q, pts = q[::-1], pts[::-1]
        try:
            f = o.bm.faces.new(pts)
        except ValueError:
            continue
        for loop in f.loops:
            loop[o.col] = color
        if takes:
            f.material_index = o.slot("Figure")
        if picture == 1 and k >= 4 or picture == 2 and k == 4:
            f.material_index = o.slot("ClothNoShadows")
            for loop, i in zip(f.loops, q):
                loop[o.uv].uv = ((i >> 2) & 1, (i >> 1) & 1)


def cylinder(fr, c, radius, height, color, euler=(0, 0, 0), segs=16, radius_top=None, round=True):
    """Upright along the frame's y unless turned; smooth round its side in segs, or square in section (2 * radius across,
    flat sides) if not round."""
    o, m = fr.obj, fr.m @ T(c) @ rot(euler)
    rt = radius if radius_top is None else radius_top
    phase, k = (0.0, 1.0) if round else (math.pi / 4, math.sqrt(2))
    segs = segs if round else 4
    bot, top = [], []
    for i in range(segs):
        a = phase + 2 * math.pi * i / segs
        bot.append(o.bm.verts.new(o.local(m @ Vector((math.cos(a) * radius * k, -height / 2, math.sin(a) * radius * k)))))
        top.append(o.bm.verts.new(o.local(m @ Vector((math.cos(a) * rt * k, height / 2, math.sin(a) * rt * k)))))
    for i in range(segs):
        j = (i + 1) % segs
        _face(o, [bot[i], bot[j], top[j], top[i]], color, smooth=round)
    _face(o, list(reversed(bot)), color)
    _face(o, top, color)


def disc(fr, c, size, thick, color, euler=(0, 0, 0)):
    cylinder(fr, c, size * 0.5, thick, color, euler, segs=20)


def bar(fr, a, b, t, color):
    """A square rod from a to b."""
    a, b = Vector(a), Vector(b)
    d = b - a
    if d.length < 1e-5:
        return
    q = Vector((0, 1, 0)).rotation_difference(d.normalized()).to_matrix().to_4x4()
    cylinder(Frame(fr.m @ T((a + b) / 2) @ q, fr.obj), (0, 0, 0), t / 2, d.length, color, segs=10)


def sweep(fr, path, width, y0, y1, color, closed=False):
    """A wall of the given width between heights y0 and y1 along path (points in the frame's xz)."""
    o = fr.obj
    n = len(path)
    rings = []
    for i, (x, z) in enumerate(path):
        p_prev = path[i - 1] if (i > 0 or closed) else path[i]
        p_next = path[(i + 1) % n] if (i < n - 1 or closed) else path[i]
        tx, tz = p_next[0] - p_prev[0], p_next[1] - p_prev[1]
        ln = math.hypot(tx, tz) or 1.0
        nx, nz, h = tz / ln, -tx / ln, width / 2
        ring = [Vector((x + nx * h, y0, z + nz * h)), Vector((x + nx * h, y1, z + nz * h)),
                Vector((x - nx * h, y1, z - nz * h)), Vector((x - nx * h, y0, z - nz * h))]
        rings.append([o.bm.verts.new(o.local(fr.m @ p)) for p in ring])
    for i in range(n if closed else n - 1):
        a, b = rings[i], rings[(i + 1) % n]
        for k in range(4):
            _face(o, [a[k], b[k], b[(k + 1) % 4], a[(k + 1) % 4]], color, smooth=k in (0, 2))
    if not closed:
        _face(o, list(reversed(rings[0])), color)
        _face(o, rings[-1], color)


def prism(fr, outline, y0, y1, color):
    """An upright slab over a closed outline (xz points, in order)."""
    o = fr.obj
    lo = [o.bm.verts.new(o.local(fr.m @ Vector((x, y0, z)))) for x, z in outline]
    hi = [o.bm.verts.new(o.local(fr.m @ Vector((x, y1, z)))) for x, z in outline]
    n = len(outline)
    for i in range(n):
        j = (i + 1) % n
        _face(o, [lo[i], lo[j], hi[j], hi[i]], color)
    _face(o, list(reversed(lo)), color)
    _face(o, hi, color)


def grid(fr, cols, rows, point, color_at, smooth=True):
    """A surface of quads: point(u, v) gives each vertex in the frame; color_at(i, j) each quad's colour."""
    o = fr.obj
    vs = [[o.bm.verts.new(o.local(fr.m @ Vector(point(i / cols, j / rows)))) for i in range(cols + 1)] for j in range(rows + 1)]
    for j in range(rows):
        for i in range(cols):
            _face(o, [vs[j][i], vs[j][i + 1], vs[j + 1][i + 1], vs[j + 1][i]], color_at(i, j), smooth)
    return vs


# ---------------------------------------------------------------- into Blender, out to FBX and a preview
def finish(fig, views, preview_dir=PREVIEWS, water=None, glb_js=None, wound=False, picture=None):
    """views: [(suffix, eye, aim)] in Unity axes and figure units; the first is <Figure>.png, the rest <Figure>-<suffix>.png.
    glb_js: also write the model as GLB in a script (window.<Figure>Glb, base64) a mockup page can load from file://.
    picture: the file of the one picture it is painted with, for the preview, which then shows a face from its front only.
    wound: every face is already wound outward. Needed by a model with faces left out: on an open shell Blender's own
    guess turns some inward, and Unity does not draw those."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats = {}
    made = {}
    for o in fig.objects:
        if wound:
            o.bm.normal_update()
        else:
            bmesh.ops.recalc_face_normals(o.bm, faces=o.bm.faces[:])
        me = bpy.data.meshes.new(o.name)
        o.bm.to_mesh(me)
        o.bm.free()
        for name in o.slots:
            if name not in mats:
                mats[name] = bpy.data.materials.new(name)
            me.materials.append(mats[name])
        if "Col" in me.color_attributes:
            me.color_attributes.active_color_name = "Col"
            me.color_attributes.render_color_index = me.color_attributes.find("Col")
        ob = bpy.data.objects.new(o.name, me)
        bpy.context.collection.objects.link(ob)
        made[o] = ob
    for o in fig.objects:
        ob = made[o]
        if o.parent is not None:
            ob.parent = made[o.parent]
            ob.location = fig.u2b(o.at - o.parent.at)
    root = made[fig.objects[0]]
    for name, v in fig.spots:
        e = bpy.data.objects.new(name, None)
        e.empty_display_size = 0.05
        bpy.context.collection.objects.link(e)
        e.parent = root
        e.location = fig.u2b(v)
    for ob in made.values():
        ob.select_set(True)
        bpy.context.view_layer.objects.active = ob
    bpy.ops.object.shade_auto_smooth(angle=math.radians(40))
    bpy.ops.object.select_all(action='DESELECT')

    path = model_path(fig.name + ".fbx")
    # The FBX exporter's baked axes go wrong two levels down (a sail under its mast came out turned and misplaced), so
    # in the FBX every part hangs on the root, named <part><<parent>; FigureModel puts it back under its parent.
    nested = [(made[o], made[o.parent]) for o in fig.objects if o.parent is not None and o.parent is not fig.objects[0]]
    for ob, parent in nested:
        world = ob.matrix_world.copy()
        ob.parent = root
        ob.matrix_world = world
        ob.name = ob.name + "<" + parent.name
    # Marks at the end of a part's name there, which ModelImport acts on and takes away: + joined, ~ casts no shadow,
    # ^ its corners stay apart, as a skinned mesh needs them (ModelCrowd).
    for o, ob in made.items():
        ob.name += "+" * o.joined + "~" * (not o.casts) + "^" * o.crowd
    # The root's own mesh (the hull) too, not only what hangs on it.
    turned = [root] + [ob for ob in made.values() if ob.parent == root] + [ob for ob in root.children if ob.type == 'EMPTY']
    turned = list({ob.name: ob for ob in turned}.values())
    turn_for_unity(turned)
    # The colours as written are the figure's own numbers (as C# Colors): stored linear here, written back out as sRGB.
    for ob in made.values():
        attr = ob.data.color_attributes.get("Col")
        if attr:
            for d in attr.data:
                r, g, b, a = d.color
                d.color = (_lin(r), _lin(g), _lin(b), a)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=False, object_types={'EMPTY', 'MESH'},
        axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL',
        mesh_smooth_type='FACE', add_leaf_bones=False, use_mesh_modifiers=True, bake_anim=False,
        colors_type='SRGB')
    turn_for_unity(turned)
    # Their world matrices as they stand now, not as the export last evaluated them (turned): else a part put back
    # under its parent lands turned round it (a sail behind its mast in the GLB).
    bpy.context.view_layer.update()
    for ob, parent in nested:
        world = ob.matrix_world.copy()
        ob.parent = parent
        ob.matrix_world = world
    for ob in made.values():
        ob.name = ob.name.rstrip("+~^").split("<")[0]
    _preview(fig, made, views, preview_dir, water, glb_js, picture)
    print("FIGURE_DONE", path)
    return path


def turn_for_unity(objects):
    """Unity's import turns a model half round (it reads the FBX's -Z front as its own +Z), so the FBX is written
    turned half round the other way: every mesh about its own origin and every object about the root's (all of them
    on the root, at its origin, unturned). Then Unity's frames and the model agree: bow at -z, part frames unturned.
    Its own inverse: call it again to undo."""
    half = Matrix.Rotation(math.pi, 4, 'Z')
    for ob in objects:
        if ob.type == 'MESH':
            ob.data.transform(half)
        ob.location = half @ ob.location


def _lin(c): return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def _preview(fig, made, views, preview_dir, water, glb_js, picture=None):
    # The side colour painted in where alpha is 0, as Unity will.
    side = [_lin(c) for c in PREVIEW_SIDE]
    for ob in made.values():
        attr = ob.data.color_attributes.get("Col")
        if attr:
            for d in attr.data:
                r, g, b, a = d.color
                d.color = (side[0] * r, side[1] * g, side[2] * b, 1) if a < 0.5 else (r, g, b, 1)
    # The browser viewer (Tools/Blender/viewer.py) beside the preview, the side colour painted in.
    import sys
    sys.path.insert(0, ROOT)
    import viewer
    viewer.export(bpy, os.path.join(preview_dir, fig.name + ".html"), fig.name)
    if glb_js:
        import base64
        import tempfile
        glb = os.path.join(tempfile.gettempdir(), fig.name + "-mockup.glb")
        bpy.ops.export_scene.gltf(filepath=glb, export_format='GLB', export_apply=True, export_vertex_color='ACTIVE')
        with open(glb, "rb") as f:
            data = base64.b64encode(f.read()).decode("ascii")
        os.remove(glb)
        with open(glb_js, "w", encoding="ascii") as f:
            f.write("// Generated by Tools/Blender (%s): the model as GLB, for the mockups.\nwindow.%sGlb = '%s';\n" % (fig.name, fig.name, data))
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'VERTEX'
    scene.display.shading.show_shadows = True
    if picture:
        for m in bpy.data.materials:
            m.use_nodes = True
            node = m.node_tree.nodes.new('ShaderNodeTexImage')
            node.image = bpy.data.images.load(picture, check_existing=True)
            m.node_tree.nodes.active = node
        scene.display.shading.color_type = 'TEXTURE'
        scene.display.shading.show_backface_culling = True
    scene.display.shading.show_cavity = True
    scene.render.resolution_x, scene.render.resolution_y = 1600, 1000
    scene.world = bpy.data.worlds.new("Sky")
    scene.world.color = (0.62, 0.83, 0.93)
    if water is not None:
        bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, water * fig.scale))
        plane = bpy.context.active_object.data
        sea = plane.color_attributes.new("Col", 'FLOAT_COLOR', 'CORNER')
        for d in sea.data:
            d.color = (0.05, 0.3, 0.6, 1)
        plane.color_attributes.active_color_name = "Col"
    aim = bpy.data.objects.new("Aim", None)
    bpy.context.collection.objects.link(aim)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    bpy.context.collection.objects.link(cam)
    scene.camera = cam
    c = cam.constraints.new('TRACK_TO')
    c.target, c.track_axis, c.up_axis = aim, 'TRACK_NEGATIVE_Z', 'UP_Y'
    os.makedirs(preview_dir, exist_ok=True)
    for i, (suffix, eye, at) in enumerate(views):
        cam.location = fig.u2b(Vector(eye))
        aim.location = fig.u2b(Vector(at))
        name = fig.name if i == 0 else "%s-%s" % (fig.name, suffix)
        scene.render.filepath = os.path.join(preview_dir, name + ".png")
        bpy.ops.render.render(write_still=True)
