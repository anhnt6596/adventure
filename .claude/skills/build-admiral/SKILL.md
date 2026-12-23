---
name: build-admiral
description: Use before touching Docs/ui-mockups/admirals.html, Tools/Blender/admirals*, Resources/Models/Admiral* or AdmiralFigure.cs, and whenever making or changing an admiral (Đô đốc): his look, seated or standing pose, held prop, table things, idle, the stand-up/sit-down move, or putting him into the game. From the user's request to the mockup checked and the game's models rebuilt, without being told each step.
---

# Build an admiral

Read the build-model skill first: an admiral reaches the game by its paths and its axis rule (Docs/art/MODELS.md).

What is decided about the admirals (look, poses, tables, motion, how the game gets them) is in
`Docs/art/ADMIRALS.md`. Read it first; change it in place when the user decides something new. This skill is how to
work. When the request starts from a picture, also follow `figure-from-reference`.

## Where things are

- Mockup, the one source: `Docs/ui-mockups/admirals.html`. One builder per admiral `name(g, stand, ph)` (seated
  through `seated(g, o)`, standing through `standing(g, o)`, one shared `o`: colours, fur, faces, coat, options such
  as `torsoK`, `earTop`, `noEars`). Table things in `kits`. Chairs, the swap between poses and the move in
  `fillSlot` / `pose`.
- Look at it: `.claude/skills/figure-from-reference/shot.sh`, or headless Chrome `--screenshot` with
  `?t=2` (time frozen), `lineup=n` (who sits where: chair i gets `Adms[(n+i)%3]`), `stand=1`, `seat=i` (close on a
  chair), `table=i` (close on a table's top), `cam=deg`, `zoom=x`, `k=0..1` (run the stand-up move to k and stop).
  Use a fresh `--user-data-dir` if a render looks unchanged after an edit. The user opens the file and presses F5.
- The ship around them comes from `ship-model.js` through `dog-ship-glb.js` (the built ship): change the ship there,
  then `blender -b -P Tools/Blender/build.py -- DogShip`.

## Rules learned the hard way

1. **Do exactly what was asked, in a moderate step.** "Shorter", "wider", "a bit" = 10–15% from the current state;
   a number given = that number. Too much? Step back halfway. Nothing extra the user did not ask for.
2. **Ask when a request can mean two things** (which part, which side, whose right). A curse or a scolding is
   not a change request (it often arrives late, about an older state): change nothing for it. A question ("why")
   gets an answer, not an edit.
3. **Think of the real thing before setting numbers.** A gown pressed by sitting spreads low, not at the hip; short
   legs are short in thigh and shin alike; a gown hides the feet; a drink sits by the hand.
4. **Both poses match** (ADMIRALS.md "One character, two poses"): head, body and arms as standing, only the legs
   change to sit. Put seated and standing renders side by side and
   check head, body width and depth, body height, prop, hand, grip, length, boots before reporting. Never move a prop
   to the other hand to dodge a clash: move the paw. Never mirror a pose's frame (`scale.x = -1`).
5. **One piece of cloth is one mesh** (a shawl, a gown step): never several boxes for one seamless thing.
6. **Something meant to be under a hat stays under it** (ears below a turban's or headband's edge, `earTop`), not
   poking out, not removed.
7. **Each admiral his own colours** (fur, muzzle): never the stock dog's by default.
8. **No overlaps, no z-fighting**: props on a table apart, a prop clear of head, hat and chair.
   Laying a table: settle first whose right (the player's view), then work out each thing's footprint from its
   sizes (bends, turns and scale included) and place it in the middle of its free space in one go, checked from
   straight above. Never nudge a few millimetres per complaint; when a thing changes shape, lay it again.
9. **Things the user dropped go everywhere**: both poses, the idle, the table, the ship model.
10. **Check from an angle that shows it** before saying it is fixed (a 0.01 gap is not "clear of the deck").

## The move and the idles

Keep `pose()` as ADMIRALS.md describes it: one swap at 0.4, the head and the held prop each one piece handed over
where they are and eased (the prop by turning only), the standing model aligned on the head at the swap, the head
settling straight, standing idles starting at rest. Never replace it with a crossfade or a pop. A held prop is
built with its pivot at the grip and set as `lastProp`; the head is built by `head()` (sets `lastHead`).

## Into the game

After any change the user approved, rebuild everything that changed and wire nothing by hand:

1. `node Tools/Blender/admirals_export.js`: the mockup's export (every piece, each admiral's move sampled) and
   Blender for the pieces that changed → `Resources/Models/Admirals/<Name>.fbx`, `<Name>Skin.png`, `<Who>Move.json`.
   Open a skin PNG: its colours must be the mockup's (small squares of plain colour, and the painted
   pictures). Changed `admirals.py` itself? Give it every name, not only the changed ones.
2. Changed the move (`pose`, `dress`)? Nothing else to do: the game plays the samples. New pieces need a matching
   line in the export block and in the game's admiral figure.
3. Ship changed? `build.py -- DogShip` too.
4. The game places them itself (DogShip: admiral i on chair i, his Kit on table i; Gallery tab Admirals: each
   in the one shared chair at the shared table laid with his things, with Stand up / Sit down; every piece on its skin as the picture of a ClothNoShadows material). New
   admiral or new chair order: change the starters' list there and in ADMIRALS.md together.
5. Axes: the project's rule (Docs/art/MODELS.md): a mockup's x, y, z are Unity's x, y, z, as for the ship. It holds
   for the pieces (admirals.py) and for the sampled move and table alike: never change one without the others.
6. Unity is opened only by the user: say what you could not check there (compile, look in battle).

## Before reporting

Render the touched admirals seated, standing, the move (`k=0.38`, `0.43`, `0.6`) and their tables; compare both
poses point by point; look for seams, z-fighting, things through chair, head or hat. Say in Vietnamese, briefly, what
changed, in which files, what you checked and what you could not.
