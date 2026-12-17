# UI Design

Decisions made so far on the game's UI. Only what has been decided is recorded here. The current UI in
`Assets/_Project/UI` is a placeholder and is not a reference.

Mockups live in `.superpowers/brainstorm/` (git-ignored). The latest card mockups are `card-hand-gold-v6.html`,
`card-hand-art-v2.html` (P1 row) and `screen-1080-v3.html`.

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

One slot for every kind of reward: gold, gems, card shards, items, chests, energy. Mockup: `reward-slot-v5-test.html`.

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

Mockup: `popup-v34.html` (reward popup, one row and two rows, over a mock battle screen).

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

A full-screen popup. Mockup: `levelup-v9.html`.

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
