---
name: build-model
description: Use before touching Tools/Blender/, Resources/Models/, Script/CardBattle/Figures/, Tools/Mockup/troops/ or a model mockup, and whenever making or changing any 3D model for the game or the way a mockup reaches the game (a troop, boss, structure, the ship, scenery, an island) or its web mockup, in Blender, in C# code, or in three.js. Covers where a model comes from, its units, colours, materials, shadows, moving parts, z-fighting, and how to check it before reporting. Also for choosing or changing a troop's colours ("phối màu", "màu nhạt", "đổi màu").
---

# Build a model

There is no artist on the project: the Blender scripts and the code are the source, and Claude writes them. The full
rules are in `Docs/art/MODELS.md` and `Docs/art/RENDER.md`; read the parts you touch. This is the short form.

## Where a model comes from

- **Out of a demo, into the game: always as an asset.** Whatever model goes from a mockup into the game is first made a real
  asset: an FBX under `Resources/Models`, its picture a texture file, its look a `Look` material. The game only loads it. No
  script builds its shape while the game runs, and no data file (`.bytes`) holds meshes or pictures to be put together at load.
  Code may only move, switch and bend what the asset holds.
- **What could stand in another scene is a model of its own, with a real name.** A scene is never one file: a villager, a boat, a
  gull, a building each get their FBX, in their own space (unturned, foot at zero), and the scene only says which stands where.
  Ask of each thing: could it be wanted elsewhere? Would that load the rest of this scene with it? What is alike is one model; a
  colour that varies is the side colour; what differs by part is named parts of one model. Only what never leaves (the land and
  the houses fixed on it) is one model with its ground. No names like `Part12`.
  Few draws are had when drawing, not by melting things together in the file: `ModelCrowd` draws many as one.
- **Keep the script that makes it** in `Tools/Blender/` (with the mockup it reads) and name its command in `Docs/art/MODELS.md`:
  a change is made in the mockup or the script and the asset built again, never by hand in the asset.
- Not yet so, and no precedent for new work: the cat islands (`CatIsland*.bytes`).
- **Web mockup first** for anything the user designs by eye (`Docs/ui-mockups/*.html`, three.js). The user looks at
  the demo, not at Unity. Unity copies the mockup block for block, never the other way round.
- **Blender** (`Tools/Blender/`, `lib.py` helpers, one script per figure):
  `blender -b -P Tools/Blender/build.py -- <Figure|all>` writes `Assets/_Project/Resources/Models/<folder>/<Figure>.fbx` (the folder by the name's kind: `ModelKey.cs`) and a
  preview `Tools/Blender/previews/<Figure>.png`. Blender 5.3 is at
  `C:/Program Files/Blender Foundation/Blender 5.3/blender.exe`.
- **Figures built in C#** (BlockFigure, structure classes): dumped to boxes in Unity (DogvsCat/Models/Dump figures,
  `Tools/Blender/blocks/`), then `build.py -- blocks`. After changing a figure's code, dump and build again.
- **The ship**: built from `Docs/ui-mockups/ship-tile.js` (dumped by `Tools/Blender/ship_dump.html`);
  `build.py -- DogShip`. At the home island lies her light version, built from `island-ship.js`
  (`ship_far_dump.html`, `dog_ship_far.py`): `build.py -- DogShipFar`; the island keeps only her place.
- **The home island** (the lobby) and everything on it, the villager among them: built from `island.js` by `dog_island.py`:
  `build.py -- DogIsland` writes a model for each (MODELS.md, "Island previews") and `DogIsland.bytes`: which stands where, no shapes.
- **The cat islands and their one bridge**: baked from their mockup (`cat-island.html`) by `Tools/Blender/cat_islands.py`
  (Blender's own Python runs it), put together by `CatIslandMix`.
- **Items have no 3D model**: an item is a 2D icon (`ItemDef.icon`).

- **One copy only.** A troop on the troop page lives in `Tools/Mockup/troops/` while it is a draft; the day it enters the
  game its file moves to `Figures/`, the draft is deleted and the page is built from the game's file. A change is then made
  once, there, and the page built again (`build.mjs`). Never the same troop in both places.

## Rules for every model

- **Units**: 1 Blender unit = 1 Unity unit, at the size the code builds today; Y up, -Z forward, scale applied.
- **Standard scale**: every character has one line in `Resources/Models/ModelScales`; add it with the model, and never
  type a size where the model is used (Docs/art/MODELS.md).
- **Shape**: blocks, no bevel.
- **One solid is one mesh.** A round or many-sided thing (a hat, a bowl, a drum, a shawl) is one mesh whose neighbouring
  faces share their corners, never boxes turned through each other: their edges poke out as stripes and slivers, whatever
  the gap between them and even in one colour. Eight-sided in C#: `BlockFigure.Octagon`. Look at it from low down, under its rim.
- **Patterns and flat detail are painted, never built.** Before each box ask: does it change the outline? If not (a
  flower or print on cloth, stripes, trim, a hem, bands, hoops, plank lines, a blush), it goes on a texture. A box a
  few hundredths thick lying on another is the sign you got it wrong. This holds for drafts too: a draft's build is
  what goes into the game. Older figures that build patterns from boxes are no precedent. How, by where the model is
  made:
  - in C# (a troop, a prop in its hand): `BlockFigure.AtlasBox`, its faces naming cells of the shared atlas
    (`AtlasCells`, `Art/Textures/PropsAtlas.png`). A picture is stretched over its face, never
    repeated; a wide face takes one several cells large (a cell is 32 pixels), or it blurs. To add one: draw it in
    `paintPropsAtlas` of `Docs/ui-mockups/ship-model.js`, give it the same cells there and in `AtlasCells`, then run
    `node Tools/Mockup/props_atlas.mjs` and `node Tools/Mockup/troops/build.mjs`. See `HagglerDog.cs`.
  - from a mockup through Blender: the model's own skin (`make_skin` in `Tools/Blender/admirals.py`).
- **Colour**: a plain block's colour is its vertex colour. Use the mockup's colour numbers as they are. Alpha 0 means "side
  colour" (dog or cat) times the vertex rgb, so one model serves both sides.
- **A picked colour is made linear before it is written down.** The numbers in the code are linear light. A colour chosen
  by eye (`#f5942e`, a picker, a reference picture) is changed first, each part `((v + .055) / 1.055) ^ 2.4`, or it shows
  washed out: `#ffb750` is written `(1, .474, .08)`. three.js does it by itself for `new Color(0xffb750)`, not for `setRGB`.
- **A troop's colours go together, without being asked.** Each keeps a character of its own:
  1. One leading colour from who it is (a ninja: night blue; a monk: saffron), about 60% of it.
  2. A second, about 30%, and an accent, about 10%, picked from the first by the colour wheel: neighbours (calm), opposites
     (strong), a triad (lively). At most three hues; white, cream, greys, wood and leather are free.
  3. The accent goes where the player should look: the eyes, the weapon, a trim.
  4. Judge it as it shows under the game's sun, the lit side and the shaded one, beside other troops, not by its number.
  `node Tools/Mockup/troops/palette.mjs <Troop>` measures it; `build.mjs` checks every troop (`colour`). A palette that breaks
  a rule on purpose has its reason in `palette.json`. Changing colours: show the user before and after first.
- **Material slots** only where the material must change, named for the `Look` asset: `Figure`, `FigureNoShadows`,
  `ClothNoShadows`. Never one slot per colour.
- **Shadows**: what shows a shadow worth seeing casts; a part lying flat, hidden under or close against a bigger one does not
  (`mover(..., casts=False)`), for each casting part is drawn again for every cascade. Only the ground and still structures receive, and on a structure only its large
  surfaces (floors, roofs, walls, stairs, flush decals); small parts (rails, masts, sails, lamps, furniture, barrels,
  rigging) do not. Troops and figures never receive. Set it in the model (slot or `takes`), never by name at runtime.
- **Moving parts**: separate objects, named as the code looks them up (`Ramp`, `Sail`, `Mast`...), origin on the
  pivot. A part under a part is exported on the root as `<part><<parent>`.
- **A troop's ordinary attack is one clear blow**: one wind-up, one hit, one recovery, never two or three hits in a
  row. For variety give it a second attack animation, played in turn with the first (`KeyedMoves.OtherAttack`). Only a
  skill may strike several times.
- **Attach points**: empties named for what hangs there (`Guard0`, `Gate`, `Chest`...).
- **Merge**: still blocks merge into one mesh; only moving parts stay apart. Many small rigid moving parts on one model:
  `mover(..., joined=True)`, and the import draws them as one skin, each still moved by its name.
- **No z-fighting**: no two boxes share a face plane where they overlap. A box laid over another stands clear by at
  least 0.005 on every face that shows, or sits inside it; boxes meeting edge to edge make one 0.002 smaller.
  Check it: Unity's ZFightCheck for code-built figures; for the ship, dump `ship_dump.html` with headless Chrome and
  run `node Tools/Blender/zfight_ship.js dom.html`; for a troop, `node Tools/Mockup/troops/build.mjs`, which
  checks them all (one alone: `node Tools/Mockup/troops/check.mjs <Troop>`) and fails on a new fault: `near` (faces nearly
  in one plane), `flat` (a block that only lies on another: paint it), `size` (no line in `ModelScales`), `colour` (see
  above). A new troop has
  none. Mend the model; never raise its count in `owed.json`, and an exception in `flat.json` needs its reason.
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

- Judge its size and detail at its standard scale, beside the plain bone dog, from the battle camera: detail that turns
  to specks there is dropped. A draft too has its line in `ModelScales`, read with `ModelScales.Of`, never a typed size.
- Count the blocks and look at each thin one: any that only lies on a surface is painted instead (see the rule on
  patterns). Anywhere you broke a rule of this skill, say so in the report, with why.
- Look at it: the Blender preview, or a headless render of the mockup from the cameras that will show it (the
  battle camera, which turns, and the docking shot). Compare with what the user asked, all of it.
- Count an FBX's vertices: `blender -b -P Tools/Blender/count_vertices.py -- <Name>`. Joined vertices to triangles: 0.67
  to 0.9 in vertex colours, about 1 with a skin. Higher: compare its "no uv", "no colour" and "rounded" columns to
  find what splits the corners, and fix it or report it.
- Compile the C# changes; check the mockup's script parses.
- Say what you checked and what you could not (Unity is opened only by the user: ask for its numbers, never guess
  them).
