❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>New games</h1>

</div>

A new game begins nearly empty. It takes the places that it needs from Common Ground, where everything is a block, a line or a plain sound, and puts real pictures and sounds in their place. Four commands do that: `new`, `add`, `placeholders` and `swap`.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Placeholders` | Draws blocks, plain fights, plain cards, plain rooms and plain worlds | The libraries of what it draws |
| `tools/Shvlchck.Cli` | The commands. `New/` has `new`, `Places/` has `add`, and `StandIns/` has `placeholders` and `swap` | |
| `tools/Shvlchck.PictureLibrary/StandIns` | Finds stand-ins and swaps them, for the commands and for IMGEDTR | |
| `games/Blank` | The nearly empty game that `new` copies. It is a real game with tests of its own | |

## Public names

- **For every game:** `PlaceholderPainters`, which loads each painter when a place first asks for it
- **Maps and things:** `BlockPainter`, `BlocksLook`
- **Fights:** `FightPainter`. Its `DrawPicture` draws those who have a real picture already
- **Cards:** `PlainCards`, `CardsLook`
- **Rooms in 3D:** `RoomPainter`, `RoomsLook`, `ShownRoom`
- **Open worlds in 3D:** `WorldPainter`, `WorldsLook`, `BlockWorld`, `BlockWorldSettings`, `WorldBlock`, `RoadWorld`, `RoadSurface`

`WalkingPicture` in [MapViews](Levels.md) shows a person of the library who stands and walks. It is the first thing that takes the place of a block.

## Decisions that hold

**The stand-ins**

- **The painters are a library, and their colors are data of the game.** Every game with a place of Common Ground needs them, so they are a system. The files `placeholder_blocks.json`, `placeholder_cards.json`, `placeholder_rooms.json` and `placeholder_worlds.json` are in the game, and their schemas in `schemas/`.
- **One library and not five.** It refers to many others, but an exported game keeps only what it uses.
- **A painter is loaded when it is first needed,** so a game without rooms in 3D needs no file for them.

**The nearly empty game**

- **`games/Blank` is built, tested and played like any other game,** with every extra in it. Marks in its files say what belongs to which extra, and `new` takes out what nobody asked for. So no template can go wrong unseen.
- **`ISpace`, `SpaceTools`, `SpaceEntry`, `GameFlow` and `MenusFile` are in each game and not in the engine,** because a game changes them as it grows. The first three are the same in Blank and Common Ground, and a test compares them.
- **The title screen has one line for each place,** and with more than four a line that turns the page.

**`add`**

- **No list says what a place needs.** `PlaceNeeds` finds it in the code and the data each time: files, schemas, sounds, actions and tests. A new place in `SpaceList` can be copied at once, and a test builds it.
- **All or nothing.** `FileChanges` in Core undoes everything after an error.
- **What is there already stays.** Shared files and keys keep the version of the game. Files of the place itself are replaced only with `--replace`.

**`placeholders` and `swap`**

- **There are two kinds of stand-ins.** A file has a name that begins with `placeholder_`. A block has no file, so the line of code that draws it is named, with the part of the guide that shows a picture there.
- **Lines that only mark something do not count,** such as a grid, a ring or the health above a head.
- **IMGEDTR swaps with the same code,** for stand-ins that are pictures. [The editors](Editors.md) has the decisions.
- **`swap` changes the name in the code, the data and the tests,** deletes the old files, and refuses a picture without a movement that the game uses.
- **Files with only numbers and texts need no swap.** They are named at the end of the list.

## What is still weak

- A place is a working example and not half a game. To join two places into one, somebody has to move code.
- The red blocks, walls and doors need a picture each, with a few lines of code. `swap` cannot do that.
- `swap` takes pictures of the library and single files, but no whole set, such as walls for a map.

## Read next

- [Take places from Common Ground](../../man/AI-Guide.md#take-places-from-common-ground) and [A picture instead of a block](../../man/AI-Guide.md#a-picture-instead-of-a-block) in the guide, and [the commands](../../man/Command-Line.md)
- [The rules for these parts](../../../.github/agents/SHVLCHCK-Spaces.agent.md)

**History:** step 142.

***

❰ [Back to the engine design](../Engine-Design.md)
