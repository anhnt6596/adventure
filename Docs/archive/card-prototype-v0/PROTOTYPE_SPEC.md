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

## 1.1 Existing project systems to reuse

Do not rebuild systems that already exist in this project. Use the existing framework and map
authoring workflow wherever the system is mechanism rather than old-game policy.

| Existing system | Prototype use |
| --- | --- |
| `Framework/World` (`TerrainGrid`, `TerrainQuery`, `TerrainRenderer`, `TerrainMap`) | Map drawing, walkability, terrain queries and terrain rendering |
| `Framework/GridBuild` (`BuildGrid`, `IGrid`, `PolygonZone`) | Occupancy, legal building cells and placement geometry |
| `Framework/Collision` | Unit/building collision and world collision |
| `Framework/Combat` (`CombatWorld`, `IDamageable`, `HitRegister`) | Combat queries, damage registration and targetable entities |
| `Framework/Sprite3D` | Billboard sprites, camera-facing views and existing lighting presentation |
| `Map`, `MapService`, `SpawnPoint`, `SpawnZone` | Authored map prefab lifecycle and spawn areas |
| `EnemyController`, `DynamicUnit`, `EnemySpawner`, existing attack components | Adaptable movement/combat/spawn mechanism; remove old behavior assumptions |
| `FlowField`, `FlowPursuit` | Navigation for every troop that walks toward a goal; retargeted from "the player" to any target position |
| Existing camera and UI boot flow | Camera, scene boot and UI Toolkit initialization |

Map geometry must be authored with the existing terrain/map tools and prefab workflow. The
prototype should not introduce a parallel tilemap, navigation grid, movement controller or custom
collision system.

`FlowField` currently lives in `Arena/` and sweeps from the player. It is a navigation mechanism,
not Arena policy: move it out of `Arena/` and make its target a position supplied by the caller.
One field per shared goal (for example the player base, for every produced enemy troop) keeps the
cost independent of troop count.

## 1.2 Old-game systems to exclude from the prototype flow

Do not make the card prototype depend on these old-game policies:

- `MCController`, `MCInput`, `PlayerSystem` and direct character movement input;
- hunger, picker/interact loops and the old controllable-character gameplay;
- `ArenaRunner`, `ArenaDirector`, run clock, run buffs and old survivors-like progression;
- old character level, XP, upgrade-tree and inventory/currency progression;
- old story/map gate assumptions and old player spawn ownership;
- old enemy wander/loot behavior when it conflicts with defensive/offensive troop roles.

This policy code is deleted, not left dormant: the old game is not coming back, and dead
controllers and services invite accidental reuse. Before deleting, extract any mechanism the
prototype needs (for example `FlowField`) into a neutral location. Docs that only describe the old
game (`GATE_RUN.md` and similar) go with it, with a dated entry in `DECISIONS.md`
recording the change of direction. New card placement, match state, resources, card hand and map
objectives belong in new prototype-specific code.

## 1.3 Prototype ownership boundary

```text
Existing framework/map/combat mechanisms
        +
New CardBattle prototype policy
        = first playable match
```

The new policy layer owns card definitions, mana/resources, deck/hand rotation, placement rules,
production timers, target priorities, map objectives and win/lose state. The framework owns the
generic question of how terrain is queried, how an entity moves/collides, how damage is delivered,
and how sprites are rendered.

## 2. In scope

- One playable map.
- One player base and one enemy base.
- Three enemy barracks, one behind each bridge; each sends its raiders out over its own bridge.
- Three small enemy mana storages on the shore, each paying out mana at once when destroyed.
- Enemy watchtowers: structures that shoot one hostile at a time within a radius.
- Mana, steel and spirit stone as match resources.
- One generic extraction card usable on all three resource node types.
- Four mana-only troop cards: basic melee, basic ranged, Guardian and Mob.
- A tower card: the player builds a watchtower of their own, anywhere troops may be placed.
- A wall card: a fence placed anywhere troops may be placed; hostile troops attack a wall only when
  nothing else is in sight, unless walls shut off their way entirely, then they break through.
- Deck, four-card hand and card rotation.
- One-mana manual hand cycle.
- Player placement and legal placement validation.
- Enemy defensive troops, melee and ranged, holding the bridge approaches.
  Defenders posted together fight as one group: hit one and the whole group turns on the attacker.
- Enemy offensive troops produced by the barracks, navigating to the player base over the bridges.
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
- Detailed spritesheet production; low-poly 3D placeholders are allowed instead.
- Complex command/micro-control.

If a feature is not required to complete the vertical slice, do not implement it in this pass.

## 3.1 Rendering choice for the prototype

The prototype may use low-poly 3D models for units, buildings and resource nodes when generating
usable 2D spritesheets would slow development. Use a shared stylized/fake-2D material and the
existing camera, fog, darkness and shadow presentation. Do not introduce realistic PBR rendering
or a second camera/render pipeline just for the 3D placeholders.

Unity primitive geometry is explicitly allowed for the first pass: cubes, capsules, cylinders and
simple planes can represent units, buildings, walls, towers and resource nodes. The prototype may
also test a small amount of real 3D lighting on these primitives. Treat this as an isolated visual
experiment with a clear comparison target; do not rewrite the existing lighting framework or add
an expensive lighting stack before the match loop is playable.

## 4. Baseline parameters

All values are prototype defaults and should be centralized in config/data assets rather than
scattered through code.

| System | Default |
| --- | ---: |
| Deck size | up to 8 cards |
| Active hand | 4 cards |
| Mana cap | 10 |
| Starting mana | 2 (to be raised by out-of-match upgrades later) |
| Mana regeneration | 1 every 3 seconds |
| Hand cycle cost | 1 mana (cycle hidden in the current build) |
| Enemy barracks interval | 10 seconds |
| Enemy barracks active troop cap | 5 |
| Basic melee group | 3 units |
| Basic ranged group | 3 units |
| Guardian group | 1 unit |
| Mob group | 5 units |
| Bridges onto the enemy island | 3, all on the player's side |
| Extractor slots per deposit | set per deposit on the map: mana 4, steel 2, spirit stone 2 |

Tune values only after the complete loop works.

## 5. Match resources

- **Mana** regenerates over time, has a cap, and pays the primary card cost. An extractor on a
  mana node raises the regeneration rate while it works; the cap does not change.
- **Steel** is a physical/defensive resource.
- **Spirit stone** is a magic/recovery/utility resource.
- Resource nodes are deposits with room for several extractors (set per deposit) that share the
  deposit's finite amount; more extractors empty it faster. Each deposit is labelled with its type,
  slots in use and amount left.
- The generic extraction card is placed on a free slot of a deposit and extracts over time.
- The prototype may simplify extraction to direct inventory gain; worker logistics are out of scope.

Cards in the first slice are mana-only. Steel and spirit stone exist to validate the resource/map
layer and can be used by the extraction card and enemy storage reward without requiring advanced
multi-resource troop cards yet.

## 6. Card and hand rules

- The prepared deck contains up to 8 card definitions.
- The active hand contains 4 cards.
- Playing a card pays mana, creates its entity, removes the card from the hand and fills its
  slot with a new card from the weighted random draw in `CARD_SYSTEM.md` §2.
- The just-played card has draw weight 0 unless the deck has no other card to draw; cards gain
  weight the longer they stay out of the hand.
- Cycling costs 1 mana, redraws all four cards at random from the deck and resets every draw
  weight; it does not create cards. It is hidden in the current build (`cycleEnabled` in the
  match config) while the hand is evaluated without it.
- A card is paid on successful placement commit, not on selection.
- Invalid placement must be visibly rejected without spending mana.

## 7. First card set

Card definitions are plain config data (cost, stats, group size, tags, prefab); behavior and
targeting are code selected by the definition.

| Card | Role | Group |
| --- | --- | ---: |
| Basic melee | Stable frontline | 3 |
| Basic ranged | Protected ranged damage | 3 |
| Guardian | High-health anchor | 1 |
| Mob | Fast distraction/coverage | 5 |
| Extractor | Extracts the selected node's resource | 1 building |
| Mine | One-shot area damage; optional later hook for node mining | 1 tool |

The first playable deck is built from the cards implemented so far; it grows toward the 8-card
maximum as cards are added.

## 8. Unit behavior

### Player troops

Player troops are offensive by default and use a card-specific target-priority profile. With
nothing in sight they walk to the enemy structure that is the shortest walk away, so the drop point
decides which bridge a card takes. The player controls placement and timing, not constant direct
micro-orders.

### Enemy defensive troops

Stay near the enemy base/assigned structure and attack hostile units entering their guard range.
Return to the guard area after losing their target.

### Enemy offensive troops

Spawn from the enemy barracks and follow the flow field toward the player base; the bridges are the
route because the terrain makes it so. Hostile units or structures that come within range are
attacked on the way. No other planner is built for the prototype.

## 9. Map layout

The prototype is an attack map. The enemy holds one island, ringed by a moat that three bridges
cross, all on the side facing the player and close together. Everything else is open land belonging
to the player.

```text
                             [Enemy Base]
   [Barracks]                 [Barracks]                  [Barracks]
          [Def][Def]                           [Ranged x5]
                [Tower]   [Tower]  [Tower]     [Melee x5]
         [Storage]     [Storage]     [Storage]
   ~~~~~~~~~~ bridge ~~~~~ bridge ~~~~~ bridge ~~~~~~~~~~
               left        middle        right

                 [Steel][Spirit][Player Base][Mana]
```

Each bridge is a different attack:

- Left: one tower and two melee defenders.
- Middle: two towers whose fire crosses on the bridge head, and nothing else: structures to break,
  no troops to fight.
- Right: no structures; a garrison of five melee defenders in front and five ranged behind them.

Three small mana storages sit right on the shore, each worth 5 mana the moment it falls, close enough
for ranged troops on the player's bank to shoot across the water.

Every structure shows its name above it; the barracks also shows its troop count and how close the
next troop is.

- Player side: the player has a single base on the outer land; the mana deposit sits on its right,
  steel and spirit side by side on its left.
- Placement: troops may be placed on any walkable ground outside the moat. The island and the
  bridges are enemy territory and refuse placement; the island is shown while a troop card is picked.

The exact geometry can differ, but the island must stay readable, the bridges must be the only ways
onto it and each bridge must keep its own character.

## 10. Victory and defeat

- Victory: enemy base is destroyed.
- Defeat: player base is destroyed.
- Destroying an enemy mana storage grants its mana directly.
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
