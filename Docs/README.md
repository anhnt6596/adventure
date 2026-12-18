# Docs

Notes for the Adventure project. Kept short on purpose — a doc is worth writing when it
records something the code can't say by itself: a decision, a trade-off, a rule.

| Doc | What's in it |
| --- | --- |
| [DESIGN.md](DESIGN.md) | The game: world, maps, progression |
| [ARCHITECTURE.md](ARCHITECTURE.md) | Boot flow, DI scopes, modules, conventions |
| [DECISIONS.md](DECISIONS.md) | Dated log of why things are the way they are |
| [GATE_RUN.md](GATE_RUN.md) | Survivors-like gate mode — the new direction (design, not built) |
| [NEW_GAME_PLAN.md](NEW_GAME_PLAN.md) | Plan for a completely new game using selected technical and art foundations |
| [CARD_SYSTEM.md](CARD_SYSTEM.md) | Baseline card, deck, unlock and reward system |
| [PROGRESSION.md](PROGRESSION.md) | Card upgrades: level, rank stars, colors and items, built vs planned |
| [RENDER.md](RENDER.md) | 3D render for combat and lobby: toon shader, real shadows, fog, day/night, weather, water |
| [MAPS.md](MAPS.md) | Demo map progression and map design rules |
| [PROTOTYPE_SPEC.md](PROTOTYPE_SPEC.md) | Implementation contract for the first playable vertical slice |
| [PROTOTYPE_TASKS.md](PROTOTYPE_TASKS.md) | Ordered coding tasks and acceptance criteria |
| [ART_PROTOTYPE.md](ART_PROTOTYPE.md) | Fast placeholder-art rules for the prototype |
| [CARD_BATTLE_DESIGN_V2.md](CARD_BATTLE_DESIGN_V2.md) | Card battle V2 direction: mana, Setup/Passive/Action deck, island-ship, and why |

Code-local docs live next to the code they describe:
- `Assets/_Project/Script/Config/CONFIG.md` — config/ScriptableObject system

## Project shape

```
Assets/
  Framework/          reusable, sealed behind asmdefs — no game deps
    Core/             event bus, save, scene service, DI injector
    Core.UI/          UI Toolkit system: registry, popups, sheets, FX
    Sprite3D/         billboards, view dirs, darkness veil + light buffer
    GridBuild/        grid, placement math, polygon zones
  _Project/           the game itself (Assembly-CSharp)
    Script/ UI/ Art/ Prefabs/ Scenes/ Settings/
```

**Rule of thumb:** `Framework/` = mechanism (any game could use it as-is).
`_Project/` = policy (this game's decisions). When unsure, start in `_Project/`
and promote later — demoting out of a framework is harder than promoting into one.
