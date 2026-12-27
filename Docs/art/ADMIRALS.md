# Admirals: look, motion, models

The admirals' art as decided. Their rules in battle are in [BATTLE.md](../design/BATTLE.md) (Đô đốc). How to build
or change one: the `build-admiral` skill.

The source is the mockup `Docs/ui-mockups/admirals.html`: the three starters on the ship's three chairs. The game's
models are made from it; nothing about an admiral's look is decided in Blender or in Unity.

## One character, two poses

Each admiral is one character shown seated on his chair or standing in front of it. Seated and standing are two
models, but everything that exists in both is the same. Head, body and arms are kept as standing; only the legs change
to make him sit:

- the same head (hat, turban, beard and all), the same size;
- the same body: as wide, as deep and as tall as standing (a short body as short in both); seated it may sink into
  his lap, never shrink;
- the same prop in the same paw, gripped at the same point, the same length;
- the same arms: one sleeve and paw, only turned differently at the shoulder (seated, a free paw on its armrest);
- the same boots, the same clothes.

## The starters

| | Bang chủ (Kiều Phong) | Bà Sương | Tù trưởng |
| --- | --- | --- | --- |
| Build | broad shoulders (1.15 wide) | body short (0.65) | stock |
| Fur | paler than the stock dog | white | warm brown fur, slightly lighter caramel muzzle, dark brown ears and a near-black nose |
| Head | khăn xếp turban: black wrap in front, pale cloth round the rest, a soft bag on top; ears tucked under its edge; a stubble beard band | fluffy hat | headband with a great fan of eleven long dark-tipped feathers and a row of seven short ones before it; drooping ears under the band |
| Clothes | cream robe with striped cuffs; grey shawl in charcoal stripes, one seamless piece (seated it spreads over the lap and the seat); white trousers, brown boots | icy-blue coat edged in white fluff; a gown of three even steps from the hip down, no feet showing | fur mantle, fang necklace, hide skirt with tassels, bands on wrists and shins |
| Held | nothing | umbrella (1.08 long), same paw both poses, seated the paw beside her chin so the shaft clears head and hat | staff (1.5 long, held 0.55 from its foot), paw out in front in both poses so it clears the chair |
| On his table | a wide bowl of wine; the jar | a teacup on its saucer; the teapot | a coconut shell of water; his horn |

- Bà Sương seated: her gown's top step (over the hip) as wide as standing; the two lower steps pressed out wider
  (0.5 and 0.62 against 0.46 and 0.52) and a fifth longer. Her legs are short: thigh and shin alike, the gown clear
  of the deck.
- The tables: every table laid the same way, square to it: the drink at the inner corner on the right as the player
  sees the table, the other things on the other half, laid in its free space evenly: as far from the drink as from
  the table's edges, all of it on the table. The chief's horn: its mouth at the back, running to the front, its bell
  curving round in front of the shell (an L seen from above).

## Idles

Calm: breathing, a slow turn or tilt of the head, a small sway of a prop (the umbrella turns ±5°). No bouncing.
Standing idles start at rest each time he stands: he does nothing at once on getting up.

## Standing up and sitting down

About half a second. The seated model leans forward and lifts off the seat, speeding up; at the quickest point
(two fifths in) it is swapped for the standing one, which carries on, steps forward and lands in front of the
chair with a small dip. Sitting down is the same run backwards. What hides the swap:

- the head and the held prop are each one piece, handed from one pose to the other where they are and eased into
  place, so each moves in one line; the prop never leaves the paw;
- at the swap the standing model is turned and moved so its head is exactly where the seated one's was, then
  eased upright;
- while moving the head settles straight, so both poses meet with the head straight.

## The models in the game

- Made per admiral in pieces, as the move needs them: the seated body, the standing body (both without head and
  prop), the head, the held prop, and his table's things (Kit). Each one mesh with its look (the mockup's painted
  pictures side by side, and one small square for each plain colour) on one texture, its skin. The stand-up move comes with them, sampled from the
  mockup: where each piece is along it. In the game the move is played from these samples, so it is the mockup's.
  One command makes all of it: `node Tools/Blender/admirals_export.js` (mockup export in headless Chrome, then
  Blender). Names: `Admiral<Bang|Frost|Chief><Seated|Standing|Head|Prop|Kit>`, the move `Admiral<…>Move.json`.
- In the Gallery, tab Admirals: every starter in one and the same chair at one and the same table (the first
  chair's, `AdmiralChair`), the table laid with his own things, so the admirals are judged against the same
  furniture; the camera stays put from one admiral to the next. Stand up / Sit down plays the move.
- The default chair order is Tù trưởng, Bang chủ, Bà Sương. In battle the commander takes the central front
  chair. Left and right officers occupy independent optional chairs. The models and table kits move together
  and an empty chair stays down. Lit as the ship's cloth (it takes the skin as its picture), casting shadows, taking
  none.
- The ship model's tables are bare; each admiral brings his own things.
- In Gallery → Admirals, Bang chủ shows the casting pose close up. Đô đốc · Island seats the three on the island's
  ship, the one picked in the middle chair: only he casts his main skill (Chưởng Rồng with its split of 3 or 5,
  Gọi chó săn with 1 to 3 hounds, Mưa băng with 2 to 4 seconds of freeze); every admiral's passive can run (the small
  dragon pass, Mây mù, Tia băng), on practice cats walking down the main axis. Theo chiêu follows a cast and returns
  to the previous camera. These are visual previews. In battle Bang chủ, as the commander, casts Chưởng Rồng; the others stay seated.
- Rebuild the Dragon Palm preview with `node Tools/Mockup/dragon-palm.js`, then export its pieces with
  `node Tools/Blender/admirals_export.js --dragon`. Keep the shoulder scale above the arm pivots.
  The head stays shared with the regular figure. The cast and flight samples are relative to the seat.
- Bang chủ fighting on foot (down from his chair, his palm wind, the dragon from a leap, the larger health bar) is drawn
  in `Docs/ui-mockups/bang-fight.html`, made by the same `node Tools/Mockup/dragon-palm.js` from `bang-fight.js`. Its
  pieces and moves (stand, walk, blow, leap, fall) reach the game with `node Tools/Blender/admirals_export.js --fight`
  (`AdmiralBangFight*`); the game plays them in `AdmiralOnFoot`.
- Tù trưởng's and Bà Sương's casts and passive gestures come from the same page: `node Tools/Blender/admirals_export.js
  --casts` cuts each body where the cast bends it (seat, legs, torso, one arm model) and samples every move (the cast
  for each pack size, the staff thrust, the umbrella toss, the levelled umbrella) relative to the seat. The effects
  (smoke streams, fog cloud, sleet, snow, frost, beam, frozen cats' shards) are rebuilt in code from the page's numbers.
- Gallery → Admirals → Tù trưởng · Chó săn previews two or three hounds, their run, shared bite and smoke
  transitions. Rebuild with `node Tools/Blender/admirals_export.js --hounds`. Each coat uses six skinned
  pieces and twelve leg blocks, animated from the local poses sampled in `chief-hounds.js`.
