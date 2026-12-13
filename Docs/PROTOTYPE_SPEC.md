# Prototype specification

> Implementation handoff for the first playable vertical slice. Read this file first when
> implementing the prototype.

## 1. Goal

Build one small, playable **Map 3-style** real-time card puzzle using placeholder art:

```text
enter match
  -> see prepared deck and random hand
  -> mana regenerates
  -> deploy troops and extraction
  -> enemy barracks produces and sends troops down a road
  -> attack the enemy base while defending the player base
  -> win or lose
```

The prototype must prove the real-time loop, not final content or presentation quality.

## 2. In scope

- One playable map.
- One player base and one enemy base.
- One enemy barracks.
- One enemy storage that gives a resource reward when destroyed.
- Mana, steel and spirit stone as match resources.
- One generic extraction card usable on all three resource node types.
- Four mana-only troop cards: basic melee, basic ranged, Guardian and Mob.
- Deck, four-card hand, next-card preview and card rotation.
- One-mana manual hand cycle.
- Player placement and legal placement validation.
- Enemy defensive troops near the enemy base.
- Enemy offensive troops produced by the barracks and sent down one road.
- Basic target priorities and movement/combat.
- Win and lose states.
- Minimal readable UI and debug controls.

## 3. Explicitly out of scope

- Online/PvP or networking.
- Gacha, account progression and persistent save data.
- Final card upgrade economy.
- Multiple playable maps or procedural generation.
- Champion cards.
- Complex resource logistics or worker transport.
- Advanced terrain destruction.
- Final art, animation polish, audio or VFX polish.
- Complex command/micro-control.

If a feature is not required to complete the vertical slice, do not implement it in this pass.

## 4. Baseline parameters

All values are prototype defaults and should be centralized in config/data assets rather than
scattered through code.

| System | Default |
| --- | ---: |
| Deck size | 8 cards |
| Active hand | 4 cards |
| Next-card preview | 1 card |
| Mana cap | 10 |
| Mana regeneration | 1 per 3 seconds |
| Hand cycle cost | 1 mana |
| Enemy barracks interval | 10 seconds |
| Enemy barracks active troop cap | 5 |
| Basic melee group | 3 units |
| Basic ranged group | 3 units |
| Guardian group | 1 unit |
| Mob group | 5 units |
| Enemy road | 1 authored route |

Tune values only after the complete loop works.

## 5. Match resources

- **Mana** regenerates over time, has a cap, and pays the primary card cost.
- **Steel** is a physical/defensive resource.
- **Spirit stone** is a magic/recovery/utility resource.
- Resource nodes have a finite amount in the prototype.
- The generic extraction card is placed on a node and extracts a bounded amount over time.
- The prototype may simplify extraction to direct inventory gain; worker logistics are out of scope.

Cards in the first slice are mana-only. Steel and spirit stone exist to validate the resource/map
layer and can be used by the extraction card and enemy storage reward without requiring advanced
multi-resource troop cards yet.

## 6. Card and hand rules

- The prepared deck contains 8 card definitions.
- The active hand contains 4 cards.
- Playing a card pays mana, creates its entity, removes the card from the hand and draws the next
  card in the deterministic deck cycle.
- The played card returns to the back of the cycle.
- Cycling costs 1 mana and advances the hand through the normal cycle; it does not create cards.
- A card is paid on successful placement commit, not on selection.
- Invalid placement must be visibly rejected without spending mana.

## 7. First card set

Implement these cards as data-driven definitions:

| Card | Role | Group |
| --- | --- | ---: |
| Basic melee | Stable frontline | 3 |
| Basic ranged | Protected ranged damage | 3 |
| Guardian | High-health anchor | 1 |
| Mob | Fast distraction/coverage | 5 |
| Extractor | Extracts the selected node's resource | 1 building |
| Mine | One-shot area damage; optional later hook for node mining | 1 tool |

The first playable deck may contain the four troop cards plus extraction/mine cards and filler
duplicates until the deck has 8 entries.

## 8. Unit behavior

### Player troops

Player troops are offensive by default and use a card-specific target-priority profile. The player
controls placement and timing, not constant direct micro-orders.

### Enemy defensive troops

Stay near the enemy base/assigned structure and attack hostile units entering their guard range.
Return to the guard area after losing their target.

### Enemy offensive troops

Spawn from the enemy barracks, follow the authored road and attack the player base. If the route is
blocked by a valid target, use the simplest available target rule; do not build a complex planner
for the prototype.

## 9. Map layout

Use one small authored map with this logical layout:

```text
[Enemy Base]      [Enemy Storage]
      ^                  |
 [Defenders]      [Enemy Barracks]
      ^                  |
      +------ Enemy Road+
                       |
                  [Player Base]

 [Mana Node] [Steel Node] [Spirit Node]
```

The exact geometry can differ, but the map must have readable lanes, clear resource nodes and no
large empty travel area.

## 10. Victory and defeat

- Victory: enemy base is destroyed.
- Defeat: player base is destroyed.
- Destroying enemy storage grants its stored resource directly.
- Enemy barracks continues producing at its interval while alive.
- Mana stops being useful above its cap; the player is naturally punished for waiting at full mana.

## 11. Debug requirements

Add lightweight debug controls where practical:

- restart match;
- add mana;
- spawn a selected card;
- show unit target priority/range;
- show resource node remaining amount;
- show enemy road and barracks timer;
- win/lose test buttons.

## 12. Done definition

The prototype is done when a player can complete a full match without editor intervention, and can
understand why they won or lost. Placeholder art is acceptable; broken state transitions, hidden
costs and untestable AI are not.
