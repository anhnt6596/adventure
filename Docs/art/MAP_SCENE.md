# The stage map's scene: how it is built

What the player sees and does is in [UI_DESIGN.md](../design/UI_DESIGN.md#stage-map). This is how the scene behind the wheel is made, how a
new one is added, and how it goes into the game.

The source is the mockup: `Docs/ui-mockups/stage-wheel.js` (shapes, scenes, motion) and `stage-map.js` (taps, dragging, popups). The numbers
are there; here are the rules they follow. A mockup unit is two units of the game's panel.

## The look

- Flat shapes without outlines. A thing has a light side and a dark side, no more.
- Two shapes that meet overlap a little. Laid edge to edge, a hairline of what is behind shows between them.
- What moves or fades stays behind the wheel. The stages keep their own colours in every scene: they must read at once.
- From back to front: sky, stars, sun or moon with its light, aurora, lightning, clouds, islands, gulls, heavy clouds, far rain, far sea, fish, middle and near
  sea, the light's path on the water, rings of rain, deck, rail, wheel post, near rain, wheel.

## Motion

Two motions are worked out apart and added: what the ship's turning gives, and what the thing does by itself.

**Turning.** One turn of the wheel is one turn of the ship, so every far thing comes back to its place after it.

- A thing's *way round* is how far it travels in one turn. In view for a share *s* of the turn: way round = width of the view / *s*.
- The sun, high up: two thirds. The horizon: half. Anything between, by its height, in a straight line. So the lower, the faster.
- The three layers of sea go at 1, 1.1 and 1.2 times the horizon's speed.
- Everything goes against the wheel's top.
- What lies on the sea (rings of rain, the leaping fish) goes with its layer. What lies on the deck stays with the ship.

**By itself.** Clouds have a wind of their own, the lower the stronger; each layer of sea rolls, the nearer the faster, and heaves in its own
time. Fish, gulls and lightning come at random within limits, seldom.

- Things leave and come in outside the view, never in sight. A thing that goes round exists all the time, in view or not; it is not switched on and off.
- The clock and the turning go on when the chapter changes: only the light changes.
- In the mockup, a device set to reduced motion stops all of this.

**Sun.** Its path is almost level. All its light fades toward the edge of its way, so that it can come in on the other side without a jump. The rail's shadows
lean away from it, more the farther a post is from under it, and are faint when there is no sun.

## Colour: one formula for all scenes

Each colour in the drawing has a name and its colour by day. A scene gives only a few colours, and `lookOf` works out the rest:

| A scene gives | For |
| --- | --- |
| `sky`, `sea` | their own colour; the two nearer layers of sea are fixed shares of `sea` |
| `light` | what falls on things; white leaves them as by day |
| `glow`, `ray` | round the sun or moon, and its beams or rings |
| `under`, `smoke` | only where the formula gives clouds a wrong colour |
| `moon`, `full`, `low`, `sun`, `stars`, `rain`, `snow`, `aurora`, `lava` | 0 to 1: which parts show, and how strongly |

- A thing: its day colour times `light`, then some of the air's colour over it. Air is between `sky` and `light`; the dimmer the light the more of it, and
  more on far things than on near ones.
- The wheel and the fish take about two thirds of `light` and no air, so that they stand out.
- What shines by itself (lava, lightning, aurora, sparks) keeps its colour.
- By day the formula must give the drawing's own colours. Check it after every change to the formula.
- Going from one chapter to another, every value goes over from old to new in 0.7 s, both ways.

## Adding a scene

1. Add its colours to `scenes`, and its name at the chapter's place in `sceneOf`. Try it with colours alone first.
2. A new part (a kind of weather, another island) gets a 0 to 1 switch of its own, 0 in all other scenes, and does no work while it is 0.
3. Another island or mountain only where colour cannot carry the scene, as for the volcano. It fades over in the same place.
4. Look at it beside day and night, with the wheel at rest and turned by three stages. Change to it and back: both must fade.

## Screens of other shapes

The panel is always 1080 high; only its width changes, and the sheet of chapters keeps its own. So only the width *V* left for the scene changes: about 710 at 4:3,
1190 at 16:9, 1610 at 19.5:9, 1670 at 20:9.

- **The scene is never stretched or shrunk.** A wider screen shows more sky, sea and rail to the sides; horizon, rail and deck keep their height.
- **The wheel stays in the middle of *V***, at full size where it fits. Narrower than about 940 it shrinks alone, the scene does not.
- **Ways round follow *V***: 1.5 *V* for the sun, 2 *V* for the horizon. So the shares of a turn, two thirds and half, are the same on every screen.
- **Where things start is a share of *V***, not a fixed place: the sun in the upper right, the island by the left edge, the mountain by the right one.
- **What fills the width is made to repeat** (sea, heavy clouds, rain, snow, rail posts) and laid until it covers *V* and one repeat more.
- **Own speeds stay the same** on every screen: wind, waves, rain.
- The back button covers the lower right corner: nothing that matters goes there.

## In the game

- `node Tools/Mockup/map_scene.mjs` takes shapes, colours and numbers out of the mockup into `Resources/Drawings/MapScene.json`. Run it after every change to the
  scene; nothing is drawn again by hand. A new scene of colours and existing parts needs nothing else.
- `MapScene` moves the parts by the mockup's formulas, `MapLight` works out the colours, `MapPicture` and `MapWeather` draw, `MapHelm` joins scene and wheel. A new kind of motion is
  written in both, with the same numbers.
- A shape is drawn once and then only moved. Only what changes its own shape is drawn every frame: aurora, rings of rain, shadows while the ship turns.
- **See-through colours**: the game mixes light, a browser mixes colour numbers, so the same thickness comes out too bright. `MapLight.Thick` corrects it, given the colour behind.
- All scenes can be looked at in the Gallery, tab "Map scenes". Compare them there with the mockup; soft fades (glow, beams, aurora) are the likeliest to differ.
- Rain, snow and aurora have the most moving parts: measure them on a phone, and lower their number before giving up their look.
