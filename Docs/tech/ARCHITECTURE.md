# Architecture

## Boot flow

```
LoadingScene  ──►  CardBattleScene
  App (prefab, DontDestroyOnLoad)      CardBattleScope (LifetimeScope, Parent = App)
   └─ UISystem
```

1. **LoadingScene** is the only scene that must be in Build Settings first. It holds the
   `App` prefab: the root `LifetimeScope`, marked `DontDestroyOnLoad`.
2. `LoadingFlow` (entry point in App) waits for Unity Localization initialization and calls `ISceneService.LoadAsync("CardBattleScene")`,
   reporting 0..1 progress. Future boot steps (save load, remote config, warmup) hook in there.
3. **CardBattleScene** has `CardBattleScope`, a child scope. It resolves everything App registers,
   plus its own scene-lifetime objects.

**Editor:** `Tools > Play From Loading` (on by default) makes Play always boot LoadingScene
regardless of the open scene, and returns to the scene you were editing on exit. Without a
live `App`, `CardBattleScope` has no parent and nothing resolves.

## DI scopes

| Scope | Lifetime | Holds |
| --- | --- | --- |
| `App` | whole session | `IEventBus`, `IUISystem`, `ISceneService`, `SaveService`, `SettingsService`, `GraphicsQuality` |
| `CardBattleScope` | one scene | `CardBattleConfig`, `CardCollection`, `CardBattleMatch`, the battle's camera and light |

**The rule that bites:** a child scope sees its parent; a parent **never** sees its child.
So a registration's dependencies must live in the **same scope or an ancestor** — never a
descendant.

**How to decide where something goes:** ask *"when does this die?"* — dies with the scene →
`CardBattleScope`; lives forever → `App`. And everything it depends on must die at the same time or later.

**Injecting scene objects:** the scope's `Auto Inject Game Objects` list (explicit, visible in
the Inspector — not a scene-wide scan). Runtime-spawned objects get injected at their spawn
point instead (`container.Instantiate(...)`), so the list stays small.

## Who holds what: no searching, no second door

Most patches in this project came from one habit: code that needed something and, not knowing who had it, went and
found it or made its own. It works on the day and breaks at the next scene, order or sibling. The rules:

| The need | The way | Not |
| --- | --- | --- |
| Something every scene needs (the sun, the camera) | placed in the scene or prefab and assigned there | found at run time, or made when not found |
| Something another object has | asked of its owner: `DogShip.Officer(who)`, `CardBattleMatch.View` | `GetComponentsInChildren` and a name, `Camera.main` |
| A job a system does already | through that system; if it lacks a case, the case is added to it | a way round it, written out at each caller |
| To know that something happened | the owner's event | a flag kept by each listener, or a check every frame |

A system that lacks a case is the usual start of it: the popups built in code went round `UISystem` because it only
took UXML ones, and ten callers each had their own way in. Widen the system at the **first** such caller.

## UI

UI Toolkit. Two separate paths, on purpose:

- **`Core.UI` / `UISystem`** (in App): pooled views resolved by type — `Show<CardPopup>()`.
  Layers (HUD/Sheet/Popup/Overlay/…), popup stack, Escape handling, appear/disappear FX.
  **Convention:** the UXML file name must match the view class name (`CardPopup.uxml` ↔
  `class CardPopup`). `UIRegistryGenerator` matches them; `UISystem.Initialize` regenerates
  in the editor automatically. The registry asset must be assigned to `UISystem._registry`.
- **Scene `UIDocument`** (e.g. the battle's HUD in CardBattleScene): plain MonoBehaviour + UIDocument, not in
  the registry. For scene-owned UI. Give the UISystem document a **higher sort order** so popups
  render above scene UI.

**Every popup opens through `UISystem`**, or nothing else can know that it is up:

- with a UXML of its own (a `BasePopup`): `Show<T>()`;
- a full-screen page: a `FullPage`, also `Show<T>()` then `Bind`. It is built once and kept, and drawn again only when the data
  changed (`CardCollection.Version`). It has no header of its own: `Pages` (one a scene, made by the battle HUD) hands its one to the page in front, over the lobby and over a battle alike;
- a small window built in code (`Kit.Popup`, or a class made of elements): `ShowIn(view, popup)`. It stands in that view, under its
  styles, and is over when it is taken out of the hierarchy.

The lobby (`HomeView`) is what lies under all of them: no page is a part of it, shown and hidden. A back button closes the topmost
popup and nothing else; there is no history of pages. `GetTopPopup<T>()` gives the topmost of one kind.
`.claude/hooks/ui-check.js` checks these rules in the code at the end of each Claude Code turn; by hand:
`node .claude/hooks/ui-check.js --all`.

Never `root.Add(new SomePopup())`. What has to step aside for popups listens to `PopupsChanged` and asks `AnyPopup`; the
popups know nothing of it.

**What cannot be seen is not loaded.** A full-screen page (`ICoversScreen`: every `FullPage` and `CardPopup`) has a solid ground and hides
all that lies under it. Whoever keeps a 3D scene under the UI asks `ScreenCovered` when it is about to build it and at every
`PopupsChanged`: covered, it builds nothing, and rests what it has built (no camera, no picture); uncovered, it builds or wakes it. So a
battle that ends on the map does not load the island until the player goes back to it. The island is then kept for as long as the
game runs (about 3 MB of data), asleep during battles: coming back only wakes it (`DogIsland.Rest`). Ask that, never for pages by name, and
open the page asked for before the scene under it (`HomeView.Bind`). A page one can see through is not an `ICoversScreen`.

`BasePopup` expects `#dimmer` and `#popup` elements in its UXML. UI Toolkit animations run on
unscaled time, so popup FX still play at `timeScale = 0`.

### Editor-only UI

A control on the game's screen that only the Unity editor shows (skip the story, a test button) is made with
`EditorUi` (`UI/Kit/EditorUi.cs`), inside `#if UNITY_EDITOR`: flat grey, square, a plain font, marked `[EDITOR]`, so it is
told from the game's own UI at a glance. Never dress one with `Kit` or localize it. Cheats do not go on the game's
screen: they have their windows under DogvsCat/Cheats.

## Dialogue localization

Edit `Assets/_Project/Script/Editor/Dialogue.csv` as UTF-8. Keep keys stable, quote cells containing commas,
and preserve placeholders such as `{0}` (the card name shown on the HUD) in both languages.
An edited sheet comes in by itself (while playing, once play stops); **DogvsCat > Localization > Import Dialogue CSV** forces it. CSV values replace the matching
entries in Unity's `Main` String Table Collection. Keys absent from the CSV are retained.

On first Editor load, `DialogueLocalization` sets up the settings, English and Vietnamese locales and
preloaded tables if missing. Include generated localization assets, Addressables changes and the
Editor Build Settings reference in version control. Runtime code reads the tables via `Core.UI.L.Text`.
Use `Core.UI.L.SetLanguage("vi")` or `Core.UI.L.SetLanguage("en")` after initialization.
The startup selectors check the command line, saved preference, device language, then English.

## Assets: folders and names

One kind of asset, one folder; the name says which one it is. The path in `Resources` is the asset's address
(`CardPortraits/bone_basher`), so code finds it from an id by convention, and the same string can be its address when the
game moves to Addressables.

| Folder | Holds | Name |
| --- | --- | --- |
| `Resources/Models/Admirals/` | the admirals, their chair, kits, skins and moves | `Admiral<Who><Part>` |
| `Resources/Models/Hounds/`, `Dragons/` | the hounds, the dragon | `Hound<Who><Part>`, `Dragon<Part>` |
| `Resources/Models/CatForts/`, `Islands/`, `Ships/`, `Nature/` | bases, islands, ships, trees and rocks | begins with the kind: `CatFort01` |
| `Resources/Models/Village/` | the dogs' village, for any scene: villagers, buildings, boats, gulls | `Village<What>`, `Villager` |
| `Resources/Models/Figures/` | troops and bosses | the figure's name (`BoneDog`) |
| `Resources/Models/ModelScales` | every character's standard scale, the one table | |
| `Resources/Textures/` | textures code looks up | what it shows |
| `Resources/CardArt/` | a card's drawn art, used first | the card's id |
| `Resources/SpeakerArt/` | dialogue illustrations for characters without a card | crew speaker id or enemy figure name |
| `Resources/CardPortraits/`, `FigurePortraits/` | pictures shot from the models | the card's id, the figure's name |
| `Resources/Flags/` | flag and sail pictures | the flag's id |
| `Resources/Styles/` | a screen's style sheet (`Kit.Style`) | the screen's class |
| `Resources/Drawings/` | shapes and numbers a tool takes out of a mockup, drawn by code | the class that draws them |
| `Resources/DayLights/` | the light of a place through the day (`DayLightConfig`) | `DayLight<Place>` |
| `Resources/Stages/` | a cinematic's stage prefab | the stage's class |
| `Prefabs/Resources/Maps/` | battle maps | the map's id |
| `Rendering/Materials/Resources/Look/` | shared materials | the surface, then its variant: `FigureNoShadows` |
| `UI/Icons/`, `UI/Kit/` | pictures only style sheets point at | what it shows, `kebab-case` |
| `UI/Items/` | the items' pictures, 128 a side, made from `Docs/ui-mockups/items/` by `Tools/Mockup/item_icons.mjs`; the config points at them | the item's id |
| `Configs/<System>/` | config assets | the config's class |

- **Nothing lies loose in the root of a `Resources` folder.** A new kind of asset gets its own folder and a row here.
- **Names** are English, no spaces, no accents, no `new`, `final`, `copy` or version numbers. From the general to the
  particular, so relatives sort together: `<Kind><Who><Part>` (`AdmiralBangHead`, `HoundEmberJaw`), and an asset that
  belongs to another repeats its name and adds what it is (`AdmiralBangHeadSkin`, `AdmiralBangMove`).
- **One thing, one id, everywhere**: its card, models, pictures, texts and saves (`AdmiralBang`). The id gives the file by
  itself; a table in code that joins two names of one thing means a name is wrong. Letter for letter: case counts in
  a build.
- **Renaming an id that saves hold**: add the old and new names to `CardCollection.Renamed`, or players lose the card.
- **Only what code looks up by name goes in `Resources`**: everything in it ships, used or not. What a prefab, a style
  sheet or a serialized field points at stays outside.
- **`AssetService` is the only door**: `Get<T>(key)`, the key being the path in `Resources`. No other class calls
  `Resources.Load`. On the web Addressables cannot be had at once, so what a scene needs is loaded beforehand with
  `await AssetService.Preload<T>(keys)`; a development build lists what was not, when the scene goes.
- **A folder says what a thing is, never what uses it.** No `Summons`, `Level1`, `Shop`, `Skill`: a hound called by a
  skill today may be a card's troop tomorrow, and nothing about the file has changed. Who uses it is written in the
  config. The test for a new folder: would the file still belong if the design changed? The same for names.
- **Split by number, not ahead of time**: a kind gets its own folder when it has several files; no folder for one that
  may come, and no more than two levels under `Models`.
- **A model's folder comes from its name** through `ModelKey.Of(name)`. The table there is the only one; the export
  scripts read it. A new kind of model: one line in it, and a row here.
  Code asks by name alone, so moving a kind later is that line and the files, nothing else.
- **Keep it sorted without being asked.** A folder that has gathered several kinds is split, with its loader and its
  exporter, in the pass where you notice it.
- Move or rename an asset together with its `.meta`, or every reference to it breaks.

## Conventions

- **Work at the system level.** Anything new goes into the system that owns that job, reusing what is there; how, and
  which system owns what: `.claude/skills/work-at-system-level/SKILL.md`.
- **Fail loud at wiring boundaries.** A missing registry/gate/component logs an error naming the
  fix — never a silent no-op. (Most of one day's debugging came from silent nulls.)
- **Explicit over scan.** Drag references; don't auto-discover. The exception is a list that is
  itself visible in the Inspector.
- **Model ⊥ view.** Simulation state is authoritative and lives in plain classes; views only
  present it. Sprites/animation never own gameplay state.
