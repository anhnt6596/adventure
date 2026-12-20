# New game plan

> Working document for a completely new game. The current project is only a source of reusable
> technical foundations and art technique; the new game's design, identity, content and player
> experience start from zero.

## 1. Direction

### One-sentence pitch

_To be decided._

### Player fantasy

_What the player should feel they are doing, and why they return for one more run/session._

### Design pillars

1. _To be decided._
2. _To be decided._
3. _To be decided._

## 2. Technical and art foundations

### Technical foundations to evaluate

- [ ] Project boot flow and dependency-injection setup
- [ ] Scene and map lifecycle
- [ ] Save system
- [ ] Config and registry patterns
- [ ] UI framework and common presentation patterns
- [ ] Grid, placement and map utilities
- [ ] Other: _to be decided_

These are implementation candidates, not inherited game-design decisions. Every reused system
needs a quick check for hidden assumptions tied to the current project before it moves into the
new game's scope.

### Art technique candidates

- [ ] 2D sprites rendered in a 3D world
- [ ] Billboard/view-direction handling
- [ ] Top-down-ish orbit camera
- [ ] Fake lighting: light buffer plus darkness veil
- [ ] Hand-drawn, low-cost environment production workflow
- [ ] Other: _to be decided_

The technique is reusable; the new game's palette, shapes, character language and environment
rules must be defined as an entirely new art direction.

## 3. New game definition

### New core loop

```text
prepare a deck -> enter a live map -> read the objective and threat
    -> deploy the available card at the right place and time
    -> gather/deny resources while the enemy plan advances
    -> complete the map objective before its defeat condition is reached
```

The loop is intentionally shaped by the map objective: the same card system should support
different problems instead of reducing every map to destroying all enemies.

### Card system

The player prepares a deck before entering a map, in the same broad format as a Clash Royale-style
card battler. The deck is the player's planned toolkit; the active hand is the short-term problem
that must be solved in real time.

- The player enters with a prepared deck.
- Only the currently available cards can be deployed.
- Cards rotate into the available list randomly as cards are played or cycled. The draw is
  weighted: a card just played cannot come straight back, and a card that has been away for long
  grows more likely to appear (see `CARD_SYSTEM.md` §2).
- The player may spend **1 mana to cycle the available list**, trading immediate power for a
  better answer to the current situation.
- Mana is a time-sensitive resource used to deploy cards and interact with the map's economy.
- Once deployed, a card creates an actor, building or effect that performs its role in the world.
  It remains until destroyed, depleted, completed, or its duration ends.

The exact deck size, hand size and mana cap remain to be tuned. The important
rule is that deck preparation is strategic, while the random active hand creates real-time
constraints during the match.

### Map economy and interactables

Maps contain more than enemies and a final target. Mines, resource nodes, enemy stockpiles,
buildings and other interactables create local problems and opportunities.

- Mines and resource nodes can be exploited with the appropriate cards.
- Enemy stockpiles and supply structures can be attacked to deny the enemy or create an advantage.
- Resource sites may become tactical objectives worth defending, capturing or abandoning.
- A card can be valuable because of what it does to the map economy, not only because of its
  combat statistics.

This gives the player a second layer of decisions: spend mana to solve the immediate threat, or
invest it in a resource position that makes the rest of the match easier.

### Map-specific objectives and defeat conditions

There is no single universal win condition. Each map defines the enemy's plan, the player's goal
and the ways that plan can cause failure. The player must understand the map and build/play the
deck accordingly.

Possible map objectives include:

- protect a building, base or resource site;
- protect a character, convoy or group of civilians;
- destroy an enemy building or installation;
- destroy a target before the enemy completes a process;
- stop a ritual, construction project or reinforcement sequence;
- capture or hold important locations;
- gather enough resources before the enemy reaches its victory state;
- survive a changing map until an escape or extraction condition becomes available.

Possible defeat conditions include:

- a protected building, character or convoy is destroyed;
- the enemy completes its plan, ritual or construction;
- a required location is lost for too long;
- the threat reaches a map-specific critical state;
- the player runs out of time before completing the objective.

Each map should communicate its objective and defeat state clearly. Losing all deployed units is
not automatically a defeat unless that is the specific rule of the map.

### Session structure

- Session length: _to be decided_
- What persists between sessions: _to be decided_
- Failure/death consequence: the map-specific defeat condition is reached
- End condition: the map-specific objective is completed, or its enemy victory state is reached

### Progression

- Player power: _to be decided_
- Unlocks: _to be decided_
- Content progression: _to be decided_
- Economy/currency: _to be decided_

## 4. Prototype scope

The first prototype should prove the fun, not represent the whole game.

### Must prove

- [ ] The main player action feels good with placeholder content
- [ ] The risk/reward decision is understandable
- [ ] One short progression loop is playable end-to-end
- [ ] The reused camera, rendering and lighting technique supports the new game

### Explicitly out of scope

- Full content catalogue
- Final narrative
- Complete economy and meta progression
- Art polish before the core loop is validated

## 5. Open questions

- What is the new game's one-sentence pitch?
- Which technical foundations from the current project are worth carrying over?
- Which art constraints are intentional strengths rather than inherited limitations?
- What is the smallest playable slice that can validate the new direction?
- What must be made reusable in `Framework/`, and what belongs only in `_Project/`?

## 6. Working rules

- Keep new-game decisions in this document until they are stable enough to become a dated entry
  in `DECISIONS.md`.
- Treat the current game's gameplay rules as reference material only; do not inherit them by
  accident.
- Keep the first milestone small enough to test with one map, one player action and one complete
  progression beat.
