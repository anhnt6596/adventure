# Card system — baseline

> Version 0: a familiar, Clash Royale-style starting point for prototyping. This is a design
> baseline, not a final balance specification. Numbers marked **TUNE** should live in config.

## 1. Match deck

Before a match, the player chooses a deck from the cards they have unlocked.

Baseline values:

- Deck size: up to **8 cards** — **TUNE**.
- No duplicate card in one deck unless a future mode explicitly allows it.
- Each card has a mana/energy cost from 1 to 10.
- The deck must be legal for the selected map or mode.
- Map-specific restrictions may require or forbid tags such as `Builder`, `Escort`, `Fire`,
  `AntiAir` or `Resource`.

The deck is the player's long-term plan. The hand is the real-time constraint.

## 2. Hand and rotation

Baseline values:

- Active hand: **4 cards**.
- The opening hand is drawn at random from the deck.
- Playing a card removes it from the hand, and a new card drawn at random from the deck cards not
  in the hand takes its slot.

### Weighted draw

The draw is random but weighted, so the hand keeps moving through the deck:

- The card that was just played has weight **0**: it cannot come straight back. The only exception
  is a deck with too few cards outside the hand to draw anything else.
- Every card outside the hand gains weight the longer it has gone without appearing. A card that
  has been away for a long time becomes increasingly likely to return.
- Weight growth rate and shape — **TUNE**.

### Manual cycle

The player may spend **1 mana** to replace/cycle the current available hand.

- Cycle cost: 1 mana — **TUNE**.
- The whole hand is redrawn: four new cards are drawn at random from the deck, preferring cards
  that were not in the old hand when the deck has enough of them. Never a card from outside the
  deck.
- A cycle resets every draw weight.
- Cycling cannot be used while the match is paused, during a card placement confirmation, or when
  the hand has no legal replacement.
- The UI must make the cost clear before confirmation.

The cycle is an emergency option, not a free redraw. Its purpose is to turn a bad hand into a
meaningful decision under pressure.

## 3. Mana / energy

Baseline values:

- Maximum mana: **10** — **TUNE**.
- Mana regenerates continuously during the match.
- Playing a card subtracts its cost immediately.
- Cycling subtracts the cycle cost immediately.
- Mana cannot be spent below zero.
- Map interactions may grant, drain or block mana only when the map explicitly supports that rule.

The default economy should create three decisions:

1. spend now to stop an immediate threat;
2. save for a more expensive answer;
3. cycle a bad hand and accept the lost mana.

## 4. Card anatomy

Every card should define:

- `CardId` and display name;
- rarity/progression tier;
- mana cost;
- card category and gameplay tags;
- placement rules and valid map targets;
- deployment time and spawn behavior;
- lifetime: persistent, timed, charge-based or objective-bound;
- health/durability, if applicable;
- behavior/targeting rules;
- map interactions;
- upgradeable stats;
- unlock source and upgrade cost.

A card definition is plain config data: numbers, tags, costs and a prefab reference. Behaviors,
targeting rules and map interactions are code; the definition selects and parameterizes them, it
does not script them.

### Card categories

- **Actor** — a unit that moves, fights, gathers or performs a task.
- **Building** — a persistent structure such as a defense, storage, extractor or bridge anchor.
- **Tool** — a temporary object such as a trap, wall, bridge or decoy.
- **World effect** — an area or event such as fire, storm, darkness, flood or freeze.
- **Command** — a temporary instruction or buff applied to existing actors.

Cards should be valuable for solving map problems, not only for dealing damage. A resource card,
for example, may be weak in combat but decisive on a map where the player must out-produce the
enemy before its plan completes.

## 5. Deployment rules

- The player selects a card, then sees its legal placement area.
- Illegal locations are visibly rejected before the card is committed.
- Mana is paid on commit, not on selection.
- After deployment, the card becomes a world entity and is no longer directly controlled unless
  its definition explicitly supports commands.
- The entity continues its task until destroyed, depleted, completed or expired.
- A deployed entity can interact with terrain, resource nodes, enemy stores, objectives and other
  entities according to its tags and behavior.

## 6. Starter troop set

The first playable card pool should contain four mana-only troop cards. They teach the basic
combat roles without requiring the player to learn the multi-resource economy at the same time.

### Basic melee troop

- Group size: 2–3 units — **TUNE**.
- Balanced health, damage and movement speed.
- General-purpose frontline unit.
- Can hold a position, escort an objective, fight enemies or defend an extractor.
- Weakness: vulnerable to area damage and more specialized units.

### Basic ranged troop

- Group size: 2–3 units — **TUNE**.
- Long attack range, but lower health and lower per-unit durability than the melee troop.
- Should prefer attacking from behind a frontline, terrain or structure.
- Strong when the player solves placement and line-of-sight correctly.
- Weakness: fragile when exposed or surrounded.

### Guardian

- Group size: 1 unit.
- High health and strong ability to hold enemy attention.
- Higher mana cost than the basic melee and ranged troops.
- Slower movement and moderate damage so it does not become both the best tank and best damage
  dealer.
- Primary roles: protect a character or structure, anchor a frontline, and buy time for an
  objective.

### Mob

- Group size: approximately 4–5 units — **TUNE**.
- High movement speed, low health and low damage per unit.
- Creates pressure through numbers, coverage and distraction rather than individual strength.
- Useful for scouting, triggering traps, distracting enemies, contesting locations and creating
  openings for slower troops.
- Very vulnerable to area damage, fire and other map effects.

The four cards form a readable baseline:

```text
basic melee  = stable frontline
ranged       = protected damage
guardian     = anchor and protection
mob          = speed, coverage and distraction
```

All four are mana-only starter cards. Future cards may occupy similar roles with higher costs and
better quality, but they must add a meaningful trade-off or capability instead of making the
starter cards obsolete. For example, an advanced ranged card may cost more and require spirit
stone while gaining better range, but it could be slower, more fragile or less useful on a map
with poor line of sight.

Card upgrades should improve the units' stats in small increments. Increasing group size should
be rare and carefully capped, especially for the Mob, because increasing both unit count and unit
stats compounds its power quickly.

## 7. Unit behavior and target priority

Enemy troops are divided into two broad behavior families:

### Defensive troops

- Spawn and remain around the enemy barracks or assigned defensive structure.
- Attack hostile units that enter their detection/attack range.
- Protect the structure, resource or area they are assigned to defend.
- Do not leave their defensive zone indefinitely; they may return when the threat retreats.

Defensive troops make an enemy structure valuable even before it is destroyed: the player must
break through a defended position instead of only waiting for a production building to run out.

### Offensive troops

- Spawn from an enemy barracks and leave it to attack a target according to their own behavior
  profile.
- Follow a route, objective or target-selection algorithm defined by the map and troop type.
- Can attack the player's main base, an extractor, a resource site, a structure or deployed troops
  depending on their priority profile.
- Their exact target algorithm is a future tuning task, but it must be visible enough for the
  player to predict and manipulate.

Player troops are offensive by default. Every player troop card has a target-priority profile that
defines what it seeks when several valid targets are nearby. The player controls the tactical
outcome primarily through card choice, placement, terrain and timing rather than direct unit
micro-management.

Example priority profiles:

```text
basic melee = nearest hostile unit, then nearby structure
ranged      = high-value hostile target within range
guardian    = threat near the protected objective
mob         = exposed resource site, structure or isolated unit
```

These are starting examples, not final algorithms. A future command card may temporarily alter a
unit's priority, but the default behavior must remain useful without constant manual orders.

## 8. Champion card

Each deck may contain **one Champion card**.

- The Champion is shown face-up from the beginning of the match.
- It sits in a dedicated Champion slot and does not enter the normal hand rotation.
- It can be deployed only once per match.
- After deployment, the Champion card is consumed and cannot be cycled or redeployed.
- If the Champion is defeated, it is gone for the rest of the match unless a future map rule
  explicitly provides a revival mechanic.
- A Champion can be any card category, not only a troop.
- The Champion should create a distinctive swing, role or map interaction rather than simply
  having higher statistics than every normal card.

Possible Champion forms include:

- a super-unit with a unique behavior;
- an instant mana grant;
- a temporary high-damage bomb or world effect;
- a powerful extractor or economy tool;
- a defensive tower;
- a wall or terrain-control card;
- another one-use card that changes the current map problem.

The visible, one-use design creates a deliberate long-term decision:

```text
deploy early for tempo and map control
or save the Champion for the map's critical phase
```

Champions may have a high mana cost and may later require a secondary resource, but their main
identity should come from a unique ability, behavior or interaction. Examples include protecting
nearby troops, accelerating extraction, opening a blocked route, or converting a dangerous map
state into an opportunity.

Champion upgrades can use the same collection and duplicate system as other cards. Upgrades should
improve reliability in small steps; they should not remove the one-use limit or make the Champion
the only sensible card in every deck.

Because Champions can be instant effects as well as deployed entities, their cost and timing must
be balanced against certainty. A mana burst or bomb cannot be allowed to provide both immediate
tempo and permanent economy without a meaningful trade-off.

## 8b. Admiral card

Every deck holds exactly **one Admiral card**, in its own slot. The Admiral is the dog sitting on the ship's throne.

- Mandatory: a deck without an Admiral is not legal. A new player owns the default Admiral from the start and it
  is already in the deck.
- Each Admiral has exactly **one skill**, its only effect in battle.
- In battle the Admiral is face-up from the start in its own slot, outside the hand rotation. It never cycles.
- The skill costs **0 meat** and is reusable: only its cooldown limits it.
- More Admirals come later, each with a different skill. Swapping the Admiral swaps the skill.
- Later a deck may hold up to **3 Admirals** at once, each skill in its own slot. Today it is one.
- Planned: beating the Beggar Chief cat boss (the Kiều Phong-styled wuxia boss, not built yet) gives the Beggar
  Chief **dog** Admiral, skill **Chưởng Rồng** (Dragon Palm): the boss's move turned around, a dragon blast down the
  main road from the ship toward the cats, damage plus knockback. In-game names stay our own (no Kim Dung names).
- **Default Admiral: Cannon.** The skill is exactly what the artillery card does today: tap a spot and a cannonball
  lands there. Only the cost differs: none, cooldown only.

The Cannon Admiral takes the artillery card's place as a starting card, and the first match teaches its skill. The
artillery card stays in the game as a normal card from chests.

Built (temporary UI): the deck's admiral slot sits above the deck grid; in battle the admiral is the first card of
the hand bar.

## 9. Defensive structures and walls

Defensive towers and walls are valid card categories and can be normal cards or Champions.

### Defensive towers

- Remain at the placement location and attack according to their target-priority profile.
- Protect a route, resource site, objective or base.
- Have durability and may be destroyed or disabled.
- Their value comes from controlling space over time, not only from immediate damage.

### Walls

- Primarily change navigation and redirect enemy movement.
- An enemy does not automatically target a wall when another valid route exists.
- If a wall completely blocks all available routes toward the enemy's current objective, the enemy
  may select the wall as a structure that must be destroyed.
- The wall's usefulness therefore depends on placement, route geometry and the enemy's navigation
  rules.
- Walls should not become permanent hard locks unless the map explicitly intends to create one.

This makes a wall a routing tool rather than a simple damage sponge: it can buy time, force a
longer route, separate enemy groups or redirect an offensive unit toward a different objective.

## 10. Card progression

Card progression improves a card without making an unlocked card unusable at base level.

Baseline model:

- A card has a collection level and a combat level.
- Duplicate copies fill the card's upgrade progress.
- When the progress requirement is met, the player spends a separate upgrade currency to level it
  up.
- Upgrades affect a small, explicit stat set. The card's identity and core behavior do not change
  by default.
- A level cap is controlled by the player's account/progression tier — **TUNE**.

For this game, upgrades should also be allowed to improve utility in carefully bounded ways:

- more durability or lifetime;
- faster deployment or extraction;
- larger effect radius;
- additional charges;
- better task efficiency.

Avoid upgrades that make a card solve an entirely different puzzle. New behavior belongs in a new
card or a deliberate evolution choice.

## 11. Unlock progression

Cards are unlocked through a collection progression rather than being available immediately.

Baseline sources:

- account/map progression unlocks new card pools;
- reward caches grant cards from the currently eligible pools;
- milestone rewards guarantee selected cards or card choices;
- optional crafting/exchange can target a card after the player has seen its source pool.

Unlock rules must respect the map experience:

- a card needed to understand a map's solution should be guaranteed before or during that map;
- optional cards can create alternate solutions;
- a map must remain completable without requiring a low-probability random drop;
- the first version should avoid cards that are strictly mandatory upgrades.

## 12. Reward caches / gacha baseline

The reward system can use random caches for collection excitement, but it must be bounded and
transparent.

Each cache defines:

- eligible card pool;
- rarity bands;
- number of reward rolls;
- duplicate conversion rule;
- pity/guarantee threshold;
- whether the player can choose from a small selection;
- earn source and opening time.

Required rules for the prototype:

- Show the reward pool and odds before opening a paid or premium cache.
- Every cache contributes useful progress: card copies, upgrade currency or a choice token.
- Add a guarantee after a bounded number of rolls without a high-rarity result.
- Do not gate a map's required solution behind an unbounded random roll.
- Keep paid acquisition separate from the core prototype until the match and progression loops are
  fun without it.

Recommended first implementation is not a store. Use earnable caches from completed maps and a
simple deterministic reward table, then add randomization only after the collection loop is
validated.

## 13. Match rewards

After a match, the player receives rewards based on completion and optional performance goals.

- Completing the main objective gives the reliable base reward.
- Optional goals give bonus currency, card copies or cosmetic rewards.
- Failure gives a smaller consolation reward, unless the player abandoned the match.
- Repeating the same map should not be the only efficient way to obtain one specific card.
- Rewards may unlock new cards, fill duplicate progress or pay upgrade costs.

## 14. Open tuning parameters

- deck size;
- hand size;
- draw weight growth for cards out of the hand;
- mana cap and regeneration rate;
- cycle cost and cycle cooldown, if any;
- card cost distribution;
- duplicate requirements per level;
- upgrade currency amounts;
- card pool by map/progression tier;
- reward cache size, rarity odds and guarantee threshold;
- whether map-specific card restrictions are needed.

The first playable slice should use a small fixed collection and deterministic rewards. Random
unlocking is a progression layer to validate after the real-time map puzzle is fun.
