# Prototype art rules

> Art exists to make the systems readable and cheap to replace. It is not final production art.

## Visual target

- Keep the existing 2D sprite in a 3D world presentation.
- Use simple generated sprites, primitives or flat-color placeholder textures.
- 3D models are an approved prototype fallback for units, buildings and resource nodes. They do not
  need spritesheets.
- Unity primitives such as cubes, capsules and cylinders are approved stand-ins for prototype
  units, buildings, walls, towers and resource nodes.
- Prefer strong silhouettes and readable color over detail.
- Use the existing camera, billboard and fake-lighting pipeline where possible.

## 3D model fallback

The game may use a hybrid scene: existing 2D sprites plus low-poly 3D models. To make both styles
belong to the same world, 3D models should use a shared fake-2D material/render style:

- flat or quantized lighting with one to three clear light bands;
- no glossy specular highlights or realistic metallic response;
- restrained palette matching the sprite/terrain palette;
- flat-shaded or deliberately simple geometry;
- optional thin outline or rim only if it remains readable at gameplay scale;
- the same scene fog/darkness overlay as sprites;
- a simple ground/blob shadow compatible with the existing fake shadow pipeline.

The prototype is also explicitly allowed to experiment with real 3D lighting on these models. This
is a rendering experiment, not a commitment to replace the existing fake-lighting system:

- test a small number of real lights on cubes/cylinders and simple models;
- compare real lighting against the current darkness veil/light-buffer presentation;
- keep light count, shadow quality and layer/culling settings cheap enough for the prototype;
- record which combination makes the 3D model, 2D sprite and terrain feel like one world.

Do not spend time generating polished models before this comparison. A primitive with the right
material and light setup is more useful than an unfinished character asset. Do not assume default
realistic PBR materials are the final look; they may be used temporarily as a comparison baseline.

### Camera and depth rules

- Keep the current orthographic/top-down-ish camera and its controlled yaw.
- Ground every model from a clear pivot/foot point.
- Avoid making sprites and models intersect deeply; transparent sprites and opaque meshes can sort
  differently at their boundary.
- Leave readable gaps around buildings, walls and units where possible; do not rely on tiny
  coplanar overlaps.
- 3D models must remain recognizable from every camera direction the game allows. Do not assume a
  single billboard-facing view.
- Disable realistic cast/receive shadows unless they are deliberately matched to the existing
  fake-shadow look.

### Lighting integration

The full-screen darkness/fog treatment can affect both sprites and 3D models because it is applied
to the scene output. If a 3D model needs to emit light, add a separate light/emission proxy using
the project's existing Light layer rather than introducing a second lighting model.

For the first slice, use one shared material and one shared shadow treatment. A dedicated custom
shader can be added after the model/sprite mix is visible in-game; it should solve banded lighting,
palette tint and outline, not become a new rendering framework.

## Color language

| Element | Color cue |
| --- | --- |
| Player | Blue/cyan tint |
| Enemy | Red/orange tint |
| Mana | Purple |
| Steel | Gray/orange |
| Spirit stone | Cyan/teal |
| Objective | Gold/white |
| Invalid placement | Red overlay |
| Valid placement | Green overlay |

## Placeholder assets

- Units: one simple sprite silhouette per troop role.
- Buildings: colored low-detail 3D blocks with a clear icon or banner.
- Resource nodes: distinct crystal/ore shapes by resource type.
- Cards: icon, colored frame, cost number and short name.
- Effects: simple circles, flashes, expanding rings or flat particles.
- Walls: visible block segments with a clear collision footprint.

## Production constraints

- Do not create final character sheets, large environment sets or elaborate animations.
- Do not spend implementation time on shader polish before the match loop works.
- Every placeholder prefab must be easy to replace without changing gameplay code.
- Use deterministic colors and labels so debugging remains readable.
