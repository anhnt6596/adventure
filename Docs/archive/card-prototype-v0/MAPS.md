# Maps — demo progression

> The first five maps are a controlled introduction to the real-time map puzzle. They add one
> system at a time before introducing meaningful loss pressure.

## Progression

```text
Map 1: direct deployment and combat
  -> Map 2: production and troop capacity
  -> Map 3: enemy production, resources and a real defeat condition
  -> Maps 4–5: more complex combinations and enemy composition
```

## Map 1 — Main base

### Setup

- One player main base.
- Enemy troops are placed around or near the enemy main base.
- No production building or resource economy is required yet.

### Goal

Deploy troops, fight through the defenders and destroy the enemy main base.

### Defeat

There is intentionally no meaningful defeat condition in this first tutorial. The player can keep
deploying troops, so the map functions as a safe combat sandbox.

### Teaches

- selecting cards;
- placing units on the map;
- unit movement and combat;
- basic frontline/ranged/swarm roles;
- attacking a structure.

## Map 2 — Barracks

### Setup

- Enemy main base.
- Enemy barracks.
- The barracks produces one troop every 10 seconds.
- The barracks has a maximum troop capacity of 5.

### Goal

Use deployed troops to break through the defenders, reach the barracks and/or main base, and
destroy the enemy base.

### Defeat

There is still no meaningful defeat condition in this tutorial. The enemy production is limited,
so the player can recover through repeated deployment.

### Teaches

- production cadence;
- the effect of leaving an enemy building alive;
- prioritizing a production structure versus attacking the main base;
- the value of sustained deployment over one large attack.

## Map 3 — Supply road

### Setup

- Enemy main base.
- Enemy barracks that produces one troop every 10 seconds, up to 5 active troops.
- Enemy resource storage.
- A single road from the enemy barracks toward the player's main base. The road is terrain shape,
  not a scripted route: produced troops walk toward the player's base by navigation, and the road
  is simply the only way there.
- Mana, steel and spirit stone nodes near the player's start, so the economy can be taught safely.

### Resource rule

Destroying the enemy storage adds its stored resource directly to the player's available resource.
This teaches the player that enemy economy is also a map objective.

### Goal

Break through the road defense, destroy or raid the enemy economy, and destroy the enemy main base
before the advancing troops overwhelm the player.

### Defeat

The player's main base is destroyed.

This is the first map with a real loss state. The player can no longer solve every problem by
continuing to deploy troops indefinitely; they must manage both the enemy road and the attack on
the enemy base.

## Map 4 — Reinforced supply road

Map 4 keeps the Map 3 structure but adds one or more complications:

- additional enemy troop types;
- a stronger or better-positioned barracks;
- a more valuable but more exposed enemy storage;
- a second route, shortcut or blocking structure;
- a resource node that changes the best attack timing.

The map should introduce only one major new complication at first. Its purpose is to test whether
the player can make a priority decision while the enemy road remains active.

## Map 5 — Combined pressure

Map 5 combines the previous systems into a more complete first challenge:

- multiple enemy troop roles;
- more than one production or storage structure;
- a meaningful resource choice;
- terrain or a route split that makes placement important;
- a clearer need to use different card roles together.

The map should still have one readable primary objective: destroy the enemy base before the enemy
plan destroys the player's base or reaches its critical state.

## Rules for the first five maps

- Map 1 and Map 2 are intentionally safe tutorials, not representative difficulty.
- Map 3 is the first map that validates the core lose/win loop.
- Every new map should add one major system or decision before combining several systems.
- A wider map must create simultaneous decisions, not empty travel time.
- The enemy's production, route and victory pressure must be visible and understandable.
- Later maps may become harder through new interactions and priorities, not only larger health and
  damage numbers.

## Campaign resource access

Resource access should become more contested as the campaign progresses. The campaign number is a
tuning target, not a hard rule; the important progression is the shift from learning the economy to
earning safe access to it.

### Early maps

- Resource sites are close to the player's starting area.
- The player can build extraction with little or no enemy interference.
- The main challenge is learning resource costs, extractor behavior and card timing.
- Resource abundance is intentionally generous so the player can experiment.

### Mid-campaign maps

- Some resource sites are farther from the starting area.
- Enemy patrols, routes or production buildings make long-term extraction less safe.
- The player must decide whether to protect a mine, use a fast low-yield extractor, or attack the
  nearby threat first.

### Late maps

- Valuable mines are deep in enemy territory or positioned near enemy barracks and defenses.
- Enemy structures create a deployment/build exclusion radius. Troops and extraction buildings
  cannot be placed too close to an active enemy structure.
- The player must destroy, disable or push back the enemy structure before establishing a safe
  long-term extraction position.
- A mine can be technically reachable but strategically unsafe, making the choice of when to take
  it part of the puzzle.

The exclusion rule makes map control meaningful: destroying an enemy building does not only remove
its combat function, it also opens space in which the player can deploy and build. Exceptions such
as long-range effects or special airdrop cards can be introduced later, but should be explicit
and expensive.
