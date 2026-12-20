---
name: figure-from-reference
description: Use when the user gives a reference picture (a character, a costume, a hat, a prop) and wants a figure built or changed in the game's block style, in a web mockup or the game. Goes from the picture to the finished, checked figure in one pass, without the user having to point out each detail.
---

# Figure from a reference picture

The goal: the user hands over a picture and gets back the finished figure, right the first time. Every step below
exists because skipping it once cost the user many rounds of pointing things out. The general model rules
(units, colours, z-fighting, shadows) are in the `build-model` skill; this is the procedure on top of them.

## 1. Read the picture, all of it, and write it down

Before any code, write a short list (in the reply or a scratch note) of every part the picture shows, from the
inside out and top to bottom:

- **Layers**: what is worn under what (inner robe → sash → shawl over both). Something seen only in a gap is UNDER.
- **Each part**: its colours, how many bands or stripes, its pattern (upright stripes, rings, plain).
- **Extent**: where each part starts and stops, against the body (striped to just above the sash, plain dark from
  there down past the hip; cuffs: two rings at the wrist; sleeves white in the middle).
- **Open / wrapped**: open in front, wrapped all round, tucked under, hanging.
- **What it covers**: ears under a turban, legs inside wide trousers.
- **Front, sides and back**: what the picture does not show follows the visible side (dark below in front means
  dark below at the back too).

If the user said what the picture is for ("for the shape", "the main hat"), take only that: a picture "for the shape"
gives no colours, trims or ruffles. Do not ask about anything the picture answers.

## 2. Stylize once, to the game's blocks

- **Start from the stock dog** (`dog()` / `head()` in `ship-model.js`): its face, proportions and legs stay. No mouth
  drawn, nothing invented on the face.
- Straight lines and level bands; **symmetric** left and right; whole numbers of stripes. Never copy a photo's
  slant, fold, sag or one-sided drape. Kept asymmetric only where the costume itself is (a crossed lapel to one side).
- Colours: the picture's, clean: white is white (not cream), dark is charcoal (not pure black), no grime.
- Small surface detail (lapel line, cuff rings, sash bands, stubble) is **painted on a texture**, not built from boxes.
- Fewer, cleaner parts: two cuff rings, not five.

## 3. Build it

- **One piece of cloth = one mesh.** A shawl, cape or wrap round the body is ONE seamless mesh: a U or ring
  cross-section drawn up from its bottom to its top (walls + a cap), its stripes laid round it by **true length**
  (allow for any scale on the parent), one canvas period repeated (`wrapS = RepeatWrapping`), so the stripes keep one
  width and run on round every corner. Never boxes butted or overlapped for one piece: they leave seams, slivers,
  z-fighting and stripes that jump at corners. Bang chủ's shawl in `Docs/ui-mockups/admirals.html` is the worked
  example (search "seamless mesh").
- **Separate layers stay separate meshes** (the robe under the shawl is its own block).
- A wide garment that continues the body (a long robe, wide trousers) runs flush with the body above it, no step;
  split by a slit, not by two blocks of another width.
- Hide what is covered; anything an idle (sway) could uncover is the colour of what covers it.
- Idles: calm (breathe, sway), arms even at rest; no prop the user did not ask for.
- **Every pose of one figure keeps the same things in the same hand / on the same side** (staff, umbrella, cup):
  never move a prop to the other side to dodge a clash (move it forward or shorten it instead). Check each pose
  against the others before reporting.

## 4. Check it yourself before reporting

- Render it: `sh .claude/skills/figure-from-reference/shot.sh <page> "<query>" <out.png>` with `SCRATCH` set to the
  session scratchpad (front, three-quarter, back; close enough to see seams). Pages should take `?t=` (freeze time),
  and a way to frame the figure (`focus`, `fcam`, `zoom` in `admirals.html`).
- Put the render beside the picture and go down the list from step 1, part by part. Also look for: seams or light
  slivers at joins, z-fighting, stripes that change width or jump at corners, anything poking through, anything
  touching the head, asymmetry.
- Fix and render again until the whole list passes. Only then report, briefly: what was built, what was checked.

## When the user corrects something

- Change exactly what was said, one moderate step from the current state ("longer" is a little longer, never the
  other extreme); touch nothing else.
- "It was right before" / "go back": restore the previous state at once (keep a backup copy before each change).
- Their words go to any helper verbatim; never add details of your own.
