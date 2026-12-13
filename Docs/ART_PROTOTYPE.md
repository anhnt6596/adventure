# Prototype art rules

> Art exists to make the systems readable and cheap to replace. It is not final production art.

## Visual target

- Keep the existing 2D sprite in a 3D world presentation.
- Use simple generated sprites, primitives or flat-color placeholder textures.
- Prefer strong silhouettes and readable color over detail.
- Use the existing camera, billboard and fake-lighting pipeline where possible.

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
