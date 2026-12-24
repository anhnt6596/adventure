---
name: build-model
description: Use before touching Tools/Blender/, Resources/Models/, Script/CardBattle/Figures/ or a model mockup, and whenever making or changing any 3D model for the game or the way a mockup reaches the game (a troop, boss, structure, the ship, scenery, an island) or its web mockup, in Blender, in C# code, or in three.js. Covers where a model comes from, its units, colours, materials, shadows, moving parts, z-fighting, and how to check it before reporting.
---

# Build a model

There is no artist on the project: the Blender scripts and the code are the source, and Claude writes them. The full
rules are in `Docs/art/MODELS.md` and `Docs/art/RENDER.md`; read the parts you touch. This is the short form.

## Where a model comes from

- **Web mockup first** for anything the user designs by eye (`Docs/ui-mockups/*.html`, three.js). The user looks at
  the demo, not at Unity. Unity copies the mockup block for block, never the other way round.
- **Blender** (`Tools/Blender/`, `lib.py` helpers, one script per figure):
  `blender -b -P Tools/Blender/build.py -- <Figure|all>` writes `Assets/_Project/Resources/Models/<folder>/<Figure>.fbx` (the folder by the name's kind: `ModelKey.cs`) and a
  preview `Tools/Blender/previews/<Figure>.png`. Blender 5.3 is at
  `C:/Program Files/Blender Foundation/Blender 5.3/blender.exe`.
- **Figures built in C#** (BlockFigure, structure classes): dumped to boxes in Unity (DogvsCat/Models/Dump figures,
  `Tools/Blender/blocks/`), then `build.py -- blocks`. After changing a figure's code, dump and build again.
- **The ship**: built from `Docs/ui-mockups/ship-model.js` (dumped by `Tools/Blender/ship_dump.html`);
  `build.py -- DogShip`.
- **The cat islands and their one bridge**: baked from their mockup (`cat-island.html`) by `Tools/Blender/cat_islands.py`
  (Blender's own Python runs it), put together by `CatIslandMix`.
- **Items have no 3D model**: an item is a 2D icon (`ItemDef.icon`).

## Rules for every model

- **Units**: 1 Blender unit = 1 Unity unit, at the size the code builds today; Y up, -Z forward, scale applied.
- **Standard scale**: every character has one line in `Resources/Models/ModelScales`; add it with the model, and never
  type a size where the model is used (Docs/art/MODELS.md).
- **Shape**: blocks, no bevel.
- **Colour**: vertex colour by default; a texture is fine where it pays (fewer triangles, more detail), weighed on
  its merits, never refused as "against the rules". A small detail that only hugs a surface (hoops, a handle,
  plank lines, bands, trim) is painted on a texture, not built from boxes; small props share one atlas. Use the mockup's colour numbers as they are. Alpha 0 means "side
  colour" (dog or cat) times the vertex rgb, so one model serves both sides.
- **Material slots** only where the material must change, named for the `Look` asset: `Figure`, `FigureNoShadows`,
  `ClothNoShadows`. Never one slot per colour.
- **Shadows**: everything casts. Only the ground and still structures receive, and on a structure only its large
  surfaces (floors, roofs, walls, stairs, flush decals); small parts (rails, masts, sails, lamps, furniture, barrels,
  rigging) do not. Troops and figures never receive. Set it in the model (slot or `takes`), never by name at runtime.
- **Moving parts**: separate objects, named as the code looks them up (`Ramp`, `Sail`, `Mast`...), origin on the
  pivot. A part under a part is exported on the root as `<part><<parent>`.
- **Attach points**: empties named for what hangs there (`Guard0`, `Gate`, `Chest`...).
- **Merge**: still blocks merge into one mesh; only moving parts stay apart.
- **No z-fighting**: no two boxes share a face plane where they overlap. A box laid over another stands clear by at
  least 0.005 on every face that shows, or sits inside it; boxes meeting edge to edge make one 0.002 smaller.
  Check it: Unity's ZFightCheck for code-built figures; for the ship, dump `ship_dump.html` with headless Chrome and
  run `node Tools/Blender/zfight_ship.js dom.html`.
- **Vertices**: a corner is stored again for every different normal, colour or picture place (uv) at it. The game joins
  those that differ in normal only, where flat faces stand square to each other (`FlatMesh`), so a plain block costs 8
  vertices, not 24. Keep it so: one colour to a block; the faces' own normals, not smoothed ones; no uv on a part with no
  picture; a rigid moving part as its own object, not skinned. A mesh built in code uses `BlockMesh` or calls
  `FlatMesh.Weld`, and is drawn only by `Game/*` shaders. On a skin, all faces of one plain colour share
  one square of it; only painted faces get places of their own (`make_skin` in `Tools/Blender/admirals.py`).
- **Triangles**: build nothing no camera sees, keep detail where it is seen. Use the `cut-unseen-geometry` skill.

## Figures from a reference picture

Use the `figure-from-reference` skill: read the picture part by part, stylize once, one piece of cloth = one mesh,
check against the picture before reporting.

## Trying things out

Visual experiments (light, shaders, new models) go only into the Gallery (`Gallery.unity`, `ModelGallery`) until the
user has reviewed them. The old systems are not deleted, only no longer used.

## Before reporting

- Look at it: the Blender preview, or a headless render of the mockup from the cameras that will show it (the
  battle camera, which turns, and the docking shot). Compare with what the user asked, all of it.
- Count an FBX's vertices: `blender -b -P Tools/Blender/count_vertices.py -- <Name>`. Joined vertices to triangles: 0.67
  to 0.9 in vertex colours, about 1 with a skin. Higher: compare its "no uv", "no colour" and "rounded" columns to
  find what splits the corners, and fix it or report it.
- Compile the C# changes; check the mockup's script parses.
- Say what you checked and what you could not (Unity is opened only by the user: ask for its numbers, never guess
  them).
