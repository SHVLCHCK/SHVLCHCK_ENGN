❰ [Back to the manual](README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Command line tool</h1>

</div>

SHVLCHCK comes with one tool that you type commands into. It sets up the repository, makes new games, checks and tries them, and packages them for players. This page lists every command with an example.

Not keen on typing? [The shelf](../../editors/Shelf/docs/man/README.md), started with `start/Windows/Shelf.cmd` or on a Mac `start/MacOS/Shelf.command`, makes new games with the same `new` command and starts the editors.

| CONTENTS |
|---|
| [How to use it](#how-to-use-it) |
| [All commands](#all-commands) |
| [setup](#setup) |
| [new](#new) |
| [add](#add) |
| [placeholders](#placeholders) |
| [swap](#swap) |
| [check](#check) |
| [run](#run) |
| [pack](#pack) |
| [export](#export) |
| [decoders](#decoders) |
| [sounds](#sounds) |
| [figures](#figures) |
| [song](#song) |
| [effects](#effects) |
| [pictures](#pictures) |
| [manual](#manual) |
| [shaders](#shaders) |
| [help](#help) |
| [Options of a game](#options-of-a-game) |

***

## How to use it

Open a terminal in the engine's folder, the one with `Shvlchck.slnx`. Every command starts the same way, and what you want comes after `--`:

```sh
dotnet run --project tools/Shvlchck.Cli -- <command>
```

The first time, this builds the tool, which takes a moment.

The examples on this page are for games in the engine's folder. **For a game in a folder of its own**, open the terminal in the game's folder and start the commands like this. The `<program>` is then a dot:

```sh
dotnet run --project engine -- check .
```

Everything that a command makes is then saved in the game's folder, also where this page says `artifacts/`. Nothing in the engine's folder is ever changed.

Where a command asks for a `<program>`, give the folder of a game, such as `games/Starter`. Its `src` folder or its `.csproj` file work too.

When a command cannot do its job, it says why. It returns 0 when all went well, 1 when something failed and 2 when the command was typed wrongly. [run](#run) has two more.

## All commands

| Command | What it does |
|---|---|
| [`setup`](#setup) | Downloads SDL3, which the engine needs |
| [`new <Name> <folder>`](#new) | Makes a nearly empty game that works right away |
| [`new <Name> <folder> --with <extras>`](#new) | The same, with music, best times or pictures |
| [`add <place> <program>`](#add) | Copies a place of Common Ground into a game, such as a fight or a quest, or lists them all |
| [`placeholders <program>`](#placeholders) | Lists what in a game only stands in for real pictures and sounds |
| [`swap <placeholder> <new> <program>`](#swap) | Puts a real picture or sound in its place |
| [`new <Name> <folder> --like <corner>`](#start-from-a-corner-of-the-old-common-ground) | Makes a new game from a corner of the old Common Ground |
| [`check <program>`](#check) | Lists every mistake in a game's data |
| [`run <program> <options>`](#run) | Plays a game without a window |
| [`pack <program>`](#pack) | Puts a game's data into one file |
| [`export <program>`](#export) | Makes the zip that you give to players |
| [`decoders`](#decoders) | Downloads what plays the engine's intro |
| [`decoders --build`](#decoders) | Builds the same from its source |
| [`sounds <program>`](#sounds) | Makes simple sounds from descriptions |
| [`sounds <effect> <wav> <seconds>`](#sounds) | Writes the sound of an effect into a WAV file |
| [`figures <program>`](#figures) | Draws figures with joints from plain blocks |
| [`song <file> <wav>`](#song) | Turns a song into a WAV file |
| [`effects <effect> <program>`](#effects) | Lists the special effects of the library, or copies one into a game |
| [`pictures <options>`](#pictures) | Lists the pictures of our games that a new game can use |
| [`manual <folder>`](#manual) | Makes web pages from a manual |
| [`manual <folder> <file.html>`](#manual) | Makes a single web page from a manual, with everything inside |
| [`shaders`](#shaders) | Converts the engine's shaders |
| [`help`](#help) | Lists the commands |

## setup

Downloads SDL3, which opens the window and reads input, and checks that the download is the expected one. Run it once after you get the repository, and again when the engine moves to a new version of SDL3. When SDL3 is already there, it says so and downloads nothing. A game in a folder of its own uses the SDL3 of the engine. When the engine has none, the command puts it in the `artifacts` folder of the game.

```sh
dotnet run --project tools/Shvlchck.Cli -- setup
```

## new

Makes a nearly empty game and a test project for it. The game has a window, a title screen, the settings with the keys, a manual inside, a pause menu, and one empty screen to play on. Then copy whole systems into it with [add](#add), and change them into your own game. [Your first game](README.md#your-first-game) walks through this.

With a folder after the name, the game gets that folder for itself, anywhere on the computer. This is the way for most games. The folder must be new or empty, and outside the engine's folder. A folder that only has `.git` or a folder `resources`, with the files collected for the game, counts as empty:

```sh
dotnet run --project tools/Shvlchck.Cli -- new StarCatch "C:/Games/Star Catch"
```

The game uses the engine and never changes it. Its file `engine-folder.txt` has the path of the engine, which is the only thing to correct when the engine moves. A path that does not start with a drive or `/`, such as `../SHVLCHCK`, starts at the game's folder. `AGENTS.md` tells AI models how to work there, and [a prompt](New-Game-Prompt.md) lets one make the whole game.

Without a folder, the game becomes a part of the engine's repository, in `games/<Name>` with its tests in `tests/`, and is added to the solution:

```sh
dotnet run --project tools/Shvlchck.Cli -- new StarCatch
```

The name starts with a capital letter and has only the letters A to Z and digits. A name that C# or the engine already uses, such as `Camera`, is refused.

In both places the new game gets `engine-version.json`, which says which version of the engine it was started with. Nothing reads it while the game runs. It helps later, when the engine has moved on and something behaves differently.

### Music, best times and pictures

A new game can have a few things from the start. Write their names after `--with`, with commas and without spaces:

```sh
dotnet run --project tools/Shvlchck.Cli -- new StarCatch "C:/Games/Star Catch" --with music,best-times
```

| Option `--with <extras>` | The new game has |
|---|---|
| `music` | A song that goes on from the title screen into the game. Each game gets a song of its own, which follows from its name |
| `best-times` | A clock that the player stops, and a page with the best times |
| `pictures` | Somebody who walks through a small village, from [the library of pictures](#pictures), in place of the empty screen |

Without `--with`, the command names the three in its last lines and asks nothing.

### Start from a corner of the old Common Ground

[The Common Ground in `games/CommonGround`](../../games/CommonGround/README.md) is the one before [the map with its spaces](../../games/Spaces/docs/man/README.md). It shows with pictures how the engine's fights, enemies, battles, quests and bags are used. With `--like <corner>`, the name of one of its corners, the new game starts from there. It works with and without a folder:

```sh
dotnet run --project tools/Shvlchck.Cli -- new StarCatch "C:/Games/Star Catch" --like green
```

| Corner | The new game has |
|---|---|
| `green` | A hero seen from above with a swing and a roll, enemies in six waves, a boss, and the best times |
| `hillside` | A hero seen from the side who runs, jumps and throws, enemies, a small boss, and a best time |
| `yard` | A battle in turns on tiles against the computer |
| `lane` | People to talk to, a quest, a chest, a key and a gate, with all five corners, because the quest leads through some of them |
| `cellar` | Rooms in 3D that are put together anew each time, somebody with joints and a lamp, a bag and a chest. Its pictures and sounds are placeholders |

It also has the title screen, the settings, the pause, the manual, the music and the tests of that corner, and nothing of the others. `README.md` beside the code of the corner, such as `src/Green/README.md`, says what is in which file. [The guide](AI-Guide.md#fights-and-enemies) says which corner is closest to which kind of game.

## add

[Common Ground](../../games/Spaces/docs/man/README.md) is a map with a place for each system of the engine, such as fights, quests, cards, water or cars. This command copies one of its places into your game. Without anything after it, it lists all places with a sentence for each:

```sh
dotnet run --project tools/Shvlchck.Cli -- add
```

In the folder of a game outside the engine's, this copies the fight seen from above:

```sh
dotnet run --project engine -- add fights/from-above
```

For a game in the engine's folder, its folder comes last:

```sh
dotnet run --project tools/Shvlchck.Cli -- add fights/from-above games/StarCatch
```

The place has a line on the title screen right away, and `dotnet run --project src -- fights/from-above` starts with it. The command copies the code, the data with their schemas, the sounds, the actions with their keys, and the tests, and adds the libraries of the engine that the place needs. Everything belongs to your game then, so change it as you like. Afterward it says how to play and test the place, and which page explains it.

A game can have as many places as you like. Files that several places share, such as a sound, are there only once, and an action or a shared file that your game has already stays as it is. When anything goes wrong, nothing at all is changed.

| Option | Meaning |
|---|---|
| `--replace` | Gets the original files of a place again. Without it, a place that the game already has is refused. Your changes to these files are lost |
| `--needs` | Only lists what the place needs, and copies nothing |

## placeholders

Blocks and simple sounds stand in for real ones in every place of Common Ground. This command lists what is left of them in your game:

```sh
dotnet run --project tools/Shvlchck.Cli -- placeholders games/StarCatch
```

It lists the files whose names begin with `placeholder_`, each with the file and line that uses it, and then the lines of code that draw a block where a picture could be. At the end it names the files that hold only numbers and texts, which you can change as they are. In the folder of a game outside the engine's, nothing comes after `placeholders`.

## swap

Puts something real where a stand-in was. The new one is a picture of [the library](#pictures), or a file that you put into the `src/data` folder of your game:

```sh
dotnet run --project tools/Shvlchck.Cli -- swap placeholder_figure smith games/StarCatch
```

```sh
dotnet run --project engine -- swap placeholder_sword sounds/my-sword.wav
```

It copies the picture if it is from the library, changes the name in the code, the data and the tests, and deletes the stand-in. A file can only take the place of one of its kind, such as a `.wav` of a `.wav`. When the game asks for movements that the new picture does not have, the command names them. Your game may have other files with the names of the new picture. They stay, unless `--replace` comes last.

Most blocks have no file, because code draws them. For those, the command says in which lines, and [the guide](AI-Guide.md#a-picture-instead-of-a-block) shows how a picture takes their place.

## check

Reads all of a game's data without starting the game, and lists every problem at once, such as a misspelled name or a missing value. [Troubleshooting](../TROUBLESHOOTING.md) explains each error code.

```sh
dotnet run --project tools/Shvlchck.Cli -- check games/Starter
```

In a game with [effects](#effects), it also finds what would never play right: a part that waits for itself, a color or curve that does not exist, a control that changes nothing, and more than three flashes in one second.

In a game with [voices](AI-Guide.md#speak-with-a-voice), it also reads `voices.json` and looks at every text that a voice says. A name of a voice that does not exist is a problem. A line that starts with `Warning` is not: it lists words that no pronunciation is known for, and digits, which a voice leaves out. The game works anyway, and the command still ends with success.

In a game that [shows its manual](AI-Guide.md#the-manual-inside-the-game), it also finds what the page could not show: a character that the font does not have, a picture that is missing, a link that leads nowhere, and Markdown that the engine does not know.

For your own data files, follow [VoicesSpaceFile.cs](../../games/Spaces/src/Sound/Voices/VoicesSpaceFile.cs). Mark the voice name with `IsVoiceName` and the lines with `IsSpoken` in `DataValue`. The checker looks for the voice in the same group as the line, then in the nearest enclosing group that names one. A curved apostrophe can split a word. Try a straight apostrophe before adding a [pronunciation](Voices.md).

```sh
dotnet run --project tools/Shvlchck.Cli -- check games/Spaces
```

## run

Builds a game and plays it without a window, much faster than real time. It prints what the game reports about itself, such as the score, and can save pictures. A *step* is one update of the game, and 60 steps are usually one second.

This plays two seconds and saves a picture at the end:

```sh
dotnet run --project tools/Shvlchck.Cli -- run games/Starter --steps 120 --screenshots end
```

This plays what is in a [script](AI-Guide.md#play-without-a-window) that you wrote, and saves three pictures:

```sh
dotnet run --project tools/Shvlchck.Cli -- run games/Starter --input my-keys.txt --screenshots 0,60,end
```

Give `--steps`, `--input` or both.

| Option | Meaning |
|---|---|
| `--steps <number>` | How many steps to play. Without it, as many as the input has |
| `--input <file>` | What the player does: a script (`.txt`) or a recording (`.json`) |
| `--seed <number>` | What the random numbers follow from. It is 0 if you leave it out |
| `--screenshots <steps>` | After which steps to save a picture, such as `0,60,end` |
| `--size <size>` | The size of the pictures, such as `640x360` |
| `--display-scale <number>` | How large the system shows everything, in percent, such as `150`. It matters for programs whose texts and window grow with it, such as an editor |
| `--show-boxes` | Shows the boxes of the rules in the pictures, such as who hits what in a fight. The game needs [such a view](AI-Guide.md#see-the-boxes-of-a-fight) |
| `--output <folder>` | Where to save. Files there with the same names are replaced |

Without `--output`, the results are in `artifacts/runs/<Name>/`, which is emptied first. A script is a text file that says which actions to press and for how long. [The guide](AI-Guide.md#play-without-a-window) shows how to write one.

Besides 0 and 2, `run` returns 1 for a problem that is not in the game's code, such as a data file, 3 when the game's code failed or never finished, and 4 when the game does not build.

To compare two runs, give each a different output folder. [Read the results of a run](Reading-a-Run.md) shows how to match a picture with the position and sounds the game reported at that step.

## pack

Checks a game's data and puts it into one file in `artifacts/pack/`. `export` does this by itself, so you only need `pack` to look at the file.

```sh
dotnet run --project tools/Shvlchck.Cli -- pack games/Starter
```

## export

Makes a game that players can start without installing anything, as a zip in the game's `release` folder. The zip also has the game's manual as a web page, and a short text for players. Windows games are exported on Windows, and Mac games on a Mac. [Exporting a game](Exporting.md) says what you need to install, and how to set the name and icon.

```sh
dotnet run --project tools/Shvlchck.Cli -- export games/Starter
```

When something in the game still [stands in for a real picture or sound](#placeholders), the command says so at the end. The zip is made anyway, so that friends can try the game early.

This replaces the game's earlier zip for the same system. With `--to <folder>`, the zip goes into another folder, such as for a download that is not a part of the repository:

```sh
dotnet run --project tools/Shvlchck.Cli -- export games/prototypes/ActionRoguelite --to artifacts/release
```

## decoders

Downloads the two libraries that play [the engine's intro](Exporting.md#show-the-engines-intro), and checks that the download is the expected one. You need it only to see the intro with `--intro`, because `export` does the same by itself when a game has the intro. When the libraries are already there, it says so and downloads nothing.

```sh
dotnet run --project tools/Shvlchck.Cli -- decoders
```

With `--build`, it builds them from their source instead, which takes a few minutes. It needs what an export needs, and on a Mac also Python 3.10 or newer. All other tools are downloaded into `artifacts/`, and nothing is installed. [Video decoders](../dev/Video-Decoders.md) has the details.

```sh
dotnet run --project tools/Shvlchck.Cli -- decoders --build
```

## sounds

Makes WAV files from the sound descriptions in a game's `src/sounds` folder, and saves them in `src/data/sounds`. Only files that change are written. Run it again after you change a description. [Make sounds](AI-Guide.md#make-sounds) shows what a description looks like.

```sh
dotnet run --project tools/Shvlchck.Cli -- sounds games/Starter
```

With the file of an effect, it writes the sound that a game would make [while it plays](AI-Guide.md#sounds-that-are-made-while-they-play), such as rain or a step, so that you can listen to it. The last number is how many seconds of it you want. Without it, a sound that goes on has 20. A [filter and a movement](AI-Guide.md#sounds-that-come-from-a-place-and-rooms) in the file are heard too, so a car comes from the left and passes. A file with only a room or a filter makes no sound, and the command says so:

```sh
dotnet run --project tools/Shvlchck.Cli -- sounds editors/SFXEDTR/src/data/effects/sounds/heavy-rain.json artifacts/rain.wav 30
```

## figures

Draws figures with joints from the blocks that are described in a game's `src/figures` folder. Each file there becomes a picture and a file with the same name in `src/data/figures`, which the game loads. Only files that change are written. Run it again after you change a block. [Somebody with joints](AI-Guide.md#somebody-with-joints) shows what a description looks like.

```sh
dotnet run --project tools/Shvlchck.Cli -- figures games/CommonGround
```

The figures are plain on purpose, so that a new game can be played before somebody draws for it. A drawing program can write the same two files later, and nothing else changes.

## song

Turns a project file of the [Soundtrack Editor](https://github.com/SHVLCHCK/SHVLCHCK_SNDTRKEDTR) into a WAV file, so that you can listen to it without a game. The file has the intro, and then the loop twice.

```sh
dotnet run --project tools/Shvlchck.Cli -- song games/Spaces/src/data/sound/music/placeholder_common-ground.song
```

This saves `artifacts/songs/placeholder_common-ground.wav`. To choose the file, give its path after the song. It must end in `.wav`:

```sh
dotnet run --project tools/Shvlchck.Cli -- song games/Spaces/src/data/sound/music/placeholder_common-ground.song artifacts/songs/castle.wav
```

## compose

Composes a song and saves it as a project file of the [Soundtrack Editor](https://github.com/SHVLCHCK/SHVLCHCK_SNDTRKEDTR), which games play too. The same options always give the same song, and the same file as in the editor.

```sh
dotnet run --project tools/Shvlchck.Cli -- compose artifacts/songs/castle.song --seed 7 --genre Orchestral --style "Retro synth"
```

The file ends in `.song` for a game, or in `.SHVLCHCK_SNDTRK_project` for the editor. To listen to the song, give the file to the [song command](#song). These are the options:

| Option | What it does |
|---|---|
| `--seed <number>` | What the song follows from. Every number gives another song. 1 if it is not given |
| `--genre <name>` | What is composed: `Adventure`, `Classical`, `Rock`, `Pop`, `Ambient`, `Horror`, `Synthwave` or `Orchestral`. Adventure if it is not given |
| `--style <name>` | How it sounds: `Chiptune`, `Electronic`, `Realistic`, `Soft pads`, `Retro synth` or `Handheld`. Chiptune if it is not given |
| `--template <name>` | A song for a purpose, instead of the other three: `Overworld`, `Night drive`, `Boss fight`, `Town`, `Menu`, `Arcade rush`, `Royal court`, `Neon dungeon`, `Drifting`, `Crypt`, `Chrome highway` or `Final battle` |
| `--replace` | Replaces the file if it exists, which cannot be undone. Without it, nothing is ever replaced |

## effects

Lists the special effects in the library of [SFXEDTR](../../editors/SFXEDTR/docs/man/README.md), each with a sentence that says what it is, and whether it works in 2D or 3D:

```sh
dotnet run --project tools/Shvlchck.Cli -- effects
```

To copy one into a game, give its name from the list and the game's folder:

```sh
dotnet run --project tools/Shvlchck.Cli -- effects heavy-hit games/StarCatch
```

This writes `data/effects/heavy-hit.json` and the sounds that the effect uses. The game keeps its copy, also when the library changes later. When the game has another file with one of these names, nothing is copied, and the command says which file it is. Put `--replace` at the end to replace it, which cannot be undone.

[Play an effect from the library](AI-Guide.md#play-an-effect-from-the-library) shows how the game plays it.

## pictures

Lists the pictures of our games that a new game can use, each with a sentence that says what can be seen, its style, its view and its size in pixels:

```sh
dotnet run --project tools/Shvlchck.Cli -- pictures
```

Options make the list shorter, and they work together. This lists the plants in pixel art that are seen from above:

```sh
dotnet run --project tools/Shvlchck.Cli -- pictures --kind plant --style pixel-art --view from-above
```

| Option | What it can be |
|---|---|
| `--kind <kind>` | `person`, `animal`, `house`, `plant`, `fence`, `thing`, `ground` or `far-away` |
| `--theme <theme>` | Where it fits: `village`, `farm`, `meadow`, `forest`, `burrow`, `cellar`, `indoors`, `treasure` or `fight` |
| `--style <style>` | `pixel-art`, `cartoon` or `realistic` |
| `--view <view>` | `from-above`, `from-the-side` or `in-3d` |
| `--reserved` | Only our main characters. They belong to our own stories, so the other lists leave them out, and a game gets one only when somebody asks for it |

[The page with pictures](Pictures.md) shows what they look like. To copy one into a game, give its name from the list and the game's folder:

```sh
dotnet run --project tools/Shvlchck.Cli -- pictures wooden-fence games/StarCatch
```

This writes `data/pictures/wooden-fence/wooden-fence.png`, and beside it the file that says where its pieces, movements or joints are, if it has one. Then the command says how the game shows this picture, and which library its project still needs. [Pictures from the library](AI-Guide.md#pictures-from-the-library) has the examples.

| After the folder | What it does |
|---|---|
| `--replace` | Replaces files of the game that have the same names but are different. This cannot be undone. Without it, nothing is copied then, and the command says which files they are |
| `--reserved` | Copies one of our main characters. Without it, the command refuses, because they belong to our own stories |

- The game keeps its copy, also when the library changes later. You can change it as you like.
- Either all files are copied or none.
- A name that does not exist leads to the nearest ones.

## manual

Makes web pages from the `.md` files in a folder `docs/man`, which always begin with `README.md`. A browser shows them without a connection, on a phone and on a large screen, and light or dark like the rest of the system. For a game you do not need this command, because [export](#export) puts the manual into the download by default. In `game.json`, `bringsManual` controls the web page and `showsManual` controls the copy [inside the game](AI-Guide.md#the-manual-inside-the-game). A new game has both.

Give the folder that has `docs` in it. For the engine's own manual, that is a dot:

```sh
dotnet run --project tools/Shvlchck.Cli -- manual editors/SFXEDTR
```

This writes one page for each file into `docs/html`, beside `docs/man`. The pages use the pictures in `docs/man`, so keep both folders together. To get a single file that has all pages and pictures inside, add its name:

```sh
dotnet run --project tools/Shvlchck.Cli -- manual editors/SFXEDTR artifacts/manual.html
```

- In the engine's repository, the command also makes `docs/index.html`, a start page that links to the pages of all manuals there.
- Never change a page by hand. Each one says at the top which file it was made from. Change that file, and run the command again.
- The command knows headings, paragraphs, lists, tables, bold and slanted words, code, quotes, pictures, links, lines across the page, and the centered block with a picture at the top. Anything else is a mistake with the file and the line, so nothing is ever left out unnoticed.
- A link to a page or a heading that does not exist is a mistake too.
- A link to a file outside the manual leads to its page on GitHub.
- Pictures are PNG, GIF or JPEG files, and each one needs a text that says what it shows. A manual that a program shows inside itself can have only PNG and GIF, which `check` tells you.

## shaders

Only people who change the engine itself need this. It is refused in the folder of a game. Shaders are small programs for the graphics card, and this converts them after one was changed. It works on Windows only. [Change a shader](../dev/DEVELOPMENT.md#change-a-shader) says more.

```sh
dotnet run --project tools/Shvlchck.Cli -- shaders
```

## help

Lists the commands and the options of `run`. `--help` and `-h` do the same.

```sh
dotnet run --project tools/Shvlchck.Cli -- help
```

## Options of a game

A game has options of its own. They are not commands of the tool: you give them to the game, and it opens a window. `--record` saves what you do while you play, and `--play` shows it again. `--intro` shows [the engine's intro](Exporting.md#show-the-engines-intro) first, if the game has it. Exported games ignore all of them.

```sh
dotnet run --project games/Starter/src -- --record artifacts/my-game.json
```

```sh
dotnet run --project games/Starter/src -- --play artifacts/my-game.json
```

```sh
dotnet run --project src -- --intro
```

The last one is for a game in a folder of its own, because no game in the engine's folder has the intro.

***

❰ [Back to the manual](README.md)
