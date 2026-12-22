---
name: work-at-system-level
description: Mandatory for every session, before anything new or changed enters the game's code (Assets/**/*.cs) - a feature, a function, a class, a setting, a bug fix, saved data, UI, text, content, an effect, a cheat. Use when the user asks to add or change how the game behaves ("thêm cài đặt", "thêm tính năng", "sửa lỗi", "lưu lại", "làm ở mức hệ thống"). Study the code that is there, reuse it (call it, else add a parameter, else a method beside it, pooled where it repeats) and put the change in the game's own system; no one-off static class, no loose PlayerPrefs, no patch for a single case.
---

# Work at the system level

The user has asked for this again and again. A change that works but stands outside the game's systems is not done:
it will be thrown away and written again.

It holds for **anything new that enters the game**: a feature, a class, a single helper function, an effect, a sound, a
number, a model's behaviour, a screen. Before each new function too: is there one that does this already?

## Before writing code

Study the code that is there first, then choose the first of these that fits:

1. **Name the job, not the case.** "The camera follows the palm or not" is a *setting*. "This skill was cast once" is
   the player's *progress*. "Bang chủ's skill" is *an admiral's skill*, and there are others.
2. **Find who does that job already.** Search for the mechanism (several words for it) and the nearest sibling
   feature; read how it works and who calls it. The table below is where to start; the code is the truth.
3. **It fits as it is:** call it.
4. **It nearly fits:** add a parameter whose default keeps every present caller exactly as it was.
5. **It is too different for a parameter** (the parameter would switch between two behaviours): add a method beside
   the old one in the same system, sharing the inner part. The old callers must not change.
6. **There is no system for it**, and there will be more of the kind: make the small system now, a plain class with one
   job, in the right scope (Docs/tech/ARCHITECTURE.md, "DI scopes"). Not for a true one-off, and with nothing in it
   that nobody asked for.
7. **Things of the same kind left lying around** (another loose setting beside yours) move into it in the same pass when
   their behaviour stays the same. If it would change, tell the user.

### Example: "add a smoke bomb effect"

Not: a new class that makes its own objects. Ask, in this order:

- **What spawns effects now?** `Spray` throws bits that fly, fall or rise and shrink away; `SpawnSmoke`, `HitSpark` and
  others are recipes on top of it. `SmokeBomb` hides and shows a figure in smoke.
- **Can one be used as it is?** A puff where something appears is `SpawnSmoke.At(at, scale)`: call it, done.
- **Does it only lack a number?** Another colour or amount: a parameter with today's value as its default.
- **Is it really another thing?** A cloud that stays: a new method or recipe on `Spray`, the old ones untouched.
- **Is it pooled?** An effect that goes off often must not create and destroy objects each time. If the system pools,
  go through the pool (`Spray` does: use it and get pooling for nothing). If it does not, pooling belongs inside the system, where every caller gains, never in your one
  effect.
- **Who else calls what I changed?** List the callers and check that each still behaves the same.

The same questions hold for everything else. Damage in an area was once written out four times in four files, each
new skill copying the last; it is `Harm.Area` now.

## Bad code you come across

While working, you will meet code that is patched, copied, or in the wrong layer (rules inside a view, content written
into code, saving outside the save system), your own or another session's:

This is about order too: files of several kinds in one folder, names that follow no rule, a script nobody calls. The
user expects you to see it and put it right yourself, not to be told.

- **Easy to fix** (you see all its callers, and the game behaves the same after): fix it now, in the same pass, and name
  it in the report. No need to ask.
- **Complex** (it changes behaviour, touches many files or saved data, or another session is working in it): do not
  start, and do not stay silent. Tell the user what is wrong, where, what it costs the game, and how you would fix it.

## Where things go

| The job | Its system |
|---|---|
| Keep anything after the game closes | `SaveService` with an `ISavable`. Never `PlayerPrefs` |
| A player's setting | a property of `SettingsService`, with its default |
| Progress: owned, won, seen, done once | `CardCollection` (once-only things: `MarkTutorial` / `TutorialDone`) |
| Numbers and content: cards, troops, levels, prizes | `CardBattleConfig` and its asset, never a constant for one card |
| A new creature | an entry in the config's `troops` (`TroopDef`: id, look, numbers), sent out by its id (a wave's `troops`), never another field per kind |
| Where a troop will be in a moment | `Troop.PositionIn(seconds)` |
| A card's or skill's behaviour | its `CardKind` and `BattleWorld`, the same way in as its siblings |
| One system telling another | an event or a hook the owner sets (`BattleWorld.Gear`), not a static reached from anywhere |
| Which island a level is fought on | `LevelDef.island`, an island's name in the island kit (`CatIslandKit.Preset`) |
| Stopping a troop in ice | `Troop.Freeze(seconds, extraDamage)`; the look is `BlockFigure.Frozen` and `IceCrust` |
| A skill's own camera shot | `SkillShot` |
| Damage to one target, or to all in an area | `Harm.Deal`, `Harm.Area` |
| A burst, smoke, sparks | `Spray` and the recipes on it (`SpawnSmoke`, `HitSpark`), `BossFx`; an admiral's skill shares `SkillFx` |
| A new asset file, or loading one | its kind's folder and name; `AssetService`, `ModelKey`: Docs/tech/ARCHITECTURE.md, "Assets: folders and names" |
| Text the player reads | `Core.UI.L` and `Script/Editor/Dialogue.csv`, both languages |
| Buttons, panels, popups | `Kit` and the UI system, their existing styles |
| A button on screen for the Unity editor only | `EditorUi`, inside `#if UNITY_EDITOR`: crude on purpose, never `Kit` |
| Testing it | the feature's window under DogvsCat/Cheats |

When a system is added, or one here changes, change this table in the same pass.

## Signs you are doing it wrong

- `PlayerPrefs`, or a new `static class` that holds state.
- An `if` on one card's, level's or character's id inside shared code.
- A second copy of something a sibling feature already does.
- A changed default, or a changed old method, that other callers feel.
- `new GameObject` and `Destroy` for something that happens again and again.
- "Saved to disk" that DogvsCat/Save/Clear does not clear.
- The same bug can still happen to the sibling after your fix.
- You are about to write "tạm thời" or "sau này chuyển sang".

## Before reporting

Answer these to yourself; fix what fails before you report:

- Which system owns this now? If the answer is "its own file", why is that right?
- What did you reuse, and what did you look for and not find?
- Would the next one of its kind need one line, or another copy?
- Does clearing the save reset it? Does the sibling feature still work?
- If you did take a shortcut, say so in the report, first. Never leave it for the user to find.
