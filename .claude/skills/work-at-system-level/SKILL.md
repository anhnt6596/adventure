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

### Before opening, closing or stacking anything on a screen

Every page and popup lies on `UISystem`'s one stack, and the lobby (`HomeView`) is only what is under it all. From that
the rest follows, so none of it is ever written again:

- **Back** closes the topmost. No history, no "return to": the page under it is still there, as it was left.
- **Kept**: `Show<T>()` builds a page once. No cache of your own, no rebuilding on opening.
- **Changing pages changes the content only**: header, resources and menu are one object, handed to the page in front.
- **One look**: a window is `Kit.Popup(title, body, close)`, which brings its frame, title, red X, dimmer and opening. A window
  never draws a frame of its own, nor a "Close" button at its foot. A style of the shared header or frame is set once, in
  `Kit.uss`, never again for one kind of page.
- A new page is a `FullPage` with its own UXML and its line in `UI Registry.asset`, never a part of the lobby shown and
  hidden. One that is not on the stack yet is moved onto it; do not write around it.

`.claude/hooks/ui-check.js` looks for this at the end of each turn; by hand: `node .claude/hooks/ui-check.js --all`.
A new rule of the UI system gets its line there too.

### Before drawing anything on a screen

Open the demo of that screen (`Docs/ui-mockups/`) and its section in `Docs/design/UI_DESIGN.md`, and look for the shared
piece that draws the same thing on another screen. The chest and the daily gifts each once drew rewards their own way
while `RewardSlot`, made from the demo, was already on the results screen. When you correct one screen, check every other
that shows the same kind of thing in the same pass.

### Before a part of the UI appears, goes or changes its words

The user has had to say this many times: **changing what is in the UI must never move or resize it**
(UI_DESIGN, "Fixed frames"). For each part you touch:

- List its states (none owned, some, all in, ready, maximum; both languages; the longest number) and look at them side by side.
  Every neighbour must stand on the same pixel in all of them.
- What comes and goes has its place kept (a parent of fixed height), or takes the place of what it replaces. Never `display` on
  and off in a column whose other parts would shift.
- A button takes a `Kit.Size`, and nothing else sets its height or letters. None fits: ask whether the Kit lacks a size, and add it there.
- Words fit the frame (`-unity-text-auto-size: best-fit`), never the frame the words.
- Whatever can be tapped answers the finger: `Kit.Button`, or `Kit.Tap` for a slot or picture. What closes or redraws itself goes through `Kit.After`.

`.claude/hooks/ui-check.js` stops a new button size in a screen's style sheet and a bare `ClickEvent`.

## Bad code you come across

While working, you will meet code that is patched, copied, or in the wrong layer (rules inside a view, content written
into code, saving outside the save system), your own or another session's:

This is about order too: files of several kinds in one folder, names that follow no rule, a script nobody calls. The
user expects you to see it and put it right yourself, not to be told.

- **Easy to fix** (you see all its callers, and the game behaves the same after): fix it now, in the same pass, and name
  it in the report. No need to ask.
- **Complex** (it changes behaviour, touches many files or saved data, or another session is working in it): do not
  start, and do not stay silent. Tell the user what is wrong, where, what it costs the game, and how you would fix it.

## Fixing a bug: ask why the code is there at all

Before changing the line that went wrong, ask why it has to exist. "It found the wrong light" is not the question; "why
does it go looking for a light?" is. A condition added to a search, or two copies of a bad idea merged into one, is still
a patch. Remove the cause:

- **What every scene needs is in the scene or the prefab** and assigned there (the sun: Sun Source). Never found at run
  time, and never made when it is not found.
- **Who owns a thing hands it over.** The ship knows who sits on it (`DogShip.Officer`), the match knows its camera
  (`CardBattleMatch.View`). Do not search the hierarchy by name or type for what an owner can give, nor use `Camera.main`
  where the owner is at hand.
- After the fix, look for the same pattern elsewhere and put those right too.

## Where things go

| The job | Its system |
|---|---|
| Keep anything after the game closes | `SaveService` with an `ISavable`. Never `PlayerPrefs` |
| A player's setting | a property of `SettingsService`, with its default |
| What high and low graphics differ in | `GraphicsQuality.Apply` |
| Progress: owned, won, seen, done once | `CardCollection` (once-only things: `MarkTutorial` / `TutorialDone`) |
| Numbers and content: cards, troops, levels, prizes | `CardBattleConfig` and its asset, never a constant for one card |
| A new creature | an entry in the config's `troops` (`TroopDef`: id, look, numbers), sent out by its id (a wave's `troops`), never another field per kind |
| Where a troop stands and walks, shoving or moving one | the squares of `BattleBoard`: `Troop.PutAt`, `Shove`, `Drift`. Never `transform.position` from outside |
| How far a troop strikes | `TroopStats.range`, in squares of the board; asked only through `Troop.InReach` and `Reaches` |
| Where a troop will be in a moment | `Troop.PositionIn(seconds)` |
| A troop's skill | a `SkillKind` and its numbers in `TroopSkill`, done in `Troop`; the figure plays its move and tells its beats (`BlockFigure.Cast`) |
| A troop posed by hand | `KeyedMoves`: poses at moments of its attack and skill |
| A blow that flies straight on and hits who stands in its way | `TroopStats.gale`, `galeThrough`: `Gale.Launch`, its look the figure's (`BlockFigure.Gale`); the damage `Harm.Strip` |
| A chief who fights: a boss off his throne, an admiral off his chair | `FormationRound.duel` and `LevelDef.boss`; the way down is `Duel`. A boss's figure is an `IEnthroned`, an admiral's an `AdmiralOnFoot`; `TroopStats.chief` for the bigger bar |
| A card's or skill's behaviour | its `CardKind` and `BattleWorld`, the same way in as its siblings |
| One system telling another | an event or a hook the owner sets (`BattleWorld.Gear`), not a static reached from anywhere |
| Which level comes when, what opens a chapter | `ChapterDef` in the config: its `levels` and the chapters it opens `after`, all by id. Never a level's place in the config's list; what is open or next: `CardCollection` (`LevelOpen`, `NextLevel`, `LevelsWon`) |
| The hour and weather of a chapter, on the map and in its battles | `ChapterDef.scene`; the battle's light for it: `BattleLights` (asset in `Resources/DayLights`), rain and snow `Downfall` |
| A square of the deck lit while a troop is held; the number painted on it | `DeckSquare`; `DeckCount` |
| Which island a level is fought on | `LevelDef.island`, an island's name in the island kit (`CatIslandKit.Preset`) |
| Stopping a troop in ice | `Troop.Freeze(seconds, extraDamage)`; the look is `BlockFigure.Frozen` and `IceCrust` |
| Poisoning a troop, and how any poisoned troop looks | `Poison.Apply` (again: its seconds start over); a troop's blows that poison: `TroopStats.poison`. A colour cast over a whole figure while something lasts: `BlockFigure.Stain` |
| A skill's own camera shot | `SkillShot` |
| Where the battle's camera looks | `BattleCamera`, the only thing that places it: `Go` (the player may take over), `Hold` / `Release`, `Shake`. Nothing else moves it, bar a `SkillShot` |
| The squares a battle is on, where each side is drawn up | `BattleField` |
| A camera angle of the battle | a `CameraView` in the config (`BattleView`), set by eye in DogvsCat/Cheats/Camera, gone to with `EaseCamera` / `HoldCamera` |
| Damage to one target, or to all in an area | `Harm.Deal`, `Harm.Area` |
| Blocks that move in parts, built in code, as one draw (a fish, a school of them) | `JointedBlocks` |
| What swims or drifts round an island | `SeaLife` (mockup `sea-life.js`): a new kind is one more `Kind`, its coming set in `Step` |
| A villager in any scene: his cloth, what he does, what he holds | `Villagers` (model `Village/Villager`): `Add` with a `Role`, `Done`, then `Pose` each frame |
| A model as scenery, that never flashes, fades or changes colour | `FigureModel.Place` |
| Many small models that each move, drawn as one | `ModelCrowd` |
| A mesh of blocks built in code | `BlockMesh`; any other flat-faced mesh calls `FlatMesh.Weld` before upload |
| Something in the battle no model may hide | the material `Look/Overlay` (`HealthBar`) |
| A burst, smoke, sparks | `Spray` and the recipes on it (`SpawnSmoke`, `HitSpark`; `Collapse` for a big building coming down), `BossFx`; an admiral's skill shares `SkillFx` |
| A new effect or shot that belongs to nobody on the field | taken from a `LoosePool` and rested there when done; a rare one is made with `BattleVisual.Loose(name)` |
| How big a character is, anywhere | its standard scale in `Resources/Models/ModelScales`, read with `ModelScales.Of` |
| A 3D model shown in the UI | `ModelStudio` (its light: `StudioLight`), framed by `CardPortrait` |
| The sea, its floor and the sun's rays over it | `DepthSea`, from an island's `Bed` (its own depths); its light by scene is in `BattleLights`. The battle's, the lobby's and the opening's are this one; a camera with its own light gives it `Sun` |
| The foam a ship leaves on the sea | `ShipWake`: told each frame where she is (`Sail`); another ship's size is its `size` |
| Another light for one camera only | `SceneLighting`: holds the scene's, puts it back after |
| The mark a ground-shaking blow leaves, cracked and slowly fading | `GroundScar.Show(at, radius)` |
| A new asset file, or loading one | its kind's folder and name; `AssetService`, `ModelKey`: Docs/tech/ARCHITECTURE.md, "Assets: folders and names" |
| The world stopped while something is said or shown in a battle | `CardBattleMatch.Hold` |
| What the two sides say in a level | `LevelDef.talk` in the config, played once by `StoryTalk`; the cats' base and whether its boss is on the throne: `LevelDef.fort`, `bossAway` |
| Text the player reads | `Core.UI.L` and `Script/Editor/Dialogue.csv`, both languages |
| A prize shown as a picture | `PrizeIcon.Of` |
| A "+" that leads to more of a thing | `Kit.Plus` |
| The size of any text | `var(--text-small)`, `medium`, `large`, `big`, `huge` in `Kit.uss`; one that is missing is added there, never a number in a screen's sheet |
| Words that may not fit their frame | `Bubble.Rest(label, ui)`: "..." and the whole at a tap |
| A bubble with a point at its foot, any | `Bubble`: a tap that names a thing or says why not `Bubble.Say(ui, over, text)` (on a reward `RewardSlot.Explained(ui)`); one that stays, `Bubble.Frame(element)` or the classes `bubble`, `bubble__tail` in UXML. Its look is set once, in `Kit.uss`; a screen sets only place, size, corner |
| A card's shard progress | `CardFace.ShardBar(card, cards)` |
| Several lines of body text | `Kit.Lines` |
| A tap on what is no button, and its feedback | `Kit.Tap`; `press: false` for what only raises a bubble, which is the answer; `Kit.After` for what closes or redraws itself |
| To the one before or after, at the sides of what is shown | `Kit.SideArrow` |
| The one button a page is for | `Kit.Size.Action`, two side by side `HalfAction` |
| Buttons, panels, popups | `Kit` and its styles; a popup opens only through `UISystem`: `Show<T>()`, or `ShowIn(view, popup)` when built in code; a scrolling list is `Kit.Swipe(view)`, never a bar and never its own pointer handling |
| A resource standing out over a popup that spends it | the popup is a `PageHeader.ISpends`; `Pages` lifts the shared header over it, in the lobby and in a battle. Never a count drawn in the popup |
| A 3D scene that lies under the UI | built and drawn only while `IUISystem.ScreenCovered` is false, asked again at `PopupsChanged` (`HomeView.ShowIsland`); never a list of pages |
| An item's or a card's shards' tile, anywhere | `RewardSlot.Of`, `Named` or `Shards`, only its size set by the screen; its frame and picture are the Kit's (`reward-slot--framed`). Never a slot of the screen's own |
| Showing rewards | `RewardSlot` tiles; a list of what was just given is `RewardPopup`; only the bare picture is `PrizeIcon`. Shards are never drawn as a whole card |
| A big moment's ribbon, rays, sparks, things landing | `Reveal` |
| The stage map's scenes (sky, weather, sea behind the wheel) | drawn and coloured in the mockup, taken over by `Tools/Mockup/map_scene.mjs`; `MapScene.Show(name)`, the wheel with it `MapHelm`: Docs/art/MAP_SCENE.md; a chapter's scene as a still picture in a frame: `MapScene.Picture(name)` |
| A match outside the stage: Truy Quét's rings | `HuntDef` in the config (its battle is the chapter's boss level with the ring's rounds, `HuntDef.Level`); runs and rounds cleared `CardCollection` (`HuntTurnsLeft`, `EndHunt`); `CardBattleMatch.BeginHunt`, `Hunt`; a button that takes a run, ad first when need be, `HuntButton` |
| Teaching a step in battle, the game stopped and one thing lit | `GuideStage` (`TapCardGuide`, `HutLesson`); in the lobby `HomeGuide`, one due after a win added to `HomeGuide.Lesson`. The dark of both is `DimmerCutout` |
| An element shown again above something, whole and live, while it stays where it is | `ElementMirror`; never moved to another parent, never a hole cut to its shape |
| Pointing at a button without forcing it | `GuideArrow`; quieter, from the right: `GuideArrow.Aside` |
| What the player could do now to be stronger | `PowerTip.Best`; `CardPopup.Bind(tip:)` opens on it |
| A 3D model inside the UI | `ModelView` for a card, turned by dragging; `ModelStudio` for any other picture filmed live |
| A prize just won going to where it is kept (its count, else the menu) | `PrizeFlight.Go(host, config, prize, …)`; in a page the store is `PageHeader.StoreOf`. Never a toast |
| A chest drawn in the UI | `ChestPicture`, its lid opening |
| Words that jump up and go by themselves (why not) | `Toast.Show(this, text)`; never for what was won (`PrizeFlight`), never a label of the screen's own |
| A level's name for the player ("2-6"), its chapter | `CardBattleConfig.LevelCode`, `ChapterOf`; whether it was won: `CardCollection.Won` |
| What winning a level gives, as tiles | `StageRewards.Of` |
| Sending the player to a level, for an item or a card | `HomeView.OpenStage(level, id)`: its popup over what is in front, no map |
| A UI icon as a picture | drawn in `Docs/ui-mockups/icons/`, exported by `Tools/Mockup/ui_icons.mjs`: all in one frame, centred |
| Choosing the admirals taken along | `AdmiralPicker` |
| The icon of a stat (health, power...) | `CardFace.StatIcon(key)` |
| A number that has just gone up (a level, a stat) | `Kit.CountUp(label, from, to)` |
| Anything else that plays once as it opens | `Kit.Play(on, seconds, step)`: seen from its start even when the screen is slow to come up |
| A full-screen page | `FullPage` with its UXML, opened with `UISystem.Show<T>()`: kept once built. Never `new` each time, never its own header |
| The resources and the menu button at the top | the one `PageHeader` of `Pages` (one a scene), over the lobby and over a battle; a page only tells it what it reads (`Title`, `Shown`...). Never `new PageHeader` |
| Opening the shop, the cards, a stored chest, energy, coins or free gems from anywhere | `Pages.OpenShop`, `OpenCards`, `OpenStored`, `OpenEnergy`... over what is in front: from a battle's results too, Back comes back to them. Never reload the scene to open a page |
| A corner's radius | 8, 14, 20 or 28 by the thing's size (UI_DESIGN, "Corners"); inside a border: the outer less the border |
| A popup window | `Kit.Popup`: frame, title, X, dimmer and opening. Only a full-screen moment (`LevelUpPopup`) is made otherwise |
| Back to the lobby from a battle, on a page | `HomeView.RequestDeckOnReturn`, `RequestMapOnReturn`; the map turns to a level just opened by itself |
| How fast a drag turns the lobby's island | `DogIsland`: `NearTurn`, `FarTurn` (degrees for the screen's whole width), `MostRunOn` once let go |
| A setting in a popup | on or off `Kit.Switch`, one of two values `Kit.Choice` |
| Letting the player skip a scene | `SkipButton`; in one with talk, `new DialogueBox(root, skippable: true)` |
| A button on screen for the Unity editor only | `EditorUi`, inside `#if UNITY_EDITOR`: crude on purpose, never `Kit` |
| A view the player drags: running on when let go | `DragGlide`; what turns gives `Drag` the most it may run on, or a quick flick spins it |
| Testing it | the feature's window under DogvsCat/Cheats |

When a system is added, or one here changes, change this table in the same pass.

## Before writing a new mechanism

A history, a cache, a second copy of a shared thing, a flag that remembers what to put back: say in one sentence what it is
for and ask whether the system does that already once the thing is where it belongs. The lobby's back button was given a
history of pages, when two pages only had to be moved onto `UISystem`'s stack; the history then replayed their opening. If
the mechanism is there because something stands outside the system, bring that thing in and write no mechanism.

## When the user corrects the same thing twice

The second correction means the first fix was made in the wrong place. Do not adjust again. Stop and:

1. Say to yourself what property it is really about ("how big each character is"), not the screen it showed on.
2. List every place that sets that property (search all of them, not only the one complained of).
3. Give it one owner, point every place at it, delete the copies.
4. Look at the result yourself, all the cases side by side (render it, draw it), before the user has to.

"Compiles" and "done" are not the goal; the user should not have to come back to it.

## Signs you are doing it wrong

- A size, scale, angle or place typed where a thing is shown, when the thing has it of its own.
- `PlayerPrefs`, or a new `static class` that holds state.
- An `if` on one card's, level's or character's id inside shared code.
- A second copy of something a sibling feature already does.
- A changed default, or a changed old method, that other callers feel.
- `new GameObject` and `Destroy` for something that happens again and again.
- "Saved to disk" that DogvsCat/Save/Clear does not clear.
- The same bug can still happen to the sibling after your fix.
- You go round a system because it lacks your case, instead of adding the case to it.
- `Find...`, `GetComponentsInChildren` with a name check, or "find it, else create it", for something an owner or the
  scene should hold.
- Your fix is one more `if` in front of code you never questioned.
- You are about to write "tạm thời" or "sau này chuyển sang".

## Before reporting

Answer these to yourself; fix what fails before you report:

- Which system owns this now? If the answer is "its own file", why is that right?
- What did you reuse, and what did you look for and not find?
- Would the next one of its kind need one line, or another copy?
- Does clearing the save reset it? Does the sibling feature still work?
- If you did take a shortcut, say so in the report, first. Never leave it for the user to find.
