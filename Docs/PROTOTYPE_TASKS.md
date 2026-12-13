# Prototype tasks

> Implement in order. Keep each task small and playable. Do not start later systems until the
> current acceptance criteria pass.

## 1. Project boot and test scene

- Create one prototype scene using the existing project boot flow.
- Add the current camera and a visible test ground.

Done when: the scene opens and the player can see a stable 3D playfield.

## 2. Match state and resources

- Add match state: Preparing, Playing, Won, Lost.
- Add mana cap/regeneration.
- Add steel and spirit stone counters.

Done when: resources update visibly and the match can transition to an end state.

## 3. Card data and deck

- Create data-driven card definitions.
- Create an 8-card deck.
- Create a four-card hand and next-card preview.

Done when: the UI shows the current hand from data, not hardcoded button behavior.

## 4. Card rotation and cycle

- Play a card from the hand.
- Pay mana only after valid placement.
- Draw the next card and return the played card to the cycle.
- Add the one-mana cycle action.

Done when: the hand cycle is deterministic and does not duplicate or lose cards.

## 5. Placement

- Show legal placement areas.
- Reject invalid placement without spending mana.
- Spawn a placeholder entity on commit.

Done when: cards cannot be placed in invalid locations and placement feels readable.

## 6. Units and combat

- Implement movement, range, attack interval, damage and death.
- Implement the four starter troop profiles.
- Add basic target-priority selection.

Done when: each troop role is visibly different and can destroy the enemy base.

## 7. Enemy production

- Add enemy barracks timer.
- Spawn an offensive troop every 10 seconds.
- Cap active produced troops at 5.
- Send produced troops along the authored road.
- Add defensive troops near the enemy base.

Done when: waiting creates increasing enemy pressure.

## 8. Resource extraction

- Add three resource node types with finite stock.
- Implement the generic extractor card.
- Add extraction duration and completion.

Done when: a player can choose a node, deploy the extractor and see its resource enter the match
inventory.

## 9. Enemy storage and objectives

- Add enemy storage with a stored resource value.
- Reward the player when it is destroyed.
- Add enemy/player base health and clear victory/defeat UI.

Done when: the Map 3 loop can be won by attacking and lost by waiting too long.

## 10. Minimal UI and feedback

- Hand, next card, mana, secondary resources and base health.
- Placement preview.
- Barracks production timer.
- Clear hit/death/spawn feedback using placeholder effects.

Done when: a player can understand the match without reading the console.

## 11. Debug pass

- Restart.
- Add mana/resources.
- Force spawn.
- Show ranges, targets, road and node stock.
- Force win/lose.

Done when: every major system can be tested in seconds.

## 12. Stop condition

Stop implementation when the vertical slice is playable, understandable and repeatable. Do not
continue into gacha, Champion, multi-map content or polish in this pass.
