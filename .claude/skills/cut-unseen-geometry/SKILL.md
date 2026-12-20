---
name: cut-unseen-geometry
description: Use before touching cat-island.html, CatIsland.cs or BattleIsland.cs for performance, and when building or optimizing a static scene (an island, a map, its sea and dressing) for the game or its mockups, when triangles or draw calls are high, or when told something "không cần" / is never seen. Cuts only what no camera can ever see, keeps what can be seen, and measures the saving.
---

# Cut unseen geometry

The game is a mobile web build (Poki): triangles matter. But the user judges the look first. Cut only what no camera
will ever render; make far or flat parts coarser; never delete something that can be seen.

## Know the cameras first

Before cutting anything, list every camera that will ever show the scene and where it can look from. For the cat
islands:

- The battle camera (CardBattleConfig: pitch 30, yaw -45, fov 20, 30 out, centred on the bridge). It **can turn**, so
  the island is also seen from the left: faces toward -x and side walls stay.
- The docking shot: the ship sails in from the front, the camera behind and above it.
- No camera ever looks from **below**, or from **behind** the island.

Derive the rules from that, by yourself. The user expects it without being told piece by piece.

## What goes

- **Downward faces** of every still box: never built. Its other faces all stay, the back (+z) included: trees and
  houses are not cut (the user never asked for it). Boxes tilted or turned far enough that the bottom no longer
  points down keep all their faces.
- **Anything inside the island**: walls between neighbouring earth columns, the tops of earth under the ground, the
  water and seabed under the land. Earth is built as walls only where a column stands higher than its neighbour (or
  the sea), not as boxes.
- **Behind the island**: its back half, past the middle of its land (the mean z of its land cells), so each
  island's own shape decides it, never a fixed z. There: no rocks, no beach sand, and the seabed lies flat.
  - The island's earth walls are not cut: they stand on all four sides, the back (+z) ones and those down to the
    sea in coves behind the island included. The user wanted them; only walls inside the island (between columns
    of the same height) are left out.
  - The flat seabed is not cut out: once it is low-poly, a flat stretch is a few big 2-triangle squares, cheaper
    than the cut edge. Only the seabed under the land goes.
  - The user may ask for it shallower in places; keep such a change near the island, fading back to the open depth,
    so no shallow corner reaches the edge of the depth field.
- Parts sunk below the seabed (earth, piles, rock feet): stop at the seabed.

## What stays

- Everything in view: front and side beaches, shore rocks, sea rocks in front, islets, dressing outside the combat
  strip. "Not needed" about these means **coarser**, never deleted.
- The water everywhere outside the land, clear as designed; never made opaque to hide what is under it.
- The seabed's real terrain in front and at the sides; simplify only where it is flat. Its shoreline stays fine: the
  sand meeting the water is where quality shows.

## Coarser, not gone

- The seabed and the water's surface: each one quadtree over a 512-unit square round the island, smallest square
  0.5. A square splits only while it still holds a cell that needs detail; otherwise it stays as big as it can, and a
  plain square is just 2 triangles, so the far seabed and the open sea are a handful of big rectangles. Past the
  512 square, a fan of a few huge triangles reaches the horizon (2000 out).
  - Seabed: 0.5 where the depth is about -0.4 to 1.5 (dry sand, the waterline, the shallows); 1 where it still shows
    through the clear water (depth under 3); as big as it can elsewhere.
  - Water: 0.5 only along the shore, where the water laps the terrain (depth -0.4 to 0.8); none under the land or
    over dry sand.
  - A square with a neighbour's corners on its sides is a fan from its centre through all of them, so no crack opens
    between sizes.
  - Cut whole squares (under the land), never single triangles: triangles cut one by one leave a
    diagonal saw edge. Do not refine along the cut either: nobody sees it.

  The seabed's real terrain stays: never replace the front seabed with a flat plane. A plane at a fixed depth
  flattens the shelf the user sees, and a plane spanning the sea runs under the island. A uniform dense grid is the
  other mistake: "đều tăm tắp" is what the user calls it.
- The water's depth texture stays fine (0.5 unit a texel): its foam and colour read it per pixel, so a coarse water
  mesh does not spoil the shore.
- Small flat things (cobbles, pavers, flagstones, 1-2 cm tall) cast no shadow.
- In Unity (CatIsland.cs, Bake), still boxes merge into one mesh per 16x16 square, per group (combat strip or
  dressing), per casts/takes shadows and per detail.
  - Small details (under 0.6) go on layer 9, which the camera stops drawing at 60 (`layerCullDistances`), deep in
    the fog by then.
  - Boxes wholly under the water cast no shadow.
  - Boxes under a pivot that moves (flag cloth, lamp shade, boats) stay separate.
  - Earth is EarthWalls: quads only, two meshes (Cliff, Dirt).

## When the words are unclear

"Không cần" can mean "delete" or "make it cheap". Take the narrowest literal reading (behind the island means behind
the island, not around it, not outside the combat strip). If still unsure, ask once before deleting. Relayed words
from another session have been wrong: act on the user's own words, and quote them verbatim when relaying.

## Measure

The mockup has buttons for checking: **Ẩn sương**, **Ẩn nước** (to see the seabed) and **Hiện tris** (wireframe and
the triangle counts: total, seabed, water). Use them, or the same steps headless, to look at the mesh itself.

Measure before and after, and report the numbers. For scale: the cat island mockup went from 595,240 triangles to
55,424 (seabed 500,000 → 10,830, water 51,200 → 6,826) and nothing seen was lost.

- Mockups: `node Tools/Mockup/count_tris.js <page.html> <out.html>`, copy the page's .js imports next to out.html,
  load it headless (`chrome --headless=new --virtual-time-budget=15000 --dump-dom file:///<out.html>`) and read
  `<pre id="tris">`: total, mesh count, heaviest meshes. Keep a copy of the page from before the cut to count it too.
- Unity: the Game view's Stats (Tris counts shadow passes too, so compare like with like: same camera, same view).
  The Claude session cannot open Unity: ask the user for the Tris and Batches numbers, and do not invent them.

Then look at the result from the battle camera and the docking shot: nothing seen may have changed.
