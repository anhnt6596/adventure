# Models

Every battle and lobby figure is a Blender model, exported as FBX. There is no artist on the project: the Blender
scripts are the source and the AI writes them. The code-built figures (`Figures/*.cs` built from `BlockFigure.Cube`)
are replaced one by one.

Items have no 3D model: an item is a 2D icon (`ItemDef.icon`); until it has a picture, its name shows in its place.

## Pipeline

- Scripts: `Tools/Blender/`. Shared helpers in `lib.py`, one script per figure.
- Run headless: `blender -b -P Tools/Blender/build.py -- <Figure|all>`.
  Blender 5.3 is installed at `C:/Program Files/Blender Foundation/Blender 5.3/blender.exe`.
- Output: `Resources/Models/<folder>/<Figure>.fbx`, the folder by what the name begins with (`ModelKey.cs`, the one
  table; the export scripts read it through `Tools/Blender/model_paths.py` and `.js`). A new kind of model gets a line
  there. Unity loads it with `FigureModel.Spawn("<Figure>", ...)`.
- A model designed in a web mockup goes the same way: made an FBX with its picture and material before it enters the game, never
  built by a script or put together from a data file while the game runs. The script that makes it stays in `Tools/Blender/`.
- Each script also renders `Tools/Blender/previews/<Figure>.png`, so the shape can be checked without Unity.
  This folder is not committed.

## Rules for a model

- **Units**: 1 Blender unit = 1 Unity unit. Build at the size the code builds today: same local frame, same front.
  Export with Y up and -Z forward, axis conversion baked, scale applied.
- **Standard scale**: a character's model may be made at any size; what brings it to its right size among the others is
  its one number in `Resources/Models/ModelScales`, in the battle's world. A new character gets its line there before it
  is used, and is judged standing beside an admiral and a troop. Everything that shows it (battle, ship, card page,
  scenes) reads that number (`ModelScales.Of`); nothing types a size of its own or fits the model to its box. A place
  with a scale of its own multiplies everyone in it by one number. Exception: a figure that is part of a building is
  sized with the building.
- **Axes from a mockup**: a three.js mockup's x, y, z are Unity's x, y, z (the ship: lib.py's u2b and
  turn_for_unity; the admirals: admirals.py). Whatever a model is made from, it reaches Unity on this rule, and
  anything placed by numbers sampled from the mockup (a move, a table's place) is taken unchanged.
- **Colour**: a plain block's colour is its vertex colour; a pattern or flat detail is painted (next rule). A texture
  is also fine wherever else it pays (a repeating floor, a sail's picture). Material slots are only for what the material must
  change, never for colour, and each is named for the `Look` material it imports as (`Figure`, `FigureNoShadows`,
  `ClothNoShadows`); see RENDER.md "Nhận bóng".
  The vertex colour's alpha marks the side colour (dog or cat):
  - alpha 1 keeps the vertex colour;
  - alpha 0 takes the side colour Unity passes in, multiplied by the vertex rgb: (1,1,1,0) is the plain side
    colour, (0.66,0.66,0.66,0) a darker band of it.
  - Colours are the mockups' numbers, exported as they are (colors_type SRGB keeps them unchanged); `Game/Figure`
    uses them as linear albedo, as three.js does in the mockups (Docs/art/RENDER.md, Số màu).
  So one model serves both sides and every team tint.
- **Small details go in a texture**: a small detail that only hugs a surface (a flower or print on
  cloth, stripes, a hem, a bucket's hoops and handle, plank lines, nails, bands, trim, a grip on a lid) is painted on the part's texture, not built from boxes; boxes are for
  what changes the silhouette. Small props share one texture atlas, so they add one material, not one each.
- **Shadow receiving** (Docs/art/RENDER.md, "Nhận bóng"): only the ground and static structures receive shadows; troops,
  figures, projectiles and effects only cast. On a structure, large surfaces receive (floors, roofs, walls,
  stairs, hatches, flush decals on walls) and small parts don't (rails, masts, sails, lamps, furniture, barrels,
  rigging). A troop model uses base `FigureNoShadows`; a structure or scenery piece uses base `Figure`, or
  base `FigureNoShadows` with its large faces marked `takes`. Never decide it by name or at runtime.
- **Vertices**: a vertex holds one place, normal, colour and picture place (uv), so a corner is stored once for every
  different set of them. Flat shading alone gives a block 24 vertices for 12 triangles, a ratio of 2: four to each face.
  `FlatMesh` joins the corners where only the normal differs, which leaves a block 8 (0.67). Its faces' normals are
  packed into the corner's one normal, which only the `Game/*` shaders read (RENDER.md, "Shader").
  - FBX models are joined at import. A mesh built in code is built with `BlockMesh`, or calls `FlatMesh.Weld` before it
    is uploaded. Skinned meshes are not joined: keep a rigid moving part a separate object, not a bone, unless
    a model has many small ones, where the draws saved are worth more (`joined`, "Moving parts").
  - These still split a corner: another colour, another place on the picture, faces not square to each other. A stored
    normal that is not its face's (rounded shading, a face lit as its other side) is never joined.
  - A model in vertex colours, each block one colour, comes to 0.67 to 0.9. A model with a skin comes to about 1: on
    a skin all faces of one plain colour lie on that colour's one square, and only painted faces have places of their own.
    Never unwrap a model so that every plain face gets its own place: that alone brings the ratio to 2 and over.
  - A thin layer lying on a face (a feather's dark tip, its quill) is painted on the face, not built as another block.
  - Count: `blender -b -P Tools/Blender/count_vertices.py -- <name...>` (no name: every FBX). It joins as the import does
    and shows how many vertices the picture and the colours cost.
- **Moving parts**: separate objects, named exactly as the code looks them up (`Ramp`, `Sail`, `Mast`...), with the
  origin on the pivot the part turns about. A part under another part is exported on the root as `<part><<parent>`
  (Blender's baked axes go wrong two levels down); `FigureModel` puts it back under its parent and renames it.
  Marks at the end of its name in the FBX, set by `lib.py`'s `mover` and taken away by `ModelImport`: `~` (`casts=False`) it casts
  no shadow; `+` (`joined=True`) all such parts are drawn as one skinned mesh, each still turned and moved by its name; `^` (`Obj.crowd`) its corners are left apart, for a model
  drawn many as one (`ModelCrowd`).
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
  > dom.html`), then `node Tools/Blender/zfight_ship.js dom.html`. It lists the faces that
  overlap in one plane (within 1e-4), leaving out those of the same plain colour.
- **Shape**: the same blocks as the code-built look, no bevel. The ship is built face for face from its
  mockup (`Docs/ui-mockups/ship-tile.js`, dumped by `Tools/Blender/ship_dump.html` in headless Chrome).

The admirals: made from their mockup, each model's look on one texture (its skin); see
[ADMIRALS.md](ADMIRALS.md).

The ship: `blender -b -P Tools/Blender/build.py -- DogShip` rebuilds `DogShip.fbx` and its picture
`Art/Textures/ShipPaint.png`, worn through `Look/ShipPaint` (takes shadows) and `Look/ShipPaintNoShadows`. The mockup
shows both sides of every face, the game only the front: the script turns each face outward, and doubles those seen from
both sides. She is the one ship of the game: in battle, in the opening and in the gallery. At the home island's pier, seen from
far off, lies the same ship told in few triangles (`Docs/ui-mockups/island-ship.js`): her shapes and measures, the thin layers
painted, one mesh that neither casts nor takes shadows. `build.py -- DogShipFar` rebuilds her (`DogShipFar.fbx`, her picture
`Art/Textures/ShipFar.png` on `Look/ShipFarNoShadows`). A change to her look is made in both mockups.
Her masts, yards and sails are drawn as one mesh, put together and bent by `DogShip.Works.cs`; her lids, door, plank, wheel, rudder
and anchors are `joined`.
`DogShip.Works.cs` moves her sails, masts, lids, plank and anchors by the mockup's numbers: change them together.

## Cat forts

The 18 bases in Gallery → Bases come from `Docs/ui-mockups/cat-forts.js` in the order of its selector.
Run `blender -b --python-exit-code 1 -P Tools/Blender/build.py -- CatForts` to rebuild them and the shared practice
shield. The dump uses Node and three.js r160 from `Temp/PortVerify/three.module.js` or unpkg. It reads the island's
block and guard builders, then uses the ship's block matrices, face masks and Blender export helpers.
Run `blender -b --python-exit-code 1 -P Tools/Blender/verify_cat_forts.py` to reimport the FBXs and compare pivots,
faces, normals, colours and material slots with the mockup.

The seated pose is the bind pose. The feet and arms rotate relative to 1.48 and 0.95 radians respectively.
`CatFortPreview` plays the departure in Gallery only. The shield is spawned separately at `ShieldAt`.

## Figures dumped from their code

The troops, bosses and structures are built in C# (BlockFigure and the structure classes) and made into models
block for block, so they look exactly as the code builds them:

1. In Unity: DogvsCat/Gallery, Play, then DogvsCat/Models/Dump figures. Every figure is built in boxes and written to
   `Tools/Blender/blocks/<Figure>.json` (`BlockBake`; not in git).
2. `blender -b -P Tools/Blender/build.py -- blocks` makes `Resources/Models/Figures/<Figure>.fbx` from each (`blocks.py`).

The code still builds every pivot and still animates them; with a model, `BlockFigure.Cube` builds no box and
`FigureModel.Attach` hangs one mesh per pivot on it (`@<path>`), plus the boxes that cast a ground shadow
(`#<path>`), drawn as the shadow only. A box in the side's colour, or a darker shade of it, takes the side colour.
A model is what the code built when it was dumped: after changing a figure's code, dump and build again. Kept as
boxes: anything built after the figure (shots, sprays), glowing fuse parts, the kennel's yard (built to the camp's
size), palisades, item and card emblems.

To look at the five dogs that stay, the cats and the bosses with their moves in a browser: `Docs/ui-mockups/troops.html`. It plays
what `node Tools/Mockup/troops/build.mjs` records from the figures' own C# (no Unity needed); run that again after
changing a figure's code or its card's numbers. The page is never the source: change the C#.
A new look is tried first on copies of the figures' files in `Tools/Mockup/troops/trial/`: the page shows it beside the
game's own (Bản cũ / Bản thử). Once approved, the copies go over the game's files and `trial/` goes.

## Scenery

`Tools/Blender/nature.py` builds the battle map's trees and rocks, one FBX each: TreeOak, TreePine, TreePoplar
(about 2.5 to 3 units tall), RockSmall, RockMid, RockBig (0.3 to 1.2 units). Unity units, pivot at the foot, no side
colour, no moving parts. `build.py -- TreeOak` (or any of them) rebuilds one.

## Island previews

Gallery → Islands lists the dog lobby and the cat islands. From the repository
root, `blender -b -P Tools/Blender/build.py -- DogIsland` rebuilds the lobby and
`python Tools/Blender/cat_islands.py`, with an optional directory holding `three.module.js` and `OrbitControls.js`
from Three r160, the cat islands. The readers keep local pivots and lay the game's sea (`DepthSea`) from the depths in the file.

The command writes every model of the lobby. What could stand in another scene is a model of its own; the island only says which
stands where:

| Model | What it is |
|---|---|
| `Islands/DogIsland` | the land, its houses, trees, rocks and pier: `Ground` (no shadow), `Built`, `Stream` |
| `Village/Villager` | every villager: one body in the side colour, and the parts that differ by what he does (`ArmRSword`, `HeadHarvest`...), two loads to carry. Put in a scene with `Villagers`: a role, a colour, a place. 1.4 tall |
| `Village/VillageCastle`, `Wheel`, `ChestShop`, `Market`, `Lookout`, `Lighthouse`, `Balloon` | one each, unturned, its foot at zero |
| `Village/VillageBoat` | the hull in the side colour; `Awning`, `Haul` and `Net` as wanted |
| `Village/VillageGull`, `VillageScout` | the gulls over the sea; the bigger one that leads the homecoming, her wings in joints |
| `Ships/DogShipFar` | the ship at the pier (`build.py -- DogShipFar`) |

`DogIsland.bytes` beside the land holds no shape: the places, the villagers' roles, the couriers' ways, the loop of what floats and
flies, the tap boxes, the sea's depths. `FigureModel.Place` puts one of these models anywhere; those that stand there many times over
and move (villagers, boats, gulls) are drawn as one with `ModelCrowd`.
The cat islands are still compressed data, shapes and all; the battle puts the game's own ship there.

What moves by itself there plays as a loop, so every rate must come round within its length: whole multiples of .31 for
the balloon, boats, gulls and ship, eight seconds for the villagers (`Villagers.Round`). The bake stops at a loop that does not close.

### Mixed cat islands

An island is put together in Unity (`CatIslandMix`) from one choice of each part, as `cat-kit.js` lists them: shape,
trees, houses, soil, paint, water, and one of the 18 bases. No combination is baked:

- `CatIsland_<shape>`: the shape's land, sea and landmarks, then its trees of each kind and its houses of each style.
  A block is stored as its place, turn, size and faces; Unity builds and merges the meshes.
- `CatIslandForts`: the 18 bases, standing still. `CatIslandBridge`: the bridge and the paving before the base, one for
  every island. `CatIslandKit`: the choices, their names, the presets (each with its own
  base) and the shared pictures.
- A colour is a swatch: the palette it follows (none, soil, paint or water) and its value under each choice. The bake
  finds this by moving one palette at a time, and stops if a colour follows two.

`CatIslandKit.Roll` gives a random island by the mockup's rules: kept parts stay, the rare shapes share one fifth of the
rolls, the boss's shape is only picked by hand. After changing the mockup, run the bake again; it reads the
mockup's own lists, so new shapes, trees, houses and colours need nothing else.

## The cat island

Baked from its mockup (`Docs/ui-mockups/cat-island.html`, by `Tools/Blender/cat_islands.py`), put together by
`CatIslandMix`; `CatIsland` lays it out for the battle, with the ship. A tile of the land is as wide as a square of the battle
(`CatIsland.LandScale`), the troops and the ship at their own size. What is never seen is never built, and what is seen keeps its detail; the full rules are the
`cut-unseen-geometry` skill (`.claude/skills/cut-unseen-geometry/SKILL.md`):

- Build the full circumference of every island, including rear islands, inner channels and coves. Check the
  shore in a full orbit and from the docking camera.
- Earth walls cover only exposed height differences. Drop buried faces and hidden bottoms.
- Keep fine detail along visible shorelines and shallow shelves. Flatten unseen deep seabed and merge flat
  regions into the fewest triangles that maintain continuous edges.
- The water stays clear everywhere.

## Unity side

- `ModelImport` (Editor) imports everything under `Resources/Models` the same way: no animation,
  no cameras or lights, vertex colours kept, no tangents (no `Game/*` shader reads them), and
  the corners of flat faces joined ("Vertices" above).
- `ModelImport` puts each material slot on `Look/<slot name>.mat` at import, so the prefab carries its final
  materials. `FigureModel.Spawn(name, parent, side)` only instantiates it; the side colour, the hit flash and the
  fade go per renderer through a property block, so every figure still shares its materials.
