❰ [Back to repository main page](../README.md)

<div align="center">

  <img src="../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Troubleshooting</h1>

</div>

Errors from the engine start with a code. Find the code here to see what to do. The commands below are for games in the engine's folder. In a game with [a folder of its own](man/README.md#where-a-game-can-be), write `dotnet run --project engine -- export .` instead, and the other commands in the same way. An exported game shows the same error in a message, below a text for the player.

If `new` gives you an empty play screen, it worked. [Add a place](man/Command-Line.md#add) to try a fight or a race. To play the ball game, [start Starter](../games/Starter/docs/man/README.md#start-the-game).

If [swap](man/Command-Line.md#swap) cannot find a block, run [placeholders](man/Command-Line.md#placeholders). When it gives a line that draws the block, follow [A picture instead of a block](man/AI-Guide.md#a-picture-instead-of-a-block). Only a stand-in with a file can be swapped.

If saves seem to be missing after moving a game, check **Settings** and **Open the save folder** first. A [portable game](man/Exporting.md#a-game-that-can-be-taken-along) needs its `data` folder beside the program. If it cannot write there, it can open the files in your own folder instead. Close the game and move both the program and `data` to a folder you can write to.

If a game says that it does not use [a file you changed](man/Exporting.md#files-that-players-can-change), the message names the file and what is wrong. Correct it and start the game again, or delete it to have the original back.

If an exported game no longer shows [the engine's intro](man/Exporting.md#show-the-engines-intro), it was probably closed by force or crashed while the intro played. It then leaves the intro out until its `version` changes. To see it again at once, delete `engine-intro-running.txt` in the folder that **Open the save folder** shows.

If the export says that the video decoders are not published yet, [check what the build needs](man/Command-Line.md#decoders) and run `dotnet run --project tools/Shvlchck.Cli -- decoders --build` in the engine's folder, or take the line `engineIntro` out of the game's `game.json`.

| Code | Meaning | What to do |
|---|---|---|
| `SHV1001` | SDL3 has not been downloaded, or its library is not next to the program | Run `dotnet run --project tools/Shvlchck.Cli -- setup` from the repository folder, then build again. For a game with a folder of its own, the message has the right command |
| `SHV1002` | The SDL3 library is a version the engine was not made for | Run the same setup command, then build again |
| `SHV1003` | SDL3 could not start or could not open a window | Read the reason at the end of the message. It comes from SDL3 |
| `SHV1004` | A program was compiled for export, but the SDL3 library that gets built into it is missing | Use the export command, which builds the library first: `dotnet run --project tools/Shvlchck.Cli -- export games/Starter` |
| `SHV1005` | A program was compiled for export without its data | Use the export command, which packs the data first: `dotnet run --project tools/Shvlchck.Cli -- export games/Starter` |
| `SHV1006` | The engine is not where a game with a folder of its own looks for it. It was moved, has another place on this computer, or is too old for the game | Write the path of the engine's folder, the one with `Shvlchck.slnx`, in the file `engine-folder.txt` of the game. Nothing else has to change |
| `SHV1007` | A game with a folder of its own has a `ProjectReference` to a project of the engine. Building that would write into the engine's folder | Take the line out of the `.csproj` file that the message names. The game already has all of the engine's libraries |
| `SHV2001` | No suitable graphics card was found | The engine needs Direct3D 12 on Windows or Metal on macOS. Update the graphics driver |
| `SHV2002` | Drawing failed while the game was running | Read the reason at the end of the message. A graphics driver that crashed or was updated can cause this |
| `SHV2003` | A picture could not be read, because it is damaged, is not really a PNG or JPG file, or is a kind of JPG that the engine does not read, such as a progressive one | The message names the picture and the problem. Open it in a paint program and save it as a PNG, or as a JPG without "progressive". Changing only the file's name does not turn it into another kind |
| `SHV2004` | A text has a character that its font does not have | The message names the character and the font. Use another character, or add it to the font's picture and JSON file |
| `SHV2005` | A font's JSON file has a mistake that the check command cannot find, or a `.ttf` file is damaged or is another kind of font | For a JSON file, the message names the character. Either it is outside the font's picture, or an entry has more than one character. Correct it in the JSON file. In place of a damaged `.ttf` file, use a TrueType font. Fonts that end in `.otf` have another kind of letters, also when they are renamed |
| `SHV2006` | A warning: the game wants smooth edges, but the graphics card cannot keep four samples for each pixel | Nothing has to be done. The game goes on, and its 3D shapes have small steps along their edges. Updating the graphics driver may help |
| `SHV2007` | The file with the pieces of a picture does not have the piece that the game asks for, or a piece reaches outside of the picture | The message lists the pieces that there are. Correct the name, or copy the picture and its file again with `--replace`. See [Pictures from the library](man/AI-Guide.md#pictures-from-the-library) |
| `SHV2008` | The file with the looks of living pictures does not have the look or shine that the game asks for, or a picture has more than 4 glowing eyes | The message lists the names that there are. Correct the name in the game or in the file. See [A picture that lives](man/AI-Guide.md#a-picture-that-lives) |
| `SHV2009` | A file with signs does not have the sign that the game asks for, or the outline of a sign cannot be read | The message names the sign, and lists the signs that there are or says what is wrong with the outline. See [Metal, stone, gems and signs](man/AI-Guide.md#metal-stone-gems-and-signs) |
| `SHV3001` | A data file has mistakes | The message lists each one with its file, its line and how to fix it. The check command does the same for all files at once: `dotnet run --project tools/Shvlchck.Cli -- check games/Starter` |
| `SHV3002` | A data file does not exist, or its name has other upper and lower case letters | Rename the file, or correct the name where it is used. The names must match exactly on every system |
| `SHV3003` | A name cannot be used for a data file | Use only lowercase letters, digits, hyphens and dots, with `/` between folders, such as `art/red-ball.png`. The name of a file can also begin with `placeholder_` |
| `SHV3004` | A pack is damaged, or was made for another version of the engine | Players should download the game again. If you made the pack, export the game again |
| `SHV3005` | The data folder or the pack does not exist | Put a `data` folder with a `game.json` next to the game's project, then build again |
| `SHV3006` | A player's settings or save could not be read or written | The message names the file and the reason. A damaged file is never deleted. When a new one is written, the old one is kept with `.unreadable` after its name |
| `SHV3007` | An effect could not be saved, or not be copied into a game | The message names the file and the reason. The old file is still as it was. Close other programs that use it, and check that writing is allowed there |
| `SHV3008` | A data file of a game has a mistake that only the game's own code can find, such as a map without the mark at which somebody begins, or a name that none of its other files has. `check` does not find it | The message names the file and says how to correct it. Code of a game throws it with [`DataMistake.In`](man/AI-Guide.md#files-that-players-change) |
| `SHV4001` | The game's code asked for an action that its `data/input.json` does not have | The message lists the actions that exist. Add the action to the file, or correct its name in the code |
| `SHV4002` | A recording of a game could not be read, written or played | The message names the file and the reason. A recording works only with the simulation speed it was made at |
| `SHV4003` | A script with written input has a mistake | The message names the line and what is allowed there. [The guide for AI models](man/AI-Guide.md#play-without-a-window) shows every instruction |
| `SHV4004` | A file that was dragged onto the window could not be read. It is gone, a folder or larger than 64 MB, or another program locks it | The message names the file and the reason. A game should catch this error and tell the player |
| `SHV4005` | A file that the player chose in a window of the system could not be read or written. It is gone or larger than 64 MB, another program locks it, the disk is full, or writing is not allowed there | The message names the file and the reason. A program should catch this error and tell the player |
| `SHV5001` | A sound could not be read, because it is damaged, is not an uncompressed WAV file or has impossible loop points | The message names the sound and the problem. Open it in a sound program, then save it as WAV with 16 bits, or correct or remove its loop points |
| `SHV5002` | The computer has no sound device that works | This is only a warning, and the game goes on in silence. Connect speakers or headphones, then start the game again |
| `SHV6001` | A menu has a mistake, such as no lines, or a line with both an `action` and a `setting` | The message names the menu by its heading and says what to do. Correct it in the data file with the menus |
| `SHV7001` | A song of the Soundtrack Editor could not be read | The message lists each mistake with its line. If the file was saved by an older version of the editor, open it in the current one and save it again. If it is newer than the engine knows, update the engine |
| `SHV7002` | A game loads a song whose file name does not end in `.song` | Rename the file, for example to `songs/castle.song`, and correct the name where the game uses it. The `check` command finds mistakes in songs only by this ending |
| `SHV7003` | A game asks for a state that the song does not have | The message lists the states of the song. Correct the name in the game, or add the state in the Soundtrack Editor and copy the project file again |
| `SHV7004` | A file that was dragged onto the window is not a project of the Soundtrack Editor | Use the project file that the editor saves. Its name ends in `.SHVLCHCK_SNDTRK_project` |
| `SHV7005` | A project that was dragged onto the window is from an older version of the Soundtrack Editor | Open it in the current editor and save it again |
| `SHV7006` | A project that was dragged onto the window is from a newer version of the Soundtrack Editor than the engine knows | Get a newer version of the game. If you make the game, update the engine and export the game again |
| `SHV7007` | A `music.json` has a mistake that no schema can find: a state that the song does not have, a name that is there twice, a place without a song, or a mood, place or tune that the game asks for and the file does not have | The message lists each mistake with its line and column, and the names that there are. The Soundtrack Editor shows the states of a song |
| `SHV7101` | A genre, a style or a template for composing does not exist, or the project of a song names a genre that does not | The message lists the names that exist. Write one of them exactly like that, with its capital letters and spaces |
| `SHV8001` | A tile map in a data file has a mistake, such as a row that is too short or a character that the legend does not explain | The message lists each mistake with its line and column, and says how to correct it |
| `SHV9001` | A file with animations does not fit its picture, has impossible values, or lacks an animation that the game needs | The message names the file and the animation. Correct the file, or make the picture again if a program draws it |
| `SHV10001` | An exit in the file of an area leads to an area or a place that is not there | The message lists every such exit with its file, line and column, and says how to correct it |
| `SHV11001` | A conversation has a mistake that no schema can find, such as an answer that leads nowhere or is too long for its line, or a part from which the conversation never ends | The message lists each mistake with its line and says how to correct it |
| `SHV12001` | A file that says how a car drives has numbers that do not fit together, such as gears in the wrong order, or an empty list of gears | The message lists each mistake with its line and column, and says how to correct it |
| `SHV13001` | A road cannot be built from its points, because a corner is too tight for its width, the road crosses itself, or a name in the plan does not exist | The message names the points or the building, and says how to correct each mistake |
| `SHV14001` | A `voices.json` or a file with pronunciations has a mistake, or it is from a newer voice editor than the engine knows | The message lists each mistake with its line. Correct it in the voice editor and export the file again. If the file is too new, update the engine |
| `SHV14002` | A game loads voices from a file that is not called `voices.json` | Give the file that name, for example `voices/voices.json`. The `check` command finds the file only by its name |
| `SHV14003` | A game lets a voice speak that is not in `voices.json` | The message lists all voices. Correct the name, or add the voice in the voice editor and export the file again |
| `SHV15001` | A story of `Shvlchck.Scenes` has a mistake that the check command cannot find, such as somebody who is not in the cast, a feeling or a place that the game does not have, a direction that says two things at once, a scene that is not in the list of the story, or a text that does not fit into the box | The message lists each mistake with its file and says how to correct it. When it speaks of a list in `StorySettings`, your game has to name what the story may use there |
| `SHV16001` | The file of a large figure does not fit together: a part has too few or too many pictures for its values, a value is used that is not in the list, the shoulders are below the hips, or a part is outside the picture | The message names the part and the numbers that it needs. If a program writes the file, correct the program and start it again |
| `SHV16002` | A large figure should show a feeling that `faces.json` does not have | Correct the name, or add the feeling to `feelings` of `faces.json`. It needs only the numbers that differ from the usual face |
| `SHV17001` | A program of `Shvlchck.Panels` describes two controls with the same name in one area, so it is not clear which one the player means | The message has the name. Put `##` and something different after it, such as `Delete##smoke`. Only what is before `##` is shown |
| `SHV17002` | A program of `Shvlchck.Panels` ends something that it did not begin, or the other way round, such as an area without `EndArea` | The message says what is missing. Every `Begin` needs its `End` in the same step |
| `SHV18001` | The manual that a program shows inside itself has a mistake: Markdown that the engine does not know, a link that leads nowhere, a missing or damaged picture, or no `docs/man/README.md` | The message names the file and the line. Correct the manual, or set `"showsManual"` in `game.json` to `false` and take the page out of the game. The `check` command finds all of these before anybody starts the game |
| `SHV19001` | A `moves.json` has a mistake that no schema can find, such as a `stopsFor`, `next` or `atWall` that names a move that does not exist, a shot or a cloud that is not described, or a move without parts | The message lists each mistake with its line and column, and says how to correct it |
| `SHV19002` | A `weapons.json` has a mistake that no schema can find: a weapon names a move that does not exist, or one with a `dash`, `jump`, `call` or `own`, which only a fighter can do | The message lists each mistake with its line and column, and says how to correct it |
| `SHV20001` | An `enemies.json` has a mistake that no schema can find, or a game asks for an enemy that is not in it. Mistakes are an attack that no move describes, one without a `warn`, one that begins farther away than it reaches, an enemy that can never be hit, one that gives up before it can notice somebody, and a file that mixes enemies seen from above, such as `walk`, with those seen from the side, such as `patrol`. In a boss it can be a stage without moves, or one in which nothing can ever hit it | The message lists each mistake with its line and column, or the enemies that there are |
| `SHV20002` | A `waves.json` has a mistake that no schema can find: a wave in which nobody comes, an enemy that is not in `enemies.json`, or a mark that the map does not have | The message lists each mistake with its line and column, and says how to correct it |
| `SHV21001` | The file for running and jumping has values that no schema can refuse, but that do not work together, such as a short jump that is higher than the highest one | The message names the file and the value, and says what to change |
| `SHV22001` | A `fighters.json` or `battle.json` has a mistake that no schema can find: a name that is not in the file, a throw or a charge without a `reach`, an action that does nothing, rows of different lengths, a character that is not in the `legend`, somebody without room, or an arrival from a mark that the map does not have | The message lists each mistake with its line and column, and says how to correct it |
| `SHV22002` | A saved battle does not fit its files, for example because a fighter was added or the map was changed after it was saved | Begin the battle anew, or bring back the files from before |
| `SHV23001` | A `records.json` has a mistake that no schema can find: a list that is there twice, or one that the game asks for and the file does not have | The message lists each mistake with its line and column. Add the list, or correct the name |
| `SHV24001` | A `finds.json` has a mistake, or the check found that the game cannot be finished: a thing that nobody gives, a key behind its own door, or a player who can get stuck | The message lists each mistake with its file, line and column. See [Quests, doors, keys and chests](man/AI-Guide.md#quests-doors-keys-and-chests) |
| `SHV25001` | A `quests.json` has a mistake: a step that can never be done, a quest that never begins, or a fact that nothing sets | The message lists each mistake with its line and column. Set the fact somewhere, or name it in the check as one that the code sets |
| `SHV26001` | A `ground.json` names a thing that is not in it, a fence has a side that does not exist, a picture of a person is missing an animation, or a picture of the library does not fit: a wrong piece, another size of tiles, or the same name twice | The message names the entry and says what to add. See [Draw a map seen from above](man/AI-Guide.md#draw-a-map-seen-from-above) |
| `SHV28001` | The file with the look of a fight misses somebody or something that the fight needs, or the rows of the hearts have different lengths | The message names the entry and says what to add. See [Draw heroes, enemies and hearts](man/AI-Guide.md#draw-heroes-enemies-and-hearts) |
| `SHV29001` | The file with the look of a battle misses a figure, a condition or a sentence that the battle needs | The message names the entry and says what to add. See [Show a battle](man/AI-Guide.md#show-a-battle) |
| `SHV30001` | The video of the engine's intro is damaged, or is another kind of file. The game starts without it | Get `media/EngineIntroVideo` of the engine again, and export the game again. The engine plays only its own two videos |
| `SHV31001` | Upgrades change a number that does not exist, or a number starts below its least or above its most | The message names the file, the line and the number. Add the number, or correct the name. See [Numbers that things and upgrades change](man/AI-Guide.md#numbers-that-things-and-upgrades-change) |
| `SHV32001` | The rules for plans of rooms cannot work, such as a row with more places than there are kinds, or a kind with too few rooms or too few exits | The message lists each mistake with its line and says what to add. See [Rooms that are different each time](man/AI-Guide.md#rooms-that-are-different-each-time) |
| `SHV33001` | The file with the things and the grids has a mistake: two grids with one name, a grid with neither `squares` nor `places`, or things at the beginning that do not exist or have no room | The message names the line and the grid. See [Things in a bag and a chest](man/AI-Guide.md#things-in-a-bag-and-a-chest) |
| `SHV34001` | The file with the page for the bag does not fit the grids: one has no place on the page, or the page names one that does not exist | Add the grid to every entry of `layouts`, or correct the name. See [The page with the bag](man/AI-Guide.md#the-page-with-the-bag) |
| `SHV34002` | A thing has no picture, so the page cannot show it | Add `picture` to the thing in the file with the things |
| `SHV35001` | A figure with joints or its movements have a mistake: a joint that does not exist or hangs on itself, a missing picture, a pose at a wrong time, or a movement that the game asks for and the file does not have | The message names the file, the line and the joint. After a change to a block, run the command `figures` again. See [Somebody with joints](man/AI-Guide.md#somebody-with-joints) |
| `SHV36001` | A file with models for rooms has a mistake, such as a model without any part | The message names the model and its line. See [A room from a map](man/AI-Guide.md#a-room-from-a-map) |
| `SHV37001` | A file with the rules and drivers of a race has a mistake that no schema can find: no level, two levels or drivers with one name, or a place for the player behind the last car | The message lists each mistake with its line and column, and says how to correct it. See [A race against computer drivers](man/AI-Guide.md#a-race-against-computer-drivers) |
| `SHV38001` | The plan for the things beside a road has a mistake, such as a kind that is not in `kinds`, a point that the road does not have, or a single thing that has no room at its place | The message names the part of the plan and says how to correct it. See [Things beside the road](man/AI-Guide.md#things-beside-the-road) |
| `SHV39001` | A file with a deck of cards has a mistake that no schema can find: no card at all, two kinds of card with one name, a highest number below the lowest one, or more than 1,000 cards | The message names the file and the card, and says how to correct it. See [A deck and a table](man/AI-Guide.md#a-deck-and-a-table) |
| `SHV40001` | A file with painted places has a mistake that no schema can find, such as a picture, a light or a thing that is not in the file, a thing that stands in a place with another picture, or a layer that the picture does not have | The message lists each mistake with its line and column, and says how to correct it. See [Painted places](man/AI-Guide.md#painted-places) |
| `SHV40002` | The file of a painting that fills the window has a mistake that no schema can find, such as a view that would move past the edge of the painting, a frame that is not inside its picture, or a moment after the end of the round | The message lists each mistake with its line and column, and says how to correct it. See [A title with a painting that lives](man/AI-Guide.md#a-title-with-a-painting-that-lives) |
| `SHV41001` | A file with tips has a mistake that no schema can find: two tips with one name, a tip without words, or no tip with a name that the game uses | The message lists each mistake with its line and column, and says how to correct it. See [Tips for the first time](man/AI-Guide.md#tips-for-the-first-time) |
| `SHV42001` | A file with the rules, the cards, the words or the decks of a card game has a mistake that no schema can find, such as a kind or a keyword that the rules do not have, a creature without attack, a hand that begins with more cards than fit, an ability that could be used without end, a word that a card needs, or a deck with too few cards | The message lists each mistake with its line and column, and says how to correct it. If [check](man/Command-Line.md#check) misses a wrong card name in a deck, give each set of rules its own folder and put the deck and cards there. See [A match with rules](man/AI-Guide.md#a-match-with-rules) |
| `SHV42002` | A saved card match does not fit the rules and the cards any more, so it cannot go on | The message says which choice or card does not fit. Begin the match anew, or put the files back as they were. See [A match with rules](man/AI-Guide.md#a-match-with-rules) |
| `SHV43001` | The file of a computer opponent for card matches has a mistake that no schema can find, such as a kind that the rules do not have, numbers for shards in a game without them, or a label that no card has | The message lists each mistake with its line and column where it has one, and says how to correct it. See [An opponent for a match](man/AI-Guide.md#an-opponent-for-a-match) |
| `SHV44001` | The file with the faces of cards has a mistake that no schema can find, such as a part that names a color or a look that is not there, a part with two things in it, or a smallest size above the usual one. Or the game asks for a face or a mark that the file does not have | The message says which part of which face is wrong, and lists the names that there are. See [Draw the face of a card](man/AI-Guide.md#draw-the-face-of-a-card) |
| `SHV45001` | The file that says which effect belongs to what in a card game has a mistake that no schema can find, such as an effect, a group, a color or a keyword that is not there, an effect that never ends, or one that acts on a card without a part that could | The message says which entry is wrong, and lists the names that there are. `check` finds all of them at once. See [Show a match with effects](man/AI-Guide.md#show-a-match-with-effects) |
| `SHV46001` | The file that says how decks are filled has a mistake that no schema can find, such as a kind that the rules do not have, or no cost or kind that is wanted at all | The message lists each mistake with its line and column, and says how to correct it. See [Look for cards and build a deck](man/AI-Guide.md#look-for-cards-and-build-a-deck) |
| `SHV47001` | The file of a card table does not fit the rules of the match, such as a kind of card that stays on the table and has no row, or a look or color that is not there. Or the faces of the cards have no mark or sign that the table needs | The message lists what is missing and, where it helps, the names that there are. `check` finds mistakes in the file of the table. See [A whole table for a match](man/AI-Guide.md#a-whole-table-for-a-match) |
| `SHV47002` | `CardTablePlayer`, which plays a card match in a test, pressed something and the table did something else, or the table never came to rest | The message says what was pressed and what the table says. Often, something else covers the card or button, or the `press` of the test points at something else. See [A whole table for a match](man/AI-Guide.md#a-whole-table-for-a-match) |
| `SHV30002` | The libraries that play the engine's intro are missing, or have the wrong version. The game starts without the intro | Run `dotnet run --project tools/Shvlchck.Cli -- decoders`. In a game with a folder of its own, that is `dotnet run --project engine -- decoders` |
| `PIXELART1` | A text file from which pixel art seen from above is drawn has a mistake that no schema can find, such as key poses in the wrong order, a material without colors, or a movement that copies a pose from one that does not exist. It comes from the program in the `art` folder of a game, or from the one that draws the library of pictures | The message names the file and says how to correct it |
| `PIXELART2` | The same for pixel art seen from the side | The message names the file and says how to correct it |
| `CARTOON1` | A text file from which cartoons are drawn has a mistake that no schema can find, such as a color that is not in `colors.json`, a part that is missing, or a stick with only one point | The message names the file and says how to correct it |
| `PICTURES1` | The library of pictures has a mistake: a name that does not exist, a card whose size or movement does not fit its picture, or a cartoon for which there is no method | The message says what would be right. [The library of pictures](dev/DEVELOPMENT.md#the-library-of-pictures) explains its files |

## A gamepad does not work

On Windows, a game does not look for gamepads with DirectInput. This old part of Windows can hang for 40 seconds, and the game would have to wait for it. A few old or uncommon gamepads can be found only that way.

1. If the gamepad has a switch or a button combination for its mode, choose the one for Xbox, which is often called X or XInput.
2. If it has none, turn DirectInput on for one start of the game. Open PowerShell in the folder of the game and enter these two lines, with the name of your game:

```powershell
$env:SDL_JOYSTICK_DIRECTINPUT = "1"
& ".\Starter.exe"
```

If the window then takes very long to react, DirectInput hangs on that computer. Restarting the computer has helped before. The cause is usually the driver of a connected device, and it does not have to be a gamepad. Unplug USB devices one at a time to find it.

## A closed game goes on in the background

On Windows, a game that was exported before 2026-12-26 can stay in the Task Manager for up to about 20 seconds after its window has closed, and then ends by itself. The game asks every connected keyboard and mouse for its name, and waits when one does not answer.

The downloads in this repository were made again and do not have this problem. Get the new one, or export your own game again. If you keep an old copy, you can just wait. Unplugging the keyboard or mouse that does not answer and plugging it in again may help too, but nobody has tried it.

## Exit codes

The run command, and every game that is started without a window, end with one of these numbers:

| Number | Meaning |
|---|---|
| 0 | All went well |
| 1 | A problem that is not in the game's code, such as a mistake in a data file or script, or no suitable graphics card for a screenshot |
| 2 | Wrong options |
| 3 | The game's code threw an error, or one step took longer than 30 seconds |
| 4 | The game does not build |

***

❰ [Back to repository main page](../README.md)
