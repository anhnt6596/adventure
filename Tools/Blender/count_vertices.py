"""Vertices against triangles of the exported models, as FlatMesh.cs joins them at import (Docs/art/MODELS.md, Vertices).

blender -b -P Tools/Blender/count_vertices.py -- [name...]    names as in Resources/Models, by their beginning; none: all

split: a vertex per corner of every face, as flat shading stores it. joined: what the game keeps. ratio: joined / tris.
no uv, no colour: joined, were the corners not kept apart by their place on a picture, or by their colour.
rounded: triangles whose stored normal is not their face's; their corners are never joined.
"""
import glob
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from model_paths import MODELS

FLAT, SQUARE, SAME = .9999, 1e-3, 1e-6   # FlatMesh.cs


def corners(mesh):
    """Each different corner once: place, normal, uv, colour, rounded. And how many triangles are rounded."""
    mesh.calc_loop_triangles()
    normals = mesh.corner_normals
    found, rounded = {}, 0
    for t in mesh.loop_triangles:
        a, b, c = (mesh.vertices[v].co for v in t.vertices)
        face = (b - a).cross(c - a)
        kept = face.length > 1e-12 and min(face.dot(normals[l].vector) for l in t.loops) < FLAT * face.length
        rounded += kept
        for l, v in zip(t.loops, t.vertices):
            at, n = mesh.vertices[v].co, normals[l].vector
            uv = tuple(round(x, 5) for layer in mesh.uv_layers for x in layer.uv[l].vector)
            colour = tuple(round(x, 4) for layer in mesh.color_attributes
                           for x in layer.data[l if layer.domain == 'CORNER' else v].color)
            key = tuple(round(x, 4) for x in at), tuple(round(x, 3) for x in n), uv, colour, t.material_index
            found[key] = n.copy(), found.get(key, (0, False))[1] or kept
    return found, rounded


def joined(found, uv=True, colour=True):
    places, count = {}, 0
    for (at, _, u, c, _), (n, kept) in found.items():
        if kept:
            count += 1
            continue
        here = places.setdefault((at, u if uv else None, c if colour else None), [])
        for faces in here:
            if any((n - f).length_squared < SAME for f in faces):
                break
            if len(faces) < 3 and all(abs(n.dot(f)) <= SQUARE for f in faces):
                faces.append(n)
                break
        else:
            here.append([n])
            count += 1
    return count


def count(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    row = [0] * 6
    for o in bpy.data.objects:
        if o.type != 'MESH':
            continue
        found, rounded = corners(o.data)
        for i, x in enumerate((len(o.data.loop_triangles), len(found), joined(found), joined(found, uv=False),
                               joined(found, colour=False), rounded)):
            row[i] += x
    return row


names = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [""]
files = sorted(f for f in glob.glob(os.path.join(MODELS, "**", "*.fbx"), recursive=True)
               if os.path.basename(f).startswith(tuple(names)))
if not files:
    sys.exit(f"no model named {names}")
rows = [(os.path.basename(f)[:-4], count(f)) for f in files]
if len(rows) > 1:
    rows.append(("ALL", [sum(r[i] for _, r in rows) for i in range(6)]))
print(f"{'model':28}{'tris':>8}{'split':>8}{'joined':>8}{'ratio':>7}{'no uv':>8}{'no colour':>11}{'rounded':>9}")
for name, (tris, split, kept, no_uv, no_colour, rounded) in rows:
    print(f"{name:28}{tris:8}{split:8}{kept:8}{kept / max(tris, 1):7.2f}{no_uv:8}{no_colour:11}{rounded:9}")
