❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>The plan of IMGEDTR, the Image Editor</h1>

</div>

This plan is from 2026-12-30 and called the editor PCTREDTR then. **Built so far:** the library, the command that copies a picture, and the editor, which shows every picture, copies it into a game, and since 27.1.0.20 changes its colors. 27.1.0.21 added 26 pictures for a village, 27.1.0.22 the map for fences and walls, 27.1.0.23 pictures of your own with the New tab, and 27.1.0.24 the cartridge, the download and a manual with pictures. All seven steps are done. [Its manual](../../editors/IMGEDTR/docs/man/README.md) says what it can do. What is below and not in the manual was not built. In it, "I" is Claude and "you" is csb.

| CONTENTS |
|---|
| [In short](#in-short) |
| [What the first version can do](#what-the-first-version-can-do) |
| [How it could look](#how-it-could-look) |
| [The pictures we already have](#the-pictures-we-already-have) |
| [Tags and the Reserved tab](#tags-and-the-reserved-tab) |
| [How pieces that belong together work](#how-pieces-that-belong-together-work) |
| [How an AI making a game finds and copies pictures](#how-an-ai-making-a-game-finds-and-copies-pictures) |
| [How each new game adds its art](#how-each-new-game-adds-its-art) |
| [A whole theme overnight](#a-whole-theme-overnight) |
| [The three styles](#the-three-styles) |
| [Steps](#steps) |
| [What csb decided](#what-csb-decided) |

***

## In short

- A library of pictures that any game can copy, and an editor to look through it, change colors and copy.
- The library began with **161 pictures we already had** and has 187 now. [This page](../man/Pictures.md) shows them all.
- **All steps are done** since 2027-01-01. [The editors](systems/Editors.md) has what was decided in it.
- **7 steps, about 11 hours** (9 to 13).
- Later you can ask for a whole theme overnight, such as "add city pictures".
- It is part of [the foundation round](Plan.md#the-foundation-round): step 1 is step F11, the command of step 3 comes next as F18a, and steps 2 to 7 are F17 to F22. F19b, a step that fills the gaps of the library, comes before step 5. [Chapter 3 there](Plan.md#3-the-steps) wins where the two differ.

## What the first version can do

| You can | Details |
|---|---|
| Browse | Cards in kinds (people, animals, houses, plants, fences, things, ground, far away). Search, and filter by tags. Tabs for Reserved and New |
| Look | Figures move. A person stands beside a picture to show its size |
| Change colors | Roof, walls, wood and so on. The picture is drawn again with the new colors, so shading stays clean |
| Try a fence | Draw on a small map, and the right pieces appear |
| Copy into a game | A button, or one command. Nothing of the game's is replaced without asking |
| Add your own | Drop in a PNG and give it a name and a kind |

**Not in it:** painting dot by dot (a button opens the folder, for your own paint program), 3D models, and drawing new pictures from a description.

**Size:** you choose how large a game shows a picture. Drawing the same house with more or fewer dots is not in the first version.

**Colors** work for pictures made from our text recipes, which is most of them. Marble Run's cartoon pictures are made by code, and your own PNGs have no recipe, so their colors stay as they are at first.

## How it could look

These pictures are mock-ups from before anything was built. The library looks a little different now: the filters are on the left, and the chosen picture is beside the cards.

![The library: kinds of images on the left, and cards with a house, a fence, trees, people and animals](imgedtr/IMGEDTR-1-Library.png)

![One image: its colors, and a person beside it who shows its size](imgedtr/IMGEDTR-2-Picture.png)

![A set: a fence whose pieces join on a small map](imgedtr/IMGEDTR-3-Set.png)

![Copying an image into a game](imgedtr/IMGEDTR-4-Copy.png)

## The pictures we already have

Counted by name, each once, even where several games have a copy. This was the beginning. Step F19b added 6 in pixel art and 20 cartoons: 6 houses, 6 fences and walls, 4 plants, 9 things and a ground.

| Kind | Pixel art | Cartoon |
|---|---|---|
| People | 9 | 5 |
| Animals and creatures | 8 | 7 |
| Houses | 2 | 0 |
| Plants | 21 | 7 |
| Fences | 1 | 0 |
| Things | 35 | 30 |
| Ground and walls | 7 | 21 |
| Far away | 2 | 0 |
| **Reserved** | 4 | 2 |
| **Together** | **89** | **72** |

Left out for now: marks and frames on screen, cards, and the large painted scenes and people of Call a Spade and Well, Spoken.

## Tags and the Reserved tab

Each picture has several tags:

| Tag | Examples |
|---|---|
| Kind | house, plant, animal, person |
| Theme | village, forest, burrow, later city |
| Style | pixel art, cartoon, realistic |
| View | from above, from the side |
| Game it comes from | Deep Sett, Spadework |
| Special | Reserved, New |

**Reserved** pictures, such as the heroine and the giant badger, are in the library with a tab of their own. An AI making a game never picks one by itself, only when you ask for it by name or ask for reserved pictures.

## How pieces that belong together work

A **set** is one card with several pieces, and each piece has a role: across, up and down, corner, end, gate shut, gate open. [`Shvlchck.MapViews`](systems/Levels.md) has the part that looks at a tile's neighbors and picks the piece. IMGEDTR uses that same part, so the small map shows what the game will show. It is there since 27.1.0.22, behind **Try it on a map**.

The wooden fence was the one full set to start with. Since 27.1.0.21 there are seven: a wooden fence, a hedge and a low wall in both styles, and a high wall with gateways as a cartoon.

## How an AI making a game finds and copies pictures

It works like the effects library:

- `pictures` lists every picture with one sentence, its style, view and size.
- `pictures <name> <game folder>` copies it, with its pieces, into the game's data, and says how to show it. `--replace` is needed to overwrite, and `--reserved` for our main characters. It is there since 27.1.0.13.
- One documentation page shows a small image of every picture.
- The prompt for a new game gets a part "Choosing pictures": look in the library first, leave reserved pictures alone unless asked, and draw your own only if nothing fits.

A game gets only what it copies, so it stays small, and players can still change the files.

## How each new game adds its art

With a game's last step, the pictures other games could use go into the library, each with its recipe and a card (name, sentence, kind, style, view). Main characters go in as Reserved. Story scenes stay in their game. A test checks that every library picture has a card and still draws the same, and the rule goes into the agent files.

ActionRoguelite was first, in step 1. [The guide for developers](DEVELOPMENT.md#the-library-of-pictures) has the steps, and [the picture agent](../../.github/agents/SHVLCHCK-Pictures.agent.md) the rules.

## A whole theme overnight

You can do this once steps 1 to 3 are built. Sorting inside the editor comes with step 6.

1. **You say** something like "add city pictures", with any wishes (modern or old, which style, things you must have).
2. **I choose a list** and draw it: for a city, houses, shops, street lamps, benches, a car, a fountain, road pieces. About 25 still pictures, as cartoons first unless you say otherwise. Moving people take much longer, so they are only drawn if you ask.
3. **In the morning** you get one sheet showing all of them, and they are on the **New** tab, tagged "city".
4. **You sort them:** Keep, Redo (with a few words, such as "roof too bright") or Remove. Nothing you remove affects a game that already copied it.

The words of **Redo** are written in `"redo"` on the picture's `card.json`, and nowhere else. The next AI finds them with `git grep "\"redo\"" editors/IMGEDTR/src/data/pictures`, draws the picture again, and removes the line. The picture stays new until you keep it.

The village of step F19b was the first theme: 26 still pictures. Most of its time went into teaching the program to draw cartoons for a flat map, which the next theme does not need again.

## The three styles

Unlike an effect in SFXEDTR, a picture has to be drawn again for each style. One card holds up to three, and shows which ones exist.

| Style | At the start | Later |
|---|---|---|
| Pixel art | 89 pictures | 95 now. Grows with each game |
| Cartoon | 72 pictures: 64 from ActionRoguelite and 8 from Marble Run | 92 now, with a village seen from above. **Comes first when more is drawn** |
| Realistic | None | Last. Wood, stone and ground should work when drawn by code; people and animals probably won't, so bring your own |

## Steps

Times are building time, estimated from the SFXEDTR steps. Each step is its own commit.

| Step | What you see at the end | Model, effort | Hours |
|---|---|---|---|
| 1. Collect the library. **Done** | A page with an image of every picture, and the `pictures` command listing them | Opus 5.6, high | 2 |
| 2. The editor opens. **Done** | The Library page with cards, tags, the Reserved tab, search and moving figures. **You judge the look** | Opus 5.6, medium | 1.5 |
| 3. Copy into a game. **Done** | The button and the command put pictures into a game that then shows them. The AI pages are written | Sonnet 5.6, high | 1 |
| 4. Change colors. **Done** | Recolor a house, see it beside a person, save it as a new one | Opus 5.6, high | 2 |
| 5. Sets and the map. **Done** | Draw a fenced yard with gates, on any ground | Opus 5.6, medium | 1.5 |
| 6. Your own and new pictures. **Done** | Drop in a PNG and it is in the library. The New tab, with Keep, Redo and Remove | Sonnet 5.6, medium | 1.25 |
| 7. Finish | **Done.** Manual, cartridge on the shelf, Windows download, website. The download is published with the release of step 151 | Opus 5.6, medium | 1.5 |
| **Total** | | | **about 11** |

## What csb decided

1. Start with the pictures we have. Add themes later, overnight, when you ask.
2. Everything goes in. The heroine, the honey badger and the Landlord are tagged Reserved, with their own tab. They stay so for now (2027-01-01).
3. The large scenes, their people and the cards stay out for now.
4. When more pictures are drawn, cartoons come first (2027-01-01).
5. The next version on `main` comes with IMGEDTR, at the end of the round (2027-01-01).

***

❰ [Back to repository main page](../../README.md)
