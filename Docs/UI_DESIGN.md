# UI Design

Decisions made so far on the game's UI. Only what has been decided is recorded here. The current UI in
`Assets/_Project/UI` is a placeholder and is not a reference.

Mockups are in `Docs/ui-mockups/`. Open them in a browser. They need internet for the Bungee font, and the lobby
needs it for three.js.

## Direction

- The game is played in landscape. The world is in the Crossy Road style.
- The UI is simple and a little boxy: flat colored blocks with a dark outline.
- Reference screenshots show qualities to aim for. Express them in this game's own style rather than copying
  a reference's layout.

## Font

- **Bungee** for the UI. It is free under the SIL Open Font License, so it can ship in a commercial game. Keep its
  OFL.txt with the font or in the game's credits, and don't sell the font file on its own.
- Bungee has capitals only, so all UI text is in capitals.
- It has Vietnamese accents. The TextMeshPro font asset must include the full Vietnamese character set, or accented
  letters show as boxes.

## Text color

- Text is never pure black or pure white. Black stays black and white stays white, only nudged very slightly toward
  the color behind it.

## Card

The card face is shared by the collection and the battle hand.

- **Art**: a close-up portrait of the unit, centered and large, with a soft light behind it. It does not stand on
  the bottom edge. Portraits come from the in-game models (see Portraits below).
- **Name**: not shown on the card.
- **Frame**: carries the card's color grade. Grades are W, G, B, P, O, and a grade may have steps (B, B1, B2).
  - The top of the frame is as thick as the sides.
  - The bottom of the frame is about a third thinner than in the first mockups.
- **Color code**: a small tab in the bottom-right corner, joined to the frame with no line between them. Its text
  is the grade code, centered in the part of the tab that sits over the art. The tab widens for a two-character
  code.
- **Level**: the number only, with no "Lv", in a box in the bottom-left corner.
  - The number is not bold.
  - The box is filled with a darker tone of the frame color. Its edge is slightly darker than its fill, never black.
  - The box is shorter than in the first mockups, with tight side padding. It fits 1 to 3 digits (level 100).
- **Rank dots**: only the dots earned are shown, at most 6.
  - Battle-hand card: the dots sit in a pocket at the top-right corner, flush right and joined to the frame. The
    top edge has no bump. The dots are vertically centered in the colored area, about 1.5px from both the top
    and the bottom.
  - Collection card: the placement has not been settled yet.

## Battle-hand card extras

- **Cost**: a gold rounded rectangle on the top-left corner. Cost is paid in gold, so the box is gold.
  - It sticks out about 1px past the card edge on the top and the left, just enough to cover the corner.
  - It has a thin outline (2px) and a thin darker strip along its bottom (2px).
  - The digits are a brown-gold, not black. The box widens for two-digit costs.
- **Hand**: five cards along the bottom center of a 1920x1080 screen, about 196px tall, with no backing panel.

## Portraits

- Card, figure and item pictures are shot from the in-game models.
- The Model Gallery (DogvsCat/Gallery) has an **Export portraits** button that writes them as PNGs to
  `Assets/_Project/Resources/CardPortraits/`.
- At run time, an exported PNG is used when one exists. Otherwise the picture is shot as before.
- After a model changes, export again, or the game keeps showing the old picture.

## Reward slot

One slot for every kind of reward: gold, gems, card shards, items, chests, energy. Mockup: `ui-mockups/reward-slot.html`.

- **Shape**: square, in the card's frame language: a colored frame, a dark outline, a thin darker strip along the
  bottom, and the picture in the middle with a soft light behind it.
- **Frame color**: a neutral beige for currencies and chests. Cards and gear use their grade color.
- **Count**: white text with a dark outline, at the bottom-right.
  - It sits across the frame: partly on the picture, partly on the bottom and right frame bands, and inside the
    outer outline.
  - It sits just above the bottom dark strip and does not cover it.
  - A narrow "1" leaves a gap at the right because most fonts give every digit the same width. Use a font with
    proportional digits, or adjust the "1" in the TextMeshPro font asset.

## Popup

Mockup: `ui-mockups/popup-reward.html` (one row and two rows, over a mock battle screen).

- **Frame**: in the card's frame language. A colored frame (orange on the reward popup) with a dark outline, thin
  frame bands at the sides and bottom, and a thin darker strip along the bottom. The content area is cream.
- **Title**: centered, in capitals, in a band across the top of the frame. Because the band spans the full width,
  long titles and other languages need no frame changes. The title is large and sits low in the band. Its color is
  near-black, nudged slightly toward the frame color.
- **Rewards**: rows of reward slots, centered, starting a fixed distance below the title band. Rows are 12px apart.
- **OK button**: anchored to the bottom of the popup, 22px above the bottom edge. The space between the last row of
  rewards and the OK button is always the same (43px at the mockup's scale). A popup with more rows grows taller.
- **Dimmer**: a full-screen layer behind the popup, dark navy (rgb 22,24,44) at 86% opacity.
- **Close button**: the reward popup has none. A popup that has one uses a red button with a white X.

## Buttons

- **OK**: green, with a dark outline and a dark strip along the bottom that is thinner than the popup frame's.
  - The label is large and nearly fills the button's height. The button does not grow when the label size changes.
  - The label is white nudged slightly toward green, with no shadow.
- **Close**: red, with a white X.

## Player level-up

A full-screen popup. Mockup: `ui-mockups/level-up.html`.

- **Background**: belongs to the popup itself, not to the popup system's dimmer. It is a dark full-screen layer
  that the popup fades in first.
- **Layout**: no frame. From the top: "LÊN CẤP!", then the new level number alone and very large (no frame
  around it, no second "cấp" label), then one row of reward slots. "LÊN CẤP!" and the number sit a little higher
  than the reward row. The OK button is anchored to the bottom of the screen.
- **Confetti**: colored paper pieces burst up from behind the number, spread to both sides and fall off the
  screen. They slow down after the burst, then fall under gravity, swaying and flipping like paper, each at its own speed. They sit above the background and below the text, rewards and button. They play once.
- **Appear sequence**:
  1. The background fades in.
  2. "LÊN CẤP!" appears.
  3. The level number slams in, and the confetti bursts.
  4. The reward slots pop in one after another, unhurried.
  5. The OK button fades in last, slowly.

## Lobby (draft, not decided)

Mockup: `ui-mockups/lobby-draft.html`. Everything below is a temporary draft and is not decided.

- **World**: the lobby is a 3D island, the dog kingdom, and the player can rotate it.
- **World objects**: objects on the island open features when tapped. Most features also keep a HUD button. A few
  unimportant ones exist only on the island (which ones is not decided yet).
- **HUD layout** (draft):
  - top-left: player avatar with level and an XP bar;
  - top-right: energy, gold and gems, each with a + button;
  - side columns: small feature buttons with red notification dots or counts.
- **Main buttons**: Cards and Quest are the main features, as large buttons at the bottom-left. The Battle button
  sits at the bottom-right, with the stage name above it. There is no Skip button.
- Not decided: where Shop goes.

## Navigation (to research)

Requirements the user has stated. How to build them is not decided yet.

- **Color-upgrade chain**, the hardest flow in the game:
  1. On a card, tap upgrade color. The items it needs are shown.
  2. Tap an item to open crafting for it.
  3. Tap a lower-tier item that is missing. The UI says it is missing and shows a guide to get it by fighting
     island stages.
  4. Tap the guide. It disappears and stage select opens, focused on a stage that drops the item.
  5. Play that stage, or skip it, until it is done.
  6. Back in the game's UI, the crafting and color-upgrade screens are still there underneath, as they were.
- **Back goes to the right place.** Like Disney Heroes, back always returns to exactly the screen below, however
  deep the player went. Disney Heroes also has quests and achievements that jump the player to features, and back
  still unwinds correctly.
- **Full-screen pages with a back button.** Disney Heroes' UI is mostly full-screen pages with a back button
  rather than windowed popups. This is the direction to research for this game.
- **Battle is a separate scene from the lobby.** Loading the battle additively over the lobby is an option to
  evaluate, so the lobby's screens survive a battle.

Today, lobby and battle share one scene. Going Home after a battle reloads the whole scene
(`CardBattleMatch.Restart`), which drops every open screen. The item finder closes the card popup before it jumps to
a stage (`CardPopup.BuildFinder`).

Open questions:
- Which features are full-screen pages and which stay popups. In particular, whether color upgrade and crafting
  are pages of their own or parts of the card page.
- Whether the chain is restored after a lost or abandoned battle, not only a finished one.
- Whether to load the battle additively, and what that changes (cameras, input, lighting, DI scopes, refreshing
  screens that were hidden).

## Next session

1. Main game UI: the lobby with the rotating dog-kingdom island, and the page template (back button, page title,
   currencies).
2. A clickable mockup of the color-upgrade chain with back navigation.
