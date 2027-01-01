# UI Design

Decisions made so far on the game's UI. Only what has been decided is recorded here.

Mockups are in `Docs/ui-mockups/`; `Docs/UI_HUB.html` shows the decided ones in tabs. Open them in a
browser. They need internet for the fonts, and the lobby needs it for three.js.

## Direction

- The game is played in landscape. The world is in the Crossy Road style.
- The UI is simple and a little boxy: flat colored blocks with a dark outline.
- Reference screenshots show qualities to aim for. Express them in this game's own style rather than copying
  a reference's layout.

## Fixed frames

Holds for every page, popup, button and slot. Everything stands in a hard frame: its size and its place are set once, by what kind of thing
it is, and nothing that happens afterwards changes them.

- Other words, another language, a longer number: the letters shrink, or the list scrolls. The frame does not grow.
- A thing that comes and goes (a button, a note, a timer, a badge) has its own place, kept empty while it is away, or it takes the place of
  what it replaces. Its neighbours never move.
- Before a screen is done it is compared in all its states, side by side: empty, partly filled, full, ready, at the maximum, in both languages.
  A part that is in two of them stands on the same spot in both.

## Font

- **Bungee** for the UI. It is free under the SIL Open Font License, so it can ship in a commercial game. Keep its
  OFL.txt with the font or in the game's credits, and don't sell the font file on its own.
- Bungee has capitals only, so all UI text is in capitals.
- It has Vietnamese accents. The font asset must include the full Vietnamese character set, or accented
  letters show as boxes.
- **Baloo 2** for body text: long lines such as stat labels, skill descriptions and notice popup messages. Bungee
  stays for titles, names, buttons and numbers. Baloo 2 is also under the OFL, so the same license notes apply.
  - Regular (400) for the text, semibold (600) for stat values and highlighted words.
  - It is in mixed case, not capitals.
  - It has Vietnamese accents, so the same full Vietnamese character set applies.
- Both fonts cover Latin script only, which is all the game needs for now. Other scripts (Chinese, Japanese,
  Korean, Thai...) will need their own fonts, decided when such a language is added.

## Text sizes

Every text takes one of a few fixed sizes, never one of its own (in the game's 1920 x 1080):

| Size | | For |
|---|---|---|
| Small | 26 | tags, notes, what may be skipped |
| Medium | 34 | body text: descriptions, skills, list rows |
| Large | 42 | numbers, tab names, headings inside a panel, bubbles |
| Big | 54 | the one number or title a panel is about |
| Huge | 80 | a big moment |

- The scale may change: a size truly needed and missing is added to it, two too close to tell apart become one. Never a size for one screen.
- Words of two sizes on one line stand on the same foot.
- Words that do not fit their frame end in "...", and a tap on them says the whole in a bubble.

## Text color

- Text is never pure black or pure white. Black stays black and white stays white, only nudged very slightly toward
  the color behind it.

## Card

The card face is the same in the collection and in the battle hand. Mockup: `ui-mockups/card.html`.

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
- **Rank dots**: only the dots earned are shown, at most 6. Rank is not yet split from level in the game; see
  `PROGRESSION.md`.
  - The dots sit in a pocket at the top-right corner, flush right and joined to the frame. The top edge has no
    bump. The dots are vertically centered in the colored area, about 1.5px from both the top and the bottom.
- **Cost**: paid in meat, the battle resource, so it is the meat icon (see Icons) on the top-left corner with
  the amount centered on it. Shown only on the cards of a battle that spends meat; nowhere else.
  - The meat sits over the corner, about 10px left and 13px above it at the mockup's scale.
  - A card with a cost has its top-left corner rounded (18px) so the corner stays hidden under the meat. A card
    without a cost keeps the plain corner.
  - Where the meat lies over the card, its outline is the thin inner one. Where it sticks out past the card, it
    is part of the card's outer outline and takes the outer outline's weight.
  - The digits are white with a dark outline. Two-digit costs still fit on the meat.
- **Hand**: see [Combat HUD](#combat-hud).

## Portraits

- Card and figure pictures are shot from the in-game models; an item's is painted, its scene to the edges (`ui-mockups/item-tiers.html`).
- The Model Gallery (DogvsCat/Gallery) has an **Export portraits** button that writes them as PNGs to
  `CardPortraits/` (cards) and `FigurePortraits/` (figures) under `Assets/_Project/Resources/`. A card's drawn art
  is in `CardArt/` and is used first.
- At run time, an exported PNG is used when one exists. Otherwise the picture is shot as before.
- A cat's drawn art is in `SpeakerArt/`, by its figure's name, and is used first wherever the cat is shown: in talk and among the enemies
  of a level's popup, where it fills the frame.
- After a model changes, export again, or the game keeps showing the old picture.
- **Sizes** (spec with pictures at the bottom of `ui-mockups/card.html`):
  - Card picture: portrait **7:9**, the art area inside the decided frame (94 x 121 at the mockup's scale).
    Export 448 x 576.
  - Shard icon: no separate file. The game shows the middle square of the card picture (y 64 to 512) through a
    mask/crop in Unity (UI Toolkit: background position/size on a square element). Keep what matters in that
    middle band.
  - Item: square, drawn at 256 x 256 and 128 x 128 in the game, the object nearly filling it (about 8% margin).

## Reward slot

One slot for every kind of reward: Dog Coin, gems, card shards, items, chests, energy. Mockup: the tiles in `ui-mockups/results.html`. Every
screen that lists rewards uses this slot (results, the stage popup, chests, daily gifts, level up), never its own.

- **Shape**: a rounded square with a dark outline and a darker strip along the bottom, the picture in the middle.
- **Color**: one for each kind of reward: gold for Dog Coin, blue for gems, green for XP, purple for chests, teal for energy.
- **Items**: made as card shards are: a frame in the item's tier colour, the same green, blue, purple and orange as a card's grades, its picture filling the window in it. One tile
  everywhere, larger or smaller but never drawn another way: a card's gear slots, the item popup, the bag, chests and every list of rewards.
- **Card shards**: a frame in the card's grade color, filled by the middle square of the card's picture. Never the whole
  card: that is only for a card given outright.
- **Count**: white text with a dark outline, across the bottom edge of the slot, in the middle.
- **Chests**: each shard slot has the card's shard bar under it, and NEW on a card not owned yet.

## Icons

Mockup: `ui-mockups/icons.html`. The source files are `ui-mockups/icons/*.svg`.

- Icons share the card's look: a dark outline, flat light and dark areas, and light from the top-left.
- **Gem**: a diamond standing on its point. A light center facet is surrounded by four facets, lightest at the
  top-left and darkest at the bottom-right. A white sparkle sits at the top-left.
- **Dog Coin** (the saved currency): a gold coin with a thick darker rim showing along the bottom, an inner ring,
  an embossed bone across the middle, and a curved highlight at the top-left.
- **Meat** (the battle resource, spent on card costs and shown in the battle HUD): a coral block of meat on a
  bone, tilted about 30 degrees.
  - Three even bands: a lighter band along the top, the main color, and a darker band along the bottom as thick
    as the light one. A soft sheen sits in the top band.
  - The bone's shaft is hidden inside the meat. Only the two flared knobs show at each end, set right against
    the meat, with a 1px bit of bone color running into the meat.
  - Its outline is thin, like the lines inside a card.
- **Energy** (spent to enter a battle): a chunky lightning bolt with every corner rounded, so its two tips are
  blunt. The outline is the same thickness all around, tips included. It is yellow above the bolt's waist and
  orange below, split by a crisp step that follows the waist, with a light streak along the top-left edge. It
  reads the same size as the coin and the gem in the currency bar.
- **Battle**: two crossed swords, white-grey blades with a light edge, orange guards and pommels, brown grips.
- **Map**: a map folded in three green panels (the middle one darker), a white dotted path, and a red location pin.
- **Stats** (`icons/stat-*.svg`), on a card's page and in an item's popup: health a red heart, power a sword, attack speed a sword with two gold
  trails of its swing, range a target with an arrow in it, armor a steel shield, magic resist the same shield in purple with a white star, mana a blue drop with a plus.
- **Lock**: a gold padlock body (lighter top half) with a dark keyhole and a silver shackle. Shown on locked cards.
- On a price button the icon is about 1.45 times the label's font size, set just before the amount and centered
  on it.

## Popup

Mockup: `ui-mockups/popup.html` (the reward popup with one and two rows over a mock battle screen, then the
full-screen level-up popup).

- **Frame**: in the card's frame language. A colored frame (orange on the reward popup) with a dark outline, thin
  frame bands at the sides and bottom, and a thin darker strip along the bottom. The content area is cream.
- **Title**: centered, in capitals, in a band across the top of the frame. Because the band spans the full width,
  long titles and other languages need no frame changes. The title is large and sits low in the band. Its color is
  near-black, nudged slightly toward the frame color.
- **Rewards**: rows of reward slots, centered, starting a fixed distance below the title band. Rows are 12px apart.
- **OK button**: anchored to the bottom of the popup, 22px above the bottom edge. The space between the last row of
  rewards and the OK button is always the same (43px at the mockup's scale).
- **Size**: a frame's size is fixed by its kind, or by the screen where it is meant to fill it, never by what is inside.
- **Dimmer**: a full-screen layer behind the popup, dark navy (rgb 22,24,44) at 86% opacity as a browser shows it; the game must look as dark.
- **Close button**: the reward popup has none. Every other popup has the same one: a red button with a drawn white X, one size, wholly inside the title band at its right end, as far from the top as from the right.
- **One frame**: every popup window has this frame, title and dimmer.

## Bubble

Every bubble with a point at its foot is the same one: a pale cream frame with a dark edge and a point with the same edge, dark text.
The labels on the lobby's island, the bucket's, "Go" over a level, the mark over a head in battle, the admiral's card in the opening, and
what a tap raises to name a thing or say why not.

- Only its place, its size and its corner (see Corners) differ by kind. A label may turn green for full.
- **Raised by a tap**: its words larger than what was tapped, never smaller; as wide as its words, its point on the thing tapped. It pops out of it, and goes at the next press elsewhere or after 3 seconds.
  The thing tapped does not shrink under the finger: the bubble is the answer.
- **Two fonts**: what matters in the title font (Bungee); what explains it on its own line under it, in the body font, bold, in the same dark color, never in brackets. A whole sentence (why not) is in the body font alone.
- A character's speech has its own frame, its point to the side, to the face.

## Corners

Four sizes for the whole UI, by what the thing is:

| Size | For |
|---|---|
| 8 | thin bars |
| 14 | small things, up to about 60 high: tags, labels, icon buttons, small boxes |
| 20 | buttons, currency slots, cards, the cream paper inside a frame |
| 28 | popup frames, panels, list rows, reward slots and other big tiles |

- What lies inside a border takes the outer corner less the border's width (a 20 button with a 6 border: 14 inside), so the
  two curves run side by side.
- Round things are fully round: half their own height.
- The character's picture on the card detail page, large and small, is square.
- The small parts of a card's face keep the sizes of the card's own design.

## Daily turns

Anything limited to so many times a day (ads) says it on its own button, in as few words as it can: the action
and the turns left, "Xem 3/3". No line of text beside it. With none left the time to the reset shows instead, "Làm mới sau
05:12:33". Where marks already count the turns (free gems), the button is the action alone.

A chest in the shop is the other way round: its button is the price alone, and the turns left stand over it, "Còn 10/10". With none left
the time to the reset stands there, and the button is grey. The shop never says what comes out of a chest.

## Energy refill

See [V2 energy preview](../UI_HUB_V2.html#energy). Open from the energy plus or when Replay needs
more energy. The same window as the coin popup: current/maximum energy and how long until the next one comes ("+1 in 3:24") on one line in the middle, the energy alone there when full, above two choices, each a card with its pile, what it gives and its button.
The window shows no gem balance: the gems at the top right of the screen stand out over the dark instead, in their own place, and the other resources do not. The stage popup does the same with energy.

- Each completed ad grants 30 energy, up to three times a day. In this preview, keep any excess over the cap.
- Gems add as much energy as the cap, on top of what is held, past the cap too, and at any time, full or not. Highlight the current price in the sequence 10 → 50 → 100. Further refills cost 100.
- Reset both counters independently at local midnight. Disable the ad when full, and disable
  individual actions when the player runs out of ad views or cannot afford the current price.
- The HTML demo simulates ads and purchases. Unity allows three daily +30 ad refills and charges
  10, 50, then 100 gems for refills. The last price repeats. The current ad service simulates completion.

## Buttons

Mockup: `ui-mockups/buttons.html`. Decided. Tabs are not designed yet; they come later.

- Every button is a flat color block with a dark outline and a thin darker strip along the bottom, thinner than
  the popup frame's. The label is Bungee, white nudged slightly toward the button color, with no shadow.
- **Color by role**:
  - Green: the main action (OK, Agree, Buy).
  - Blue: the secondary action (Later) and icon buttons (info).
  - Red: only the close button, with a white X.
  - Purple: watch an ad, so it never looks like a paid button.
  - Grey: disabled.
- **Price button**: green, the currency icon then the amount (see Icons). When the player cannot afford it, the
  amount turns red with a dark outline, and the button stays live: a tap shows a bubble over it saying what is short.
  It never opens the Chests.
- **Sizes** at the mockup's scale: action 55px tall with a 22px label, 240px wide, or 175px where two stand side by side and at a popup's foot, for the one thing a page or popup is for (promote, level up,
  rank up, unlock, play again); large 41px tall with an 18px label, for one inside a panel; medium 34px
  with a 15px label, for lists; square icon buttons 32px, small ones 28px. Width and height are both fixed by the
  button's kind, never by its label: buttons of one kind on one screen are the same size. A long word shrinks its letters.
- **Price inside a button** (e.g. Level up + coin): the darker price box is centered on the bright part of the
  face, above the bottom strip, not on the whole button. It may sit 1px lower, toward the strip, so it moves
  little when the button is pressed.
- **Label placement**: the label sits 2px below the center of the button face. Its size is set so Vietnamese
  stacked accents (Ể, Ẫ, Ổ, which rise 0.58em above Bungee's capitals) stay inside the outline.
- **Pressed**: the face drops 2px onto the bottom strip, and the strip disappears. Square buttons, slots and pictures that can be tapped also shrink
  to 88%. However short the tap, it is seen before anything closes or changes.
- **Invite** (free special actions: unlock, rank up, promote): the same button, with a white light sweeping across
  the face every 1.76 s, with a 0.44 s pause and a 0.88 s sweep. No bounce, no glow halo. Paid buttons never
  use it.

## Player level-up

A full-screen popup. Mockup: the second part of `ui-mockups/popup.html`.

- **Background**: belongs to the popup itself, not to the popup system's dimmer. It is a dark full-screen layer
  that the popup fades in first.
- **Layout**: no frame. From the top: "LÊN CẤP!", then the new level number alone and very large (no frame
  around it, no second "cấp" label), then one reward slot: energy. At a level where the ship carries one more troop, a line of text under the row says so. A level gives nothing else. "LÊN CẤP!" and the number sit a little higher
  than the reward row. The OK button is anchored to the bottom of the screen.
- **Confetti**: colored paper pieces burst up from behind the number, spread to both sides and fall off the
  screen. They slow down after the burst, then fall under gravity, swaying and flipping like paper, each at its own speed. They sit above the background and below the text, rewards and button. They play once.
- **Appear sequence**:
  1. The background fades in.
  2. "LÊN CẤP!" appears.
  3. The level number slams in, and the confetti bursts.
  4. The reward slots pop in one after another, unhurried.
  5. The OK button fades in last, slowly.

## Lobby

Mockup: `ui-mockups/lobby.html`. Decided. The lobby screen is a 3D island, the dog kingdom, that the player can turn
round and bring nearer or further (pinch, wheel). From the furthest view a drag across the whole screen turns it 180 degrees; from the nearest, 120. Its tilt is fixed. Let go in
the middle of a turn, it runs on only a little and slows down by itself.

- **Layout**: currencies and the menu button at the top-right, player info at the bottom-left, the Battle button
  at the bottom-right. Cards, Quests and Achievements have no lobby button and are reached from
  the menu (see Menu). Daily things (daily gift, spin, chest, Truy Quét) are labels on island objects.
  The daily gift, the spin and Truy Quét show their label only while something is free to take there (a gift not yet
  taken, a free spin, a free run in a ring that is open), and carry no red dot: the label itself is the notice. A spin for an ad does
  not count. Without its label the building still opens its feature.
  A label stands over its object, never on it.
  The view goes only a tenth further out than it opens; near that limit the labels are their icons alone and the islanders are not there. The place chests are bought is called
  Chests, not Shop.
- **Tapping a building**: the castle opens the menu, the lucky wheel opens the wheel, the chest shop opens the
  chests, the ship at the pier opens the map, the lighthouse
  opens the daily gift, and the harbour lookout opens Truy Quét (with no ring open yet, a short message says which chapter opens it). The building squashes and glows
  under the finger and the feature opens at once; the camera stays where it is. A drag that starts on a building
  only rotates the island. Holding a building instead flies the camera to it and frames it, and opens nothing; only its
  own label stays up. A drag or zooming out draws the camera back, the island then seen from the side the camera was looking from, so it does not swing round. Mockup: `ui-mockups/island.html`.
- **Free gems**: each ad watched to the end gives 50 gems, up to 5 times a day. Opened from the "+" of the gems, not from the island.
- **The balloon** opens nothing and has no label for now; it will lead to another feature.
- **Mini games (later)**: each part of the island gets its own mini game, opened from the island.
  The first time a mini game is finished in a day it gives a fine gift (gems or energy); after that, only coins.
- **Player info**:
  - A round portrait with a gold rim, light on top and darker at the bottom. The rim is its own layer, so it can
    later be swapped for an avatar frame.
  - An orange name strip runs out to the right. Its left end is tucked under the portrait so no gap shows at the
    circle's curve, and it sits a little below the portrait's center.
  - The strip has two lines: the player name, then "LV n" with a thin XP bar, in the brown and with the
    gloss of the other panels. The XP
    number is not shown here; it is in the screen that opens from the avatar.
- **Under a popup** the controls stay where they are, in the lobby and in a battle: nothing slides away as it opens or back as it closes.
- **The "+"** is one green button wherever it leads to more of a thing: in a currency's slot, and large over the right end of the shard bar on a card's page, facing the cards at its left.
- **The "+" of a currency**: energy opens the energy popup, Dog Coin the popup that swaps gems for coins, gems the free gems.
  None of them opens the chests.
- **Battle button** (bottom-right, lifted a little off the bottom edge): a green button, 194x80. It always goes to
  the highest stage unlocked, so no arrow points the player to the next stage.
  - Top line, small (14px): the stage as chapter-stage ("2-12" = chapter 2, stage 12), with a small white dot on
    each side as decoration.
  - Below, large (34px): the crossed-swords icon (`icons/battle.svg`) then BATTLE, in white with a dark outline.
  - No energy cost on it: tapping it opens that stage's popup over the lobby, the same one as on the map.
- **Map button**: a blue icon button just above Battle, with the map icon (`icons/map.svg`) and the label MAP under
  it. It opens the [stage map](#stage-map) to pick another stage.

## Stage map

Mockup: `ui-mockups/stage-map.html`. A full-screen page: the chapters on a sheet at the left, the picked chapter's stages on a
ship's wheel at the right. Its flat look without outlines is for the map alone.

- **Chapters**: each a round stamp with its picture and colour, one under the other from side to side, joined by a dashed course
  to every chapter that opens after it. Two that open after the same one stand side by side in one row.
  Under it, the stars won out of all it has. Each chapter that comes next is a "?" with a lock. The header names the picked
  chapter and shows its stars.
- **Stages**: nine to a chapter, eight round the wheel and the boss in the middle. A stage won has the chapter's colour and
  its stars. The one to play is larger, cream with a rim in the chapter's colour and a dark number, with no stars. The rest are grey with a lock. The wheel stands with the stage to play at the top.
- **Turning the wheel**: a tap on a stage brings it to the top the short way round, and its popup opens the moment it gets there, while the wheel is still settling. The wheel is also turned
  by hand, held anywhere from the boss's edge out to the handles' ends; let go, the nearest stage comes to the top, and no popup opens.
- **The scene behind** goes by as if the wheel turned the ship: the other way, all the way round in one turn. The higher a thing is, the slower
  it goes and the longer it is in view: the sun two thirds of a turn, one island and one mountain at the horizon half of it, clouds in between
  by their height. Three layers of sea, the nearer the darker and the quicker. The sun goes almost level; its beams come from it, brightest near it, and
  the rail's shadows on the deck fall away from it.
- **Left alone the scene still moves**: clouds fly, each at its own speed, waves run, now and then a fish leaps and gulls cross. Turning adds to
  that. A cloud passing the sun covers its lower part, so that the sun looks out over it.
- **A chapter's light**: every chapter has the same scene, going on where it was, in its own light and colours, which fade over. A scene gives only a few colours (sky, sea, light,
  glow, beams) and whether it has sun or moon, and all the rest is worked out from them.
  How it is built: [MAP_SCENE.md](../art/MAP_SCENE.md).
- **The scenes by chapter**: 1 sun; 2 night, a crescent with soft rings, its path on the water, and stars; 3 rain, heavy clouds and now and then lightning; 4 rain by night;
  5 snow, lying on islands and rail; 6 snow by night; 7 a full moon, much brighter; 9 dusk, the sun low and large; 10 aurora in a sky without clouds;
  11 the land of fire, with a volcano and a burnt island of its own, smoke and sparks, no fish and no gulls. 8 and 12 are open.
- **The arrow** shows only when something led the player to a stage just opened. The wheel stands
  with that stage at the top. Where they asked for that very stage its popup is already open, the arrow at Battle, or no arrow when it can be skipped.
- **Stage popup** ("Stage info"): the chapter and the stage with its stars; its enemies, and how many rounds when more than one;
  what a battle or a skip costs stands beside the button's word (Skip has how many times under it, its letters shrinking to fit the button in any language); its rewards, the first win's until it is won, all of them in sight without scrolling. Tapping an item says its name and how likely it is; the chance is not written on it.
- **Skip**: one time or five, always these two; everything won is put together in one list. It takes three stars: until then the
  buttons are grey, and a tap says why.
- **Something new**, played once when the map is next opened: a new stage turns the wheel a notch, a little too far and
  back, and lights up; a new chapter's stamp lands where its "?" was, one after the other when several open at once.

## Truy Quét

Mockup: `ui-mockups/endless.html`. A full-screen page, its header showing gems: one wide row a ring, one under the other. Each row has three
zones that never overlap, and no words stand on the scene:

- **Left**: the chapter's stamp, its name, and the rounds cleared under it ("6/10").
- **Middle**: the chapter's map scene, standing still, in its light; the two sides are cut on the slant over it.
- **Right**: "Next" and the prizes of the next round to clear, over the buttons. A ring cleared to the end has a red "Hoàn thành" stamp, lying flat, where
  the prizes were.
- **Buttons**: Battle with the runs left ("Đánh 2/2"). With none left but ads, the buttons turn blue with the ad's mark in front and count the ads left;
  with neither, one grey button with the time to the reset. A ring cleared to the end has Skip in front of Battle: it takes a run the same way and shows
  what it gave at once.
- **Not open yet**: the scene dimmed, the chapter's side grey, a lock and "Xong chương N để mở" where the prizes go; a tap says it again.

## Short messages

Every short message that jumps up and goes by itself (such as why something cannot be done) looks and moves the
same on every screen: light words on a dark plate in the middle, rising in, gone after a moment. One at a time.

## Kingdom flags

Mockup: `ui-mockups/flags.html`. Flags are collectibles: the player unlocks more and picks which one flies. The
picked flag flies on the castle on the lobby island. All four mockup designs are kept as flags in the set; B (crown over a paw, orange over blue) is the default
every player starts with. How
flags are unlocked (shop, achievements, events) is not decided.

- Same look as the icons: a waving cloth on a brown pole with a gold top, a dark outline, flat colors from the UI
  palette, a light streak along the top edge.
- A flag must still read at castle-top size, so emblems stay big and simple.

## Lucky wheel

Mockup: `ui-mockups/wheel.html`. A full-screen page in the shared frame. One thing on it: a wheel that carries ten prize tiles round, as a big wheel at a fair carries its cars. The tiles
hang upright and swing as it gathers speed and stops; a bone at the top is the pointer, knocked by the bulbs on the rim.
Later the wheel moves to one side, to make room for a picture or other things.

- **Prizes**: gems, card shards, energy and random items, by the colour of the wheel's card ([GAME.md](GAME.md#vòng-quay-may-mắn)). No coins, no chests. A shard tile shows the card's stars, with the number before them when there are several. A random item's tile is a "?" in its
  tier's colour, and what it is shows when it is won; no tier is given that no open stage drops yet.
- **The button** is the wheel's heart: first the free spin (with how many are left, when there are two a day), then the video icon and the ad spins left (see Daily turns), then when they come back. A turn is spent only after a completed ad.
- **Thrown by hand** too, with the free turn. Without one the wheel only gives a little and comes back.
- **The prize** is settled and saved as the turn is spent; the wheel only shows it. The tile won jumps to the middle, stays a moment (a tap hurries it), then flies to where it is kept, and only then the number there changes. No result popup and no Claim.
- Keep the odds internal: no odds button, no percentages.

## Menu

Mockup: `ui-mockups/menu.html`. Decided.

- **Menu button**: it belongs to the screen, not to any page, like the back button. A blue icon button with the bone that stands
  at the heart of the menu (`ui-mockups/icons/menu-bone.svg`), at the far right of the top-right currency row, in the
  lobby and in full-screen pages. Show one red dot while any menu feature has a dot or positive count.
  Opening or closing the ring preserves the dot. Ignore notifications exclusive to the island.
- **Where a red dot stands**: always half on its button, its middle on the button's edge. This holds for every red dot in the game.
- **Cards' dot**: only while some card can go up a star or a color, never for a level.
- **Navigation popup**: tapping the menu button opens a popup over the current screen. The screen underneath does not move or
  resize. The popup holds buttons to the core features, laid on a circle around a bone in the center:
  - behind the buttons is a dark round band, a ring with a hollow middle, so the bone sits on the lighter center;
  - each button is a flat round disc, a little lighter than the band and with no border, with the feature's icon, its name
    over the disc's lower edge, and that feature's red dot or count half on the disc;
  - tapping a button opens that feature's full-screen page;
  - tapping outside the ring closes the popup; inside it only the buttons do anything.
- **Where it opens**: from the menu button, in that corner of the screen, growing out of the button; from the lobby's
  castle, in the middle of the screen.
- **Opening animation**: the band grows in, all buttons pop out from the center together, and the bone spins in
  while scaling up. The bone stops spinning when the buttons finish (0.35 s), and it stops lying horizontal.
- **Ring layout**: Cards at the top, the Bag at the bottom, Quests at lower right and Achievements at lower left.
  Reserve the two positions left as empty, non-interactive circles without labels or badges.
- **Bag** (`ui-mockups/bag.html`): a full-screen page. One plain scrolling list of the items held, on the same
  tile as everywhere (see Reward slot), each with its count; one without a picture yet shows its name. At the left, the order: the default (the lowest tier first) or by amount; no filter. A tap on an item opens the item popup.
- **Item popup** ("Equipment"): the one place that tells about an item, opened from the bag, from an item a card is missing and from the map. How many are held, what it gives, the stages that drop it with "Go",
  and what it is made of with Craft. It does not list the cards that need it: gear is put in on the card's own page. A tap on a part, held or not, goes on to that part in the same popup.
  The way to it always stands at the top as a chain of small flat icons, the item itself the first; a tap on one goes back to it. A part crafted leads back to what it is for. The popup keeps one size whatever it shows.
- **Icons**: `ui-mockups/icons/menu-*.svg`.
- **Header**: one header for the lobby and every full-screen page, its title of one size on all: the resources and the menu button never change or move when a page
  comes or goes, only what is under them does. A page gives it its title and says which currencies show; the others are hidden (the map shows energy alone). Over the lobby it has no band.
  Every currency slot at the top-right has the same fixed size, however long its number.
- **Opening a full-screen page**: what is in it comes up a tenth too large and settles to its size in a quarter of a second, fast at first
  and slower and slower. The header, the back button and the menu button stand still. Closing has no effect.
- **Opening a popup window**: every one the same: it grows from a little too small to its size, a touch past it and back, in a
  quarter of a second.
- **Back button**: one button that belongs to the screen, not to any page: the same one, in the same place, over every
  full-screen page. It is glued to the bottom-right corner, with only its top-left corner rounded and no edge at its
  foot. It closes the page on top and nothing else: the page under it is there as it was left, with no opening effect. Its icon is a
  U-turn arrow (`ui-mockups/icons/back.svg`): it goes right, curves down, and comes back left.
- Watch out: the lobby's Battle button is also at the bottom-right. Repeated back taps can land on Battle once the
  player reaches the lobby.

## Daily gift

- A full-screen page. The board shows every day of the round as a picture and an amount, no words: claimed days carry a
  green tick, missed days fade, today is lit, a great chest has its own colour.
- Beside the board: today's gift large with Claim under it, or a tick and the time to the next gift once claimed;
  below it the featured card of the round with its shards.

## Daily quests and achievements

Mockups: `ui-mockups/quests.html` and `ui-mockups/achievements.html`.

- Swipe vertically anywhere on a row to scroll the list with inertia. A drag starting on Claim must
  scroll without collecting the reward. Keep taps on Claim responsive.

- Daily quests use a vertically scrolling two-column grid. Keep the completed count, time
  until local midnight and back button fixed. Count completed tasks even before their rewards are claimed.
- Provisional playtest targets are eight fixed quests a day, all achievable in 15–20 minutes of ordinary play.
  Log in, open one chest, spin once, play three battles, win once, defeat 30 cats, play 20 cards and finish
  two battles with an admiral. One battle can advance several quests. Replaying old stages counts.
- Each daily quest has its own reward. There are no extra completion milestones. Reward amounts are provisional.
  Check that a free spin is available daily and no quest requires a purchase, ad, specific card
  or new stage. Test whether the admiral task feels redundant with playing three battles.
- Achievements use a scrolling list with filters for journey, collection, battles and upgrades. Track player level
  separately from campaign stage. Count unique owned cards separately from shards.
- Show only the current objective, progress toward that objective and the reward. The badge number is the
  number of milestones already claimed. Leave it blank before the first claim. Never show the total number
  of tiers, future targets or a maximum rank. Claiming advances one milestone and preserves lifetime progress.
- Put claimable rewards first, ongoing tasks next and finished entries last. Use a green Claim button
  only when the player can collect a reward. A claimed reward flies from its row to its count at the top right. The menu dot clears once no feature has an action available.

## Combat HUD

Demo: [combat.html](../ui-mockups/combat.html). The middle stays clear for the battle, and the controls stay inside the safe area.

- **Fight**: one big button, bottom right, that says only Fight. Green with a gold rim, a face of its own. It leaves to the right as the battle starts, and the admiral's skill, a round portrait, takes its corner.
- **Round**: a small tab of dark, see-through glass on the top edge: "Round 2/3" in one line and one look, a thin bar for each round under it. Rounds won are solid gold; the one being fought is a little longer and blinks between empty and gold; those to come are faint. It is let down while drawing up and drawn in during the fight. A battle of one round has none.
- **Pause**: top right. **×1/×2**: to its left, only during the fight, lit yellow at ×2. Both are flat, with no button face. Each battle starts at ×1.
- **Troop cards**: the card faces, small, standing up out of the screen's bottom edge with no board or frame, on a dark shade that thins out just over them. A long row runs off the left edge and fades before Fight. They go below the screen, shade and all, during the fight.
- **Squares**: nothing marks them until a troop is held. Then they are see-through cream tiles with round corners, the suggested row a step brighter, not more. The one aimed at is solid gold and breathes.
- **Room**: the number painted on the deck lies over the squares and under the troops, cream; gold when the ship is full and a troop is held; red only when a drop is refused.

Pause is a popup titled with the chapter's name and the stage ("Bến Cá · Màn 5"), the game's first battle, which has none, with Settings. It holds the settings (the camera following skills on or off, graphics **high or low**, anti-aliasing being one
of the things they differ in), then Leave and Restart. The X closes it and the battle goes on, so there is no
Resume button. Restart begins the battle again from its first round. Leave asks once more and says nothing is given for it. The first
battle cannot be left.
Each setting has an icon before its name. One that is on or off is a block that slides, green when on; one with two values shows both in one frame, the one that holds lit green.

## Choosing admirals

Battle in the lobby opens the furthest stage's popup; Battle in a stage's popup goes into the battle. There is no deck to
pick: the troops are chosen while drawing up. Only the admiral is chosen, one for a battle, in two places:

- His card's own page: a button beside LEVEL UP. On the one chosen it is grey and says so.
- A popup opened from the stage's popup: the one chosen on top, those staying home in a row under him that scrolls sideways. Tap one of them and he goes instead.
- Every change is kept at once.

## Cards page (deck list)

Mockup: `ui-mockups/deck.html`.

- Full-screen page: title THẺ, currencies and the menu button in the header, the corner back button.
- **One scrolling list** with room for controls on the left. The right margin keeps
  the list clear of the back button; the list runs down to the bottom edge. No frame or border around it.
- **Two sections** with left-aligned headings followed by a small diamond and a thin horizontal rule. Keep the headings flat, without a button frame or totals.
  - **Admirals** (Đô đốc) in their own row at the top, on a slightly darker band, the chosen one always first.
  - **Cards** (Thẻ bài) below.
- Grid view fits six cards per row. List view fits two per row. Use a square portrait with a colored rim,
  grade code or lock on the bottom right. Place the name, level,
  gold rank dots and shard progress beside the portrait.
- **Locked cards** sit at the end of their section, greyed. They show their start
  star(s) like an owned card, and a shard bar `have/need` at the bottom, where need is the start star's entry in
  the star table (PROGRESSION.md, e.g. 0/50 for a 3★ start). With enough shards the bar becomes an UNLOCK Invite button. A locked card with 0 shards is not shown at all.
  A gold padlock icon (`icons/lock.svg`) sits in the middle, in color over the greyed picture.
- **Default order** in both sections: owned cards by rank, then color (sub-step counts: B1 above B), then level,
  highest first. Locked cards follow, the one with the fewest shards still missing first.
- The admiral chosen for battle wears a green tag on the top edge of his card.
- Left controls show the default order and grid/list buttons. No filter.
  Keep the selected layout highlighted in gold and remember the selection on return.
- The list scrolls by drag with momentum, like a finger swipe.

## Card celebrations and battle results

Approved designs in [Card celebrations](../UI_HUB.html#celebrations) and [Battle results](../UI_HUB.html#results).
The HTML previews are the visual reference for all five states.

- Results list only what the battle gave. A new player level and its gifts appear only in the level-up popup. After a win it opens over the results as soon as the last reward has landed; otherwise (a defeat, or the player left before it came) the lobby shows it.
- The "level opened" button leads to the map with that level's popup already open and an arrow at its Battle button. After a win that opens several chapters, the map alone: the player picks. The Back button opens the map alone.
- Card ranks use round gold dots. Show only the earned dots. Unlock reveals the portrait, type, name and starting rank.
  Rank Up adds one glowing dot to the existing row.
- Promotion keeps a single card centered. Light travels upward across the frame, replacing the previous
  grade color and code in place. The portrait stays still during the change.
- Victory shows three dim five-pointed star slots immediately for every score. Animate only the earned
  gold stars over those slots, from left to right. Show first-win rewards or replay rewards and
  indicate the newly opened stage when applicable: that is a button, which opens the map turned to the new stage. Place Replay beside Back, which leads to the stage map (after the very first battle, to the island), and show the stage's energy
  cost inside Replay. Keep current and maximum energy at the top right. If short, open the refill popup.
  The HTML demo simulates a repeat win. In battle the energy charge happens only on victory.
- A lost battle, except a boss's, has no Defeat title: the admiral speaks first, then the same content shows over the
  battlefield, with the admiral still in view above it.
- Defeat shows earned rewards and one recommended card with its portrait, name and action. Equip and
  Promote open Gear. Level Up and Rank Up open Level. Opening the popup never spends resources or
  changes the card. Back returns to the same defeat screen. For a chest it shows the chest instead, and leads home: a chest
  won and not opened opens at once, else the chest shop. Both results offer Back and Replay in the
  same positions, with identical energy checks. A defeat costs no energy.

## Card detail

Mockup: `ui-mockups/card-detail.html`. Decided. Opened by tapping a card.

- Side arrows follow the visible collection order at the time the page opens. Hide the previous arrow
  on the first card and the next arrow on the last. Keep the selected tab when switching cards.
- Tapping Level Up buys one level. Holding repeats after 400 ms, then every 160 ms. Check cost and
  player level each time. Stop on release, drag off, navigation, cap or insufficient coins. Running out of
  coins during a hold leaves the player on the current card.
- **Header**: the card's name as the page title, followed by a tag for a card never played (passive, or at home).
- **Red dot**: a card that can be unlocked, or go up a star or a color, carries it on its corner in the Cards page; inside, so does the
  Gear tab while the color can go up.
- **Screen shape**: the panel keeps its size by the right edge, the model stays in the middle of what is left; on a very
  wide screen the two stay together in the middle.
- **Background**: the whole page under the header takes the card's color grade (light around the model, deeper at
  the edges), so the model side and the info side are one scene, with no divider. It need not be the grade's exact
  color: clear and easy to look at comes first. The white grade uses grey.
- **Left half**:
  - The unit's 3D model, no pedestal, draggable to rotate, with no hint text. A tap has it show one of its own moves at
    random: walk, attack, cast, land a fish; never being hurt or dying. Seen a little
    from above. Every character stands on the same spot, as big against the others as in battle, never fitted one by one; the biggest fills the room between the header and the stars. The light is
    soft and mostly ambient, with no hard shadow, whatever scene is behind. A card without a model
    shows its 2D art (the picture inside the card, not the whole card) in the same spot; nothing else changes.
  - The 170 × 28 shard bar uses the shared 40 × 40 paw card icon over its square left edge. Only the right end is rounded.
  - A green + to the right of the bar opens the stages that give this card's shards, shown as FIND shows an item's: a tap
    on one, then Go, leads to it. Here and for an item, a stage not open yet is never told of. With no such stage open it shows a chest and a button to
    the chest shop. No + at the top star.
  - **Color grade** (B1, G...): a big slim code (Quicksand) in white, half transparent, low in the bottom-right of
    the model side, behind everything; the model, bars and panel overlap it.
  - **Rank**, anchored at the bottom: the earned stars only (never empty placeholders, so the max rank stays
    hidden), then the shard bar `shards / needed`, or MAX. With enough shards a RANK UP button appears (UNLOCK
    for a locked card).
- **Right half**: a panel with two tabs, LEVEL and GEAR, same fixed width, text only. The selected tab opens into
  the panel (no line under it).
  - **Level tab**: one frame with the card's picture on the left and, on its right, the current level over a short
    funny line of the card's life, not what it does; then the current stats. A unit that fights has health and power as
    numbers (power is what its blows and its skill go by; items and team perks say power too), attack speed as a bare number with no unit, and range as a number, in squares of the board; then armor and magic resist, at 0 too, and for one with a skill
    the extra mana it gains, in percent with no plus. They stand in one frame, two to a line, each its icon at the left and its number at the right with no name: a tap on one raises a small bubble that says it in full, name, number and unit ("Range in squares: 1", "Mana gained +3%"), and under it, for attack speed how long one blow takes ("One blow every 1.6 seconds"), for armor and magic resist how much of that damage it takes off, in whole percent; its point down on the icon and number, which do not shrink under the finger. An admiral has his skills there instead, each a title
    and a few words with no numbers of damage or time ("Commander skill: summons 2 hounds"); what a color has unlocked
    (blue: 3 hounds) has its line too. Only what the card has now is shown, never what a later color or star will bring; a card not unlocked yet shows no stats and has no tabs. Under a troop's stats, its skill and its passives, each in a few words, titled by the color it opened at and what it is ("Green - Skill", "Blue - Passive"), a skill's with the mana icon and "start/full" mana at the right end of that line (10/50), the earliest first; a skill's damage is told as the real number it comes to with the card's power now, so it grows with it; what a skill gains at a later color is a line of its own. A card that is no troop has what it does under the stats.
    No next level, no "+gain" numbers: on LEVEL UP the level and each number that grew run up from the old to the new, green and jumping, then settle. This part scrolls when too long; the LEVEL UP button (Dog Coin price) stays
    at the bottom, not full width, the only button there; on an admiral's page the button to choose him stands beside it.
  - **At the player's level**: the button turns grey but stays tappable; a tap shows a bubble "Card level can't
    exceed player level". "Max level" is only for the game's real cap.
  - **Gear tab**: 4 item slots, each the item's tile (see Reward slot). An item not yet in: the slot is
    covered by a dark veil with, centered on it, a flat light "+" and EQUIP when the player has it, or a flat light
    arrow and FIND when not. FIND shows the item and the two furthest stages open that drop it, as circles; a tap on a
    circle raises a small "Go" over it, which opens that stage's popup right over this one, with no map, the item marked among the rewards; closed, this one is there again. Tap EQUIP to put it in. A tap on an item already in raises a small bubble over it: its name, then what it adds, a line for each number. No auto-equip button. With all 4 in, a PROMOTE button appears
    at the bottom.
- **RANK UP and PROMOTE** use the Invite button (see Buttons).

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
  rather than windowed popups. This is the direction to research for this game. The back button itself is decided
  (see Menu).
- **Battle is a separate scene from the lobby.** Loading the battle additively over the lobby is an option to
  evaluate, so the lobby's screens survive a battle.

Today, lobby and battle share one scene. Going Home after a battle reloads the whole scene
(`CardBattleMatch.Restart`), which drops every open screen.

Open questions:
- Which features are full-screen pages and which stay popups. In particular, whether color upgrade and crafting
  are pages of their own or parts of the card page.
- Whether the chain is restored after a lost or abandoned battle, not only a finished one.
- Whether to load the battle additively, and what that changes (cameras, input, lighting, DI scopes, refreshing
  screens that were hidden).
