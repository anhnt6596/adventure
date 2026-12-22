# Models

Every battle and lobby figure is a Blender model, exported as FBX. There is no artist on the project: the Blender
scripts are the source and the AI writes them. The code-built figures (`Figures/*.cs` built from `BlockFigure.Cube`)
are replaced one by one.

Items have no 3D model: an item is a 2D icon (`ItemDef.icon`); until it has a picture, its name shows in its place.

## Pipeline

- Scripts: `Tools/Blender/`. Shared helpers in `lib.py`, one script per figure.
- Run headless: `blender -b -P Tools/Blender/build.py -- <Figure|all>`.
  Blender 5.3 is installed at `C:/Program Files/Blender Foundation/Blender 5.3/blender.exe`.
- Output: `Assets/_Project/Resources/Models/<Figure>.fbx`. Unity loads it with `FigureModel.Spawn("<Figure>", ...)`.
- Each script also renders `Tools/Blender/previews/<Figure>.png`, so the shape can be checked without Unity.
  This folder is not committed.

## Rules for a model

- **Units**: 1 Blender unit = 1 Unity unit. Build at the size the code builds today: same local frame, same front.
  Export with Y up and -Z forward, axis conversion baked, scale applied.
- **Axes from a mockup**: a three.js mockup's x, y, z are Unity's x, y, z (the ship: lib.py's u2b and
  turn_for_unity; the admirals: admirals.py). Whatever a model is made from, it reaches Unity on this rule, and
  anything placed by numbers sampled from the mockup (a move, a table's place) is taken unchanged.
- **Colour**: vertex colour by default. A texture is fine where it pays (fewer triangles, more detail, e.g. a
  repeating floor or a sail's picture); weigh it on its merits. Material slots are only for what the material must
  change, never for colour, and each is named for the `Look` material it imports as (`Figure`, `FigureNoShadows`,
  `ClothNoShadows`); see RENDER.md "Nhận bóng".
  The vertex colour's alpha marks the side colour (dog or cat):
  - alpha 1 keeps the vertex colour;
  - alpha 0 takes the side colour Unity passes in, multiplied by the vertex rgb: (1,1,1,0) is the plain side
    colour, (0.66,0.66,0.66,0) a darker band of it.
  - Colours are the mockups' numbers, exported as they are (colors_type SRGB keeps them unchanged); `Game/Figure`
    uses them as linear albedo, as three.js does in the mockups (Docs/art/RENDER.md, Số màu).
  So one model serves both sides and every team tint.
- **Small details go in a texture**: a small detail that only hugs a surface (a bucket's hoops and handle, plank
  lines, nails, bands, trim, a grip on a lid) is painted on the part's texture, not built from boxes; boxes are for
  what changes the silhouette. Small props share one texture atlas, so they add one material, not one each.
- **Shadow receiving** (Docs/art/RENDER.md, "Nhận bóng"): only the ground and static structures receive shadows; troops,
  figures, projectiles and effects only cast. On a structure, large surfaces receive (floors, roofs, walls,
  stairs, hatches, flush decals on walls) and small parts don't (rails, masts, sails, lamps, furniture, barrels,
  rigging). A troop model uses base `FigureNoShadows`; a structure or scenery piece uses base `Figure`, or
  base `FigureNoShadows` with its large faces marked `takes`. Never decide it by name or at runtime.
- **Moving parts**: separate objects, named exactly as the code looks them up (`Ramp`, `Sail`, `Mast`...), with the
  origin on the pivot the part turns about. A part under another part is exported on the root as `<part><<parent>`
  (Blender's baked axes go wrong two levels down); `FigureModel` puts it back under its parent and renames it.
- **Attach points**: empties named for what hangs there (`Guard0`, `Guard1`, `Gate`, `Chest`...). FBX keeps them as
  plain transforms.
- **Variants**: when only parts differ, put them in one FBX as named objects and let the code switch them on and off.
  When the whole shape differs, make a separate FBX.
- **No z-fighting**: two boxes must never share a face plane where their faces overlap. A box laid over another
  (a vest over the torso, a patch, a band, a hat brim) stands clear of everything under it by at least 0.005 of the
  figure's units on every face that shows, or sits inside it; check what the base already has there (the plain dog's
  cream belly patch fronts the torso at z 0.14). Two boxes meeting edge to edge make one a hair smaller (0.002).
  Applies to code-built figures (`BlockFigure.Box`/`Cube`) and to the ship's mockup blocks alike.
  Check the ship with `Tools/Blender/zfight_ship.js` (Unity's ZFightCheck covers only the code-built figures):
  dump it (`chrome --headless=new --virtual-time-budget=20000 --dump-dom file:///<repo>/Tools/Blender/ship_dump.html
  > dom.html`), then `node Tools/Blender/zfight_ship.js dom.html`. It lists every pair of block faces facing the same
  way in the same plane (within 1e-4) that overlap, leaving out pairs of the same colour.
- **Shape**: the same blocks as the code-built look, no bevel. The ship is built block for block from its
  mockup (`Docs/ui-mockups/ship-model.js`, dumped by `Tools/Blender/ship_dump.html` in headless Chrome).

The admirals: made from their mockup, each model's look baked onto one texture (its skin); see
[ADMIRALS.md](ADMIRALS.md).

The ship: `blender -b -P Tools/Blender/build.py -- DogShip` rebuilds `DogShip.fbx`. Its ramp is 6 planks with gaps
on 2 beams, still sliding in and out.

## Figures dumped from their code

The troops, bosses and structures are built in C# (BlockFigure and the structure classes) and made into models
block for block, so they look exactly as the code builds them:

1. In Unity: DogvsCat/Gallery, Play, then DogvsCat/Models/Dump figures. Every figure is built in boxes and written to
   `Tools/Blender/blocks/<Figure>.json` (`BlockBake`; not in git).
2. `blender -b -P Tools/Blender/build.py -- blocks` makes `Resources/Models/<Figure>.fbx` from each (`blocks.py`).

The code still builds every pivot and still animates them; with a model, `BlockFigure.Cube` builds no box and
`FigureModel.Attach` hangs one mesh per pivot on it (`@<path>`), plus the boxes that cast a ground shadow
(`#<path>`), drawn as the shadow only. A box in the side's colour, or a darker shade of it, takes the side colour.
A model is what the code built when it was dumped: after changing a figure's code, dump and build again. Kept as
boxes: anything built after the figure (shots, sprays), glowing fuse parts, the kennel's yard (built to the camp's
size), palisades, item and card emblems.

## Scenery

`Tools/Blender/nature.py` builds the battle map's trees and rocks, one FBX each: TreeOak, TreePine, TreePoplar
(about 2.5 to 3 units tall), RockSmall, RockMid, RockBig (0.3 to 1.2 units). Unity units, pivot at the foot, no side
colour, no moving parts. `build.py -- TreeOak` (or any of them) rebuilds one.

## Island previews

Gallery → Islands lists the dog lobby, the painted flagship and nine cat maps. Run
`python Tools/Blender/cat_islands.py` to export the cat maps and ship from the HTML presets. An optional
directory argument supplies `three.module.js` and `OrbitControls.js` from Three r160 for offline builds.
Run `python Tools/Blender/dog_island.py` with an optional path to `three.module.js` to rebuild the lobby.
Both commands run from the repository root. They write compressed mesh, texture and motion data under
`Resources/Models`. The preview reader keeps local pivots and uses the game water material. The battle
scene still uses its own island and ship.

## The cat island

Built in code from its mockup (`Docs/ui-mockups/cat-island.html` → `Script/CardBattle/CatIsland.cs`), not in
Blender. What is never seen is never built, and what is seen keeps its detail; the full rules are the
`cut-unseen-geometry` skill (`.claude/skills/cut-unseen-geometry/SKILL.md`):

- Build the full circumference of every island, including rear islands, inner channels and coves. Check the
  shore in a full orbit and from the docking camera.
- Earth walls cover only exposed height differences. Drop buried faces and hidden bottoms.
- Keep fine detail along visible shorelines and shallow shelves. Flatten unseen deep seabed and merge flat
  regions into the fewest triangles that maintain continuous edges.
- The water stays clear everywhere.

## Unity side

- `ModelImport` (Editor) imports everything under `Resources/Models` the same way: no animation,
  no cameras or lights, vertex colours kept.
- `ModelImport` puts each material slot on `Look/<slot name>.mat` at import, so the prefab carries its final
  materials. `FigureModel.Spawn(name, parent, side)` only instantiates it; the side colour, the hit flash and the
  fade go per renderer through a property block, so every figure still shares its materials.
