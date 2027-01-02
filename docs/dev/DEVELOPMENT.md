❰ [Back to repository main page](../../README.md)

<div align="center">

  <h1>SHVLCHCK: Development</h1>

</div>

## Build and run

You need the .NET 11 SDK. Run these from the repository folder.

Download SDL3 and check it. This is needed once, and again when the engine moves to a new SDL3 version:

```sh
dotnet run --project tools/Shvlchck.Cli -- setup
```

Look at [Common Ground](../../games/Spaces/docs/man/README.md), a map with a small space for everything that the engine can do:

```sh
dotnet run --project games/Spaces/src
```

Play a whole game. [Its manual](../../games/prototypes/ActionRoguelite/docs/man/README.md) has the controls:

```sh
dotnet run --project games/prototypes/ActionRoguelite/src
```

Make a new game that runs right away. It is a copy of `games/Blank`, a nearly empty game with a title screen, settings, a pause menu and one empty screen to play on, and it gets a test project in `tests/`. [`add`](../man/Command-Line.md#add) copies places of Common Ground into it. Everything needed to work on the game is in `games/StarCatch/src`:

```sh
dotnet run --project tools/Shvlchck.Cli -- new StarCatch
```

With a folder after the name, such as `new StarCatch "C:/Games/Star Catch"`, the game is made there and not in this repository. [A game outside the repository](#a-game-outside-the-repository) says how that works.

[The guide for AI models](../man/AI-Guide.md) explains how to go on from there. It is the shortest introduction to the engine, for people too. [How we add a game](Adding-a-Game.md) tells how a new game of ours joins this repository.

[The list of games](../../games/README.md) has everything made with the engine. Add each new game to it.

Our older games and test programs, from Pong to "Well, Spoken", are in [an archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES) with their downloads and their code.

Build everything and run all the tests. They open no windows, and the ones that draw are skipped on a computer without a suitable graphics card and on a Mac:

```sh
dotnet test
```

Everything here has been tried by a person only on Windows. For macOS on Apple Silicon, GitHub's Mac has built and signed a small program and run it for 5 seconds, and on 2026-12-28 the editor SFXEDTR was exported and started on a real Mac, where it looked and sounded good.

## Game data

Everything a person might want to change in a game is in the `data/` folder next to its project, and starts with `game.json`. Read all of a program's data without starting it, and list every problem at once:

```sh
dotnet run --project tools/Shvlchck.Cli -- check games/Starter
```

Put the data into one file, which is `artifacts/pack/starter.pack` here. The export command does this by itself, so it is only useful for looking at a pack:

```sh
dotnet run --project tools/Shvlchck.Cli -- pack games/Starter
```

The engine opens the data, which works the same for the folder and for a pack. `Program.cs` only starts the game:

```csharp
return GameRunner.Run(args, start => new MyGame(start));
```

The game gets its data as `start.Data`, together with `start.PlayerFiles` for settings and saves and `start.Random` for random numbers.

File names use only lowercase letters, digits, hyphens and dots, with `/` between folders. A file that waits for a better one can begin with `placeholder_`.

### Add a kind of data file

`RulesFile` in `games/Starter/src/DataFiles.cs` is a complete example. A new kind of file needs four things:

1. A record with `required` properties. Each one has a `[DataValue]` attribute that says what it means and what is allowed. Make a property nullable, and leave out `required`, when a file may leave it out. The types can be `string`, `bool`, `int`, `float`, `double`, `Color`, other records, lists, dictionaries with `string` keys, and enums that have a `DataEnumConverter`.
2. A `JsonSerializerContext` class for the record, with camel case names. .NET fills it in during the build.
3. A `DataFormat`, which gives the kind of file a name and a version. `data.Read("levels/first.json", LevelFile.Format)` then reads and checks a file.
4. A saved schema, and a test that calls `SavedSchema.AssertAreCurrent` with all schemas of the game. The first run fails, and its message gives a command for each schema that has to be saved.

Each file starts with `$schema`, the path from the file to its schema, and `formatVersion`. Neither is a property of the record. Raise the version when older files stop working or mean something else, and say in `AdviceForOlder` of the `DataFormat` what to change in them.

Run the test again after changing a record. It fails until the new schemas are saved.

### Connect keys and buttons to actions

`data/input.json` names what a player can do and lists the keys, mouse buttons and gamepad controls for it. `games/Starter/src/data/input.json` is a complete example, and `schemas/input.schema.json` lists every control. The game asks for the action by its name in `Update`:

```csharp
protected override void Update(StepTime time, InputState input)
{
    if (input.WasPressed("launch"))
    {
        LaunchBall();
    }
}
```

### Player files

`start.PlayerFiles` reads and writes settings and saves in the player's own folder, with the same kind of record and `DataFormat`. These files have no `$schema`. Recordings, runs without a window and tests get `PlayerFiles.InMemory()` instead, which starts empty and keeps nothing.

Common Ground keeps its files in `%APPDATA%\Shovelchick\spaces` on Windows, and Starter in `starter` next to it. Delete a file there to start fresh. Best results are in `results.json`.

## Sound and text

A game makes its sounds and fonts in `Load`. `Sound` and `SoundMixer` are in `Shvlchck.Audio`, and `Font` and `Text` are in `Shvlchck.Graphics`:

```csharp
protected override void Load(GameDevices devices)
{
    mixer = devices.Mixer;
    hit = Sound.Load(data, "sounds/hit.wav");
    font = Font.Load(data, "fonts/plain.json", devices.Graphics);
}
```

In `Update`, `mixer.PlayEffect(hit, volume: 0.8f, pan: -0.5f)` plays a sound a little to the left, and `mixer.PlayMusic` repeats a tune, or only the part between the loop points of its file. `mixer.PlayLoop` starts a sound that goes on, and gives a `SoundLoop` to change and stop it. `mixer.EffectsVolume` and `mixer.MusicVolume` are for the player's settings. A computer without sound needs no extra code. `SoundEntry` is the record for a sound file and its volume in a data file, and `PicturePart` in `Shvlchck.Graphics` is the one for a rectangle in a picture.

The `sounds` command makes simple WAV files from the descriptions in a game's `src/sounds` folder. The same description always gives the same file, so a changed WAV file always has a changed description beside it in Git. A test fails when those of a game do not match:

```sh
dotnet run --project tools/Shvlchck.Cli -- sounds games/Starter
```

A project file of the Soundtrack Editor can also play live. Copy it into the game's data with a name such as `songs/castle.song`, and give `mixer.PlayMusic` a `SongPlayer` from `Shvlchck.Music`. [The guide](../man/AI-Guide.md#play-a-song-of-the-soundtrack-editor) has examples, also for changing the song while it plays. The space for music in Common Ground changes one with keys:

```sh
dotnet run --project games/Spaces/src -- sound/music
```

The `song` command plays a project file of the Soundtrack Editor into a WAV file in `artifacts/songs`, to listen to it. It holds the intro and then the loop twice, like the editor's own export in the state "boss":

```sh
dotnet run -c Release --project tools/Shvlchck.Cli -- song "<project file>"
```

The figure in the training yard of SFXEDTR is the heroine of our older games with other weapons in her hands. Its text files are in `editors/SFXEDTR/art/fighter`. The program also draws the icon, and writes where each weapon is in every picture into `weapon-places.json`:

```sh
dotnet run --project editors/SFXEDTR/art -- editors/SFXEDTR
```

The pictures and animations of the [manual of SFXEDTR](../../editors/SFXEDTR/docs/man/README.md) are taken by a program too, which uses the editor without a window. It also writes the two pages with every value and every mistake, and the effects that come out of the walkthroughs. It takes about 90 seconds. A word at the end, such as `-- Library`, makes only the files with that word in their name. After a change to the editor, run it, look at what changed in `git status`, and then read the text beside each changed picture:

```sh
dotnet run --project editors/SFXEDTR/manual
```

The figures, walls and things of ActionRoguelite are cartoons, drawn from its text files:

```sh
dotnet run --project games/prototypes/ActionRoguelite/art -- games/prototypes/ActionRoguelite
```

What these programs share is in two projects, so each of them is short:

| Project | What it draws |
|---|---|
| `tools/Shvlchck.PixelArt` | Pixel art: people, animals, places and things seen from above, the same seen from the side in its folder `Side`, and large people in `Portraits` |
| `tools/Shvlchck.CartoonArt` | Cartoons: figures and things made of round shapes, surfaces that repeat in `Textures`, and flat shapes with smooth edges in `Flat`, which also draw most icons |

After a change there, run the programs above and the one of [the library of pictures](#the-library-of-pictures), and look at `git status`: a picture that changed is listed, and so are the files with the animations.

### The library of pictures

The pictures of our games that other games can use are in `editors/IMGEDTR/src/data/pictures`, and [this page](../man/Pictures.md) shows all of them. Each has a folder with these files:

| File | What it is | Who writes it |
|---|---|---|
| `card.json` | The name, a sentence, the kind, themes, style, view and size, the game it was drawn for, and whether it is Reserved | You |
| `recipe/` | The text files from which it is drawn. They are the same kinds of files as in the `art` folders of the games, with only what this picture needs | You |
| `<name>.png` | The picture. A person with many movements can have a second one, such as `<name>-actions.png` | The program |
| `<name>.json` | Where the movements or the pieces are in it. A picture that is only itself has none | The program |
| `movements.json` | How the joints of a cartoon figure move | You |

A cartoon for a map seen from above has `map-things.json` or `map-ground.json` in its recipe, and `cartoonMapThings` or `cartoonMapGround` on its card. `cartoon-barrel` is the simplest one, `cartoon-hedge` a row whose pieces join, and [The editors](systems/Editors.md) has the scale and the view for all of them. Put a new one into the village of `CartoonVillageTests` in `tests/Shvlchck.Graphics.Tests` too, which fails without it.

A cartoon that moves without joints has `things.json` and `motions.json`, and `cartoonMotions` on its card with the movement to show in `shows`. `cartoon-bee` is the example: each swing names parts, the place around which they turn, and how far. Draw it large with only two frames first, to see both ends of a swing.

A card can also say `recoloredFrom`, with the name of another picture. IMGEDTR writes it when it saves a picture in new colors.

`isNew` marks a picture until the user keeps it in the **New** tab of IMGEDTR, and `redo` has what they want drawn again. A picture that somebody adds by dragging a PNG onto IMGEDTR has no `recipe/`, and `IMGEDTR` as its game. Draw nothing over it.

One program draws all of them, their small images, the page and the web pages. It takes about a minute and a half. With names at the end, it draws only those:

```sh
dotnet run -c Release --project editors/IMGEDTR/art -- .
dotnet run -c Release --project editors/IMGEDTR/art -- . apple-tree rat
```

To get a picture in other colors beside the first one, use **Change colors** in [IMGEDTR](../../editors/IMGEDTR/docs/man/Change-Colors.md), and then run the program with the new name. To correct a color of a picture itself, change it in its own `recipe/colors.json` and run the program. No game changes, because each has its own copy.

The same program draws the cartridge and the icon of IMGEDTR, from pictures of the library. Another one makes the pictures of [its manual](../../editors/IMGEDTR/docs/man/README.md), with the editor without a window. A word at the end, such as `-- Map`, makes only the pictures with that word in their name:

```sh
dotnet run -c Release --project editors/IMGEDTR/art -- . --cartridge
dotnet run -c Release --project editors/IMGEDTR/manual
```

**To add a picture,** for example with the last step of a new game:

1. Make a folder with the name of the picture in small letters. A cartoon begins with `cartoon-`, and pixel art from the side with `side-`.
2. Copy the card of a picture of the same kind, and write what can be seen. Only what another game could use belongs here, so leave out marks on the screen, cards and painted scenes of a story. Main characters get `"isReserved": true`.
3. Put what it is drawn from into `recipe/`. Things that belong together, such as a chest that is shut and open, are one picture, and the name of each is its role. A single thing has the role `whole`.
4. Run the program with its name. It says when the size on the card is wrong.
5. Look at it on the page, and read your sentence again.
6. Run the tests. They draw every picture again and compare it with the saved one:

```sh
dotnet test -c Release --project tests/Shvlchck.PictureLibrary.Tests
```

[Its rules](../../.github/agents/SHVLCHCK-Pictures.agent.md) say what must stay as it is.

In `Draw`, a text goes on the screen, in pixels from the top left, or in the world:

```csharp
Text score = new(font, "Score 100") { Position = new Vector3(20f, 10f, 0f), LineHeight = 40f };
frame.DrawOnScreen(score);
```

`score.Measure()` gives its size, `WrapWidth` starts new lines, and `Alignment` centers it. `frame.DrawOnScreen` also draws sprites. A font is a PNG with white characters and a JSON file that says where each one is. `games/Starter/src/data/fonts/plain.json` is a complete example.

## Make the web pages of the manuals

The engine and the editors have their manuals as web pages in `docs/html/`, beside `docs/man/`. A game has none here, because its pages are only in its download. Make the pages again in each round before a release, after the manuals were reviewed:

```sh
dotnet run --project tools/Shvlchck.Cli -- manual .
dotnet run --project tools/Shvlchck.Cli -- manual editors/SFXEDTR
dotnet run --project tools/Shvlchck.Cli -- manual editors/IMGEDTR
dotnet run --project tools/Shvlchck.Cli -- manual editors/Shelf
```

The first and each of the other commands also make `docs/index.html`, the start page that links to all of these pages. It is made from the manuals that exist and from the sentences in `docs/index.json`, so nobody changes it by hand. A new page of the engine's manual needs a sentence there, and a test says so.

Between two releases they may be older than the manual. A test compares them only when the version of the engine ends with 0, as every version on `main` does. Another test always checks that every manual can become a web page, so it also finds links that lead nowhere.

## Play a game without a window

The run command plays a game much faster than real time, with a recording or a script as its input. It prints what the game reports about itself and saves pictures of the steps you choose:

```sh
dotnet run --project tools/Shvlchck.Cli -- run games/Spaces --steps 120 --screenshots 0,60,end
```

The result is in `artifacts/runs/Spaces/`. The same program, data, input and `--seed` give the same `state.json` every time on the same computer. [The command line tool](../man/Command-Line.md) lists the options and every other command, and [the guide for AI models](../man/AI-Guide.md#play-without-a-window) explains them and the scripts.

A game decides what it reports in `ReportState`. `ReportState` in `games/Starter/src/StarterGame.cs` is a small example. In a test, `HeadlessGame.Start(start => new MyGame(start))` plays the real game the same way.

The list `sounds` in `state.json` says which effects and music started, in which step, and how loud, and when a sound that goes on stopped. In a test, `PlayedSounds` of `HeadlessGame` has the same list. Nothing is collected while a person plays.

## Walk through the games like a person

Runs without a window do not test the window, the way from a key into the game, or the picture that arrives on the screen. This program does. It opens Common Ground and Starter in a real window, goes into every space, presses the buttons that the space explains with the keyboard, the mouse or a gamepad, and compares everything with the last good walk:

```sh
dotnet run --project tools/Shvlchck.Walk
```

It takes about four minutes. You can go on working, because the window stays behind the others, makes no sound, and never uses your mouse or keyboard. Do not close or minimize it. At the end, it names every place that is different, what was pressed there, and both pictures. `artifacts/walk/walk.html` shows a picture of every space and marks those that are different.

For only some places, name them, or the beginning of their names:

```sh
dotnet run --project tools/Shvlchck.Walk -- spaces/fights starter/settings
```

When a space should look or play differently now, look at the new pictures on the page, and then save them as the good ones. They are in `tools/Shvlchck.Walk/Good`:

```sh
dotnet run --project tools/Shvlchck.Walk -- spaces/fights --accept
```

A new space is found by itself. It only needs its good picture, saved in the same way. **Run the whole walk before every release,** and after a change to the window, the input or the game loop. It never runs with `dotnet test`. It hears no sounds, drags nothing, and cannot say whether something looks good.

## Record a game and play it back

Every game can write down what the player does and play it back in the window. The recording ends when the window closes:

```sh
dotnet run --project games/Starter/src -- --record artifacts/my-game.json
```

```sh
dotnet run --project games/Starter/src -- --play artifacts/my-game.json
```

A recording that is already there is replaced only when the new one is complete, so it stays when the game cannot start.

A recording starts like a new player and does not change the settings or results that are kept. It also holds the number that the random numbers follow from. It gives the same game only with the same program and data files. So a test that plays a recording fails after a change to the rules or the data, and the recording has to be made again.

## Change how manuals are read and shown

`src/Shvlchck.Manuals` reads a manual, splits it into pages, puts them on the screen line by line and moves around in them. `Shvlchck.Menus` draws the pages in games and `Shvlchck.Panels` in editors, and the `manual` command makes web pages with the same reader. These tests cover all of it:

```sh
dotnet test --project tests/Shvlchck.Manuals.Tests
dotnet test --project tests/Shvlchck.Menus.Tests
dotnet test --project tests/Shvlchck.Panels.Tests
dotnet test --project tests/Shvlchck.Cli.Tests
```

One of them shows every manual that a program has inside, page by page and at every text size. After a change to the reader, make the web pages before and after, and compare them. The pictures that the tests compare are changed as for [buttons and text fields](#change-buttons-and-text-fields).

## Change the guide for AI models

Every C# and JSON example in `docs/man/AI-Guide.md` is copied from a file that the tests build. The comment above an example names that file. Change the file first, then copy the new lines into the guide. `GuideTests.cs` in `tests/Shvlchck.Samples.Tests/Guide/` fails when the two differ, plays the examples and tries every script. `GuideCommandTests.cs` looks for commands and options that do not exist.

## Change how songs sound

`src/Shvlchck.Music` must give the same samples as the Soundtrack Editor, so a change there may not alter the order of a calculation or its number types. [Sound](systems/Sound.md) has the decisions about songs. Its tests compare it with files that the editor's own code made:

```sh
dotnet test --project tests/Shvlchck.Music.Tests
```

When the editor's sound or file format changes on purpose, make those files again with a copy of its repository. `tools/Shvlchck.SongReferences/Program.cs` has the command.

## Change how songs are composed

`src/Shvlchck.Composing` composes, changes, opens and saves the projects of the Soundtrack Editor. Games do not use it. The same seed must always give the same song, so a change may not alter which random numbers are drawn, or their order. The order of the notes counts too, because it decides which voice plays them. The tests compare whole saved files with those of the editor's own code:

```sh
dotnet test --project tests/Shvlchck.Composing.Tests
```

`tools/Shvlchck.ComposingReferences/Program.cs` has the command that makes those files again.

## Change how music follows the game

`GameMusic` in `src/Shvlchck.Music` decides which state and tune a song is asked for. Both Common Grounds and ActionRoguelite use it. The tests of the library check every request, its step and its volume. Until 27.1.0.11, six older games also had lists of what their music did, which left with them:

```sh
dotnet test --project tests/Shvlchck.Music.Tests
dotnet test --project tests/Shvlchck.ActionRoguelite.Tests
```

[Sound](systems/Sound.md) has the decisions about music that follows the game.

## Change the lists of results

`src/Shvlchck.Records` keeps the results of players in `results.json`. Its format must stay readable, because players have it. `tests/Shvlchck.Records.Tests` checks equal, damaged and missing results. The page that shows them is `ResultsMenu` in `src/Shvlchck.Menus`, and knows only lines of text.

## Change how voices sound

`src/Shvlchck.Voices` must give the same samples as the voice editor, so the same rule holds for it. [Sound](systems/Sound.md) has the decisions about voices, and [its rules](../../.github/agents/SHVLCHCK-Voices.agent.md) say what a change must keep. Its tests compare 160 lines with checksums that the editor's own code made:

```sh
dotnet test --project tests/Shvlchck.Voices.Tests
```

When the editor's sound or file format changes on purpose, make the checksums again with a copy of its repository. `tools/Shvlchck.VoiceReferences/Program.cs` has the command.

The mixer is shared by all games. After a change to `src/Shvlchck.Audio`, compare what it gives for recorded runs of several games from before and after, sample for sample.

## Change the tile maps and animations

`src/Shvlchck.TileMaps` and `src/Shvlchck.Animation` are carried only by games that name them in their project. The camera and the backgrounds for 2D levels are in `src/Shvlchck.Graphics`. [2D levels](../man/AI-Guide.md#2d-levels) in the guide shows how a game uses them, and [the rules for tile maps](../../.github/agents/SHVLCHCK-TileMaps.agent.md) say what a change must keep. Their own tests need no game:

```sh
dotnet test --project tests/Shvlchck.TileMaps.Tests
dotnet test --project tests/Shvlchck.Animation.Tests
```

`moving.run-and-jump.txt` and `moving.from-above.txt` of [the recorded runs](#the-recorded-runs-of-common-ground) show whether a change alters how somebody runs, jumps and walks.

## Change the particles

`src/Shvlchck.Particles` is carried only by games that name it in their project. Both Common Grounds and ActionRoguelite do, and so do the libraries for effects and for painted places. [Particles and shaking](../man/AI-Guide.md#particles-and-shaking) in the guide shows how a game uses it. A change to `ParticleCloud` can change pictures, so compare screenshots from before and after it. Its own tests need no game:

```sh
dotnet test --project tests/Shvlchck.Particles.Tests
```

## Change the special effects

`src/Shvlchck.Effects` plays the effects of SFXEDTR, and the command line tool compiles its folder `Files` too. [Their rules](../../.github/agents/SHVLCHCK-Effects.agent.md) say what a change must keep. After changing the C# types of the file, the tests say how to copy the new schemas. These tests cover all of it:

```sh
dotnet test --project tests/Shvlchck.Effects.Tests
dotnet test --project tests/Shvlchck.SFXEDTR.Tests
dotnet test --project tests/Shvlchck.Cli.Tests
```

Sounds that are made while they play are in `src/Shvlchck.SoundMaking`, and its folder `Making` has one class for each kind. The command line tool compiles that folder too. `SoundRules` in `src/Shvlchck.Effects` says which kind uses which values. After a change, run the tests, and then write a few sounds into WAV files and listen, because no test can say whether rain sounds like rain:

```sh
dotnet test --project tests/Shvlchck.SoundMaking.Tests
dotnet run --project tools/Shvlchck.Cli -- sounds editors/SFXEDTR/src/data/effects/sounds/steady-rain.json artifacts/steady-rain.wav
```

Places, rooms, doors and filters are in `src/Shvlchck.Audio/Rooms`. `SoundSpace` is what a game sees, `DoorWays` finds the way through the doors, `SoundWay` changes one sound on its way, and `RoomEcho` is the echo. A sound without a place never gets there, and a test compares it sample for sample with a mixer that has no rooms.

Water is drawn by `Water.frag.hlsl`, and `WaterRenderer` in `src/Shvlchck.Graphics/Rendering` gives it what it needs: the picture behind it, the distances, the mirror, which `WaterMirror` draws, and the rings. `WaterRipples` has the 24 waves of which the ripples consist, and the same number is in the shader. `BrightWater.frag.hlsl` is the same for bright light. A new number of `WaterLook` goes through `WaterLookPose` and `WaterUniforms`, and for effects into `WaterValues` and `EffectWater`. Look at a change in SFXEDTR, close to the water and far away, because the tests only find what is wrong and not what is ugly.

The sea and rivers have shaders of their own, `Sea`, `River` and `PatternedWater`, which compile `Water.frag.hlsl` with more switched on, so that a lake costs nothing for them. `SeaShape.hlsli` and `SeaWaves` work out the same waves from the same numbers, and a test compares the picture with C#: change both together. The number of waves is in both. `River` builds the mesh of a river, with the speed and the direction of the water at each corner. `MovingWater.hlsli` carries the ripples along, `Foam.hlsli` draws foam, and `LightPatterns.hlsli` the net of light on the ground.

Things with a `Material` have shaders of their own, `Material`, `BrightMaterial` and `BrightGlowingMaterial`, and glass has `Glass` and `BrightGlass`. A thing without a material never uses them. `MaterialRenderer` gives them the numbers, in `MaterialUniforms` and `MaterialViewUniforms`, whose sizes a test checks. `MaterialSurface.hlsli` puts them together: `MaterialPatterns.hlsli` has the patterns, `MaterialLight.hlsli` how the surface gives back light, and `MirroredSurroundings.hlsli` what it mirrors. `SurroundingsRenderer` draws the six sides of the surroundings with the same painters as the picture itself, `SwapSides` turns them the right way around, and `SoftenSurroundings` makes the soft copies for rough things.

To add a pattern, write its formula in `MaterialPatterns.hlsli` with the average that it becomes far away, and add its name to `MaterialPattern` in `src/Shvlchck.Graphics` and to `SurfacePattern` in `src/Shvlchck.Effects/Files/MaterialValues.cs`. Tests compare the two lists, and the average near and far.

A sky with only colors has the shader `Sky`. With a sun, clouds or anything else it has `PaintedSky` or `BrightPaintedSky`. `SkyLights.hlsli` has the sun, the moon, the stars, the northern lights and the rainbow, and `SkyClouds.hlsli` the clouds, which the sea reads from a small picture that `SkyMap` draws. `TimeOfDay` works out the numbers of a moment, and `DayColors` has the colors for each height of the sun: change a color there. `AirRenderer` draws fog and beams after the world: `AirSamples` walks along each way of sight at half size and reads the picture of the shadows, `AirBlur` takes the grain away, and `AirResult` makes it large again without edges. `PaintedSkyUniforms` and `AirUniforms` have tests for their sizes.

The wind is in `Rendering/WindState.cs` for C# and in `Wind.hlsli` for shaders. Change both together: `FoliageTests` compares them. `FoliageRenderer` draws copies of a mesh, grass and flags. Each has a vertex shader for its color and one that ends in `Place` for shadows and distances, because Direct3D 12 joins two shaders only when what the second one leaves out comes last. `CopySorter` puts copies into groups of neighbors, and `ViewLimits` leaves out the groups that nobody sees. `GrassScatterer` puts blades on a ground, and `Grass.vert.hlsl` bends them.

What falls is worked out in `Falling.vert.hlsl` from a number for each drop, and `WeatherRenderer` draws it. `RoofMap` is a picture of the world from straight above, taken once, and `OpenSky.hlsli` asks it what has no roof. Only pictures with a weather use the shaders whose names have `Weathered` in them, which share their formulas in `WeatheredGround.hlsli` and `SnowOnSurface.hlsli`. The others are untouched, so games without a weather look as before.

What the ground remembers is kept in C#, in three layers on one square of tiles: `DentLayer`, `TroddenLayer` and `StirredLayer`. A tile has a fixed place in the world and only changes its owner when the square moves, so nothing is ever copied. `GroundMemoryRenderer` sends the tiles that changed to the graphics card, and `GroundMemoryNumbers.hlsli` finds the cell for a place. `GroundMarks.hlsli` turns depths into light and shadow. Only pictures with a memory use the shaders with `Marked`, `Stirred` or `Trodden` in their names.

Water, falling things, fog, slime and jelly of a flat view count in C#: `WaterLine`, `FlatWeather`, `Slime` and `JellyWobble`. In a frame, each becomes a `FlatThing` in `FlatList`, and `FlatRenderer` draws it between the sprites of its layer. Water needs a copy of the picture below it, for the mirror and for what sways. `FlatStyle.hlsli` has what the three styles share: the pixel of the art for a place, steps of color, and edges that are hard or soft. A picture without any of them makes no copy and uses none of these shaders.

`src/Shvlchck.Floating` lets bodies of the physics float. It is a library of its own, because it needs the physics and the water, and neither needs the other:

```sh
dotnet test --project tests/Shvlchck.Floating.Tests
```

## Change the parts for games seen from above

Walking and finding a way (`src/Shvlchck.TopDown`), going between areas (`src/Shvlchck.Travel`), saved games (`src/Shvlchck.SavedGames`) and conversations (`src/Shvlchck.Conversations`) are four libraries that do not know each other. Only games that name them in their project carry them. [Games seen from above](../man/AI-Guide.md#games-seen-from-above) in the guide shows how a game uses them, and [their rules](../../.github/agents/SHVLCHCK-SeenFromAbove.agent.md) say what a change must keep. Their own tests need no game:

```sh
dotnet test --project tests/Shvlchck.TopDown.Tests
dotnet test --project tests/Shvlchck.Travel.Tests
dotnet test --project tests/Shvlchck.SavedGames.Tests
dotnet test --project tests/Shvlchck.Conversations.Tests
```

Chests, doors and quests are in `src/Shvlchck.Finds` and `src/Shvlchck.Quests`. Both work with the facts of a `GameMemory` and draw nothing. The check is `FindsCheck`, and `tests/Shvlchck.Quests.Tests/Trials` has the files that the formats were tried on, with what did not fit. A change there runs:

```sh
dotnet test --project tests/Shvlchck.Finds.Tests
dotnet test --project tests/Shvlchck.Quests.Tests
dotnet test --project tests/Shvlchck.Spaces.Tests
```

`moving.from-above` and `fights.from-above` in [the recorded runs](#the-recorded-runs-of-common-ground) show whether a change alters how somebody walks.

Drawing a map, with fences, things and people, is in `src/Shvlchck.MapViews`, and a story on a map in `src/Shvlchck.StoryMaps`. Their tests, and one that draws a whole map:

```sh
dotnet test --project tests/Shvlchck.MapViews.Tests
dotnet test --project tests/Shvlchck.StoryMaps.Tests
dotnet test --project tests/Shvlchck.Graphics.Tests -- --filter-class "*MapGroundDrawingTests"
```

## Change fights and enemies

`src/Shvlchck.Fights` knows only `Core`, so it works from above and from the side. `src/Shvlchck.Enemies` moves a crowd with tile maps and `Shvlchck.TopDown`. `src/Shvlchck.FightViews` draws a fight, and `src/Shvlchck.BattleViews` a battle in turns, both with `src/Shvlchck.MapViews`. Their tests are `FightSignsDrawingTests` in `tests/Shvlchck.Graphics.Tests` and `tests/Shvlchck.BattleViews.Tests`. [Fights](systems/Fights.md) and [The crowd](systems/The-Crowd.md) have the reasons. `src/Shvlchck.Platforming` runs and jumps, and the fights do not know it. `src/Shvlchck.FightViews` draws both, so the rules need no graphics. Their tests need no game:

```sh
dotnet test --project tests/Shvlchck.Fights.Tests
dotnet test --project tests/Shvlchck.Platforming.Tests
dotnet test --project tests/Shvlchck.Enemies.Tests
dotnet test --project tests/Shvlchck.Spaces.Tests
dotnet test --project tests/Shvlchck.Samples.Tests -- --filter-class "*RatGameTests" "*RidgePictureTests" "*BarnGameTests"
```

[The trials](../../tests/Shvlchck.Enemies.Tests/Trials/README.md) are enemies and weapons of many kinds of games as files. Look at them before you change a format. `RandomFightTests` play an hour of random fights, and `DuelTests` let each enemy of the trials fight the same duels and compare how they end. [The recorded runs](#the-recorded-runs-of-common-ground) show whether a change alters how somebody fights, runs and jumps. Start a game with `--show-boxes` to [see the boxes](../man/AI-Guide.md#see-the-boxes-of-a-fight). The last line plays and draws the fights of [the guide](../man/AI-Guide.md#fights-and-enemies), which use pictures of the library.

## Change Common Ground or what new games begin with

`new` copies `games/Blank`, and `add` copies places from `games/Spaces`, so a change to one of them changes the games that are made afterward. [New games](systems/New-Games.md) has the decisions, and [the Spaces agent](../../.github/agents/SHVLCHCK-Spaces.agent.md) the rules. A place that is added to `SpaceList` can be copied at once. This shows what a place brings along:

```sh
dotnet run --project tools/Shvlchck.Cli -- add fights/from-above --needs
```

The first two test projects are fast. The third one plays each place with only the data that `add` copies, which takes under a minute. The last one puts all places into one game, builds it and runs its tests, which takes a few minutes:

```sh
dotnet test --project tests/Shvlchck.Spaces.Tests
dotnet test --project tests/Shvlchck.Blank.Tests
dotnet test --project tests/Shvlchck.Places.Tests
dotnet test --project tests/Shvlchck.Cli.Tests -- --filter-class "*AllPlacesInOneGameTests"
```

## Change rooms in 3D, figures with joints and inventories

Eight libraries came from ActionRoguelite. `src/Shvlchck.MapRooms`, `src/Shvlchck.JointedFigures`, `src/Shvlchck.LevelPlans`, `src/Shvlchck.Inventory` and `src/Shvlchck.Numbers` do not know each other. `src/Shvlchck.InventoryViews` draws an inventory, and `src/Shvlchck.TrapViews` the traps of `src/Shvlchck.Traps`. [Rooms in 3D](../man/AI-Guide.md#rooms-in-3d) and [Things in a bag and a chest](../man/AI-Guide.md#things-in-a-bag-and-a-chest) in the guide show how a game uses them, [their rules](../../.github/agents/SHVLCHCK-RoomsAndThings.agent.md) say what a change must keep, and [Levels](systems/Levels.md), [Quests and things](systems/Quests-and-Things.md) and [Figures](systems/Figures.md) have the reasons. Their own tests need no game:

```sh
dotnet test --project tests/Shvlchck.MapRooms.Tests
dotnet test --project tests/Shvlchck.JointedFigures.Tests
dotnet test --project tests/Shvlchck.LevelPlans.Tests
dotnet test --project tests/Shvlchck.Inventory.Tests
dotnet test --project tests/Shvlchck.InventoryViews.Tests
dotnet test --project tests/Shvlchck.Numbers.Tests
dotnet test --project tests/Shvlchck.Traps.Tests
dotnet test --project tests/Shvlchck.Graphics.Tests -- --filter-class "*TrapViewDrawingTests"
```

The tests of ActionRoguelite and of Common Ground show whether a game still looks and plays the same. The person with joints in Common Ground is made from blocks:

```sh
dotnet run --project tools/Shvlchck.Cli -- figures games/Spaces
```

## Change the physics

`src/Shvlchck.Physics` moves balls and bodies, and only games that name it in their project carry it. [Physics](../man/AI-Guide.md#physics) in the guide shows how a game uses it, and [its rules](../../.github/agents/SHVLCHCK-Physics.agent.md) say what a change must keep. Its own tests need no game:

```sh
dotnet test --project tests/Shvlchck.Physics.Tests
```

`physics.balls-and-platforms.txt` and `physics.floating.txt` of [the recorded runs](#the-recorded-runs-of-common-ground) show whether a change alters how balls and bodies move. The two runs with cars show it for cars.

## Change the parts for cars and roads

Cars (`src/Shvlchck.Cars`), the camera behind them (`src/Shvlchck.ChaseCameras`) and roads (`src/Shvlchck.Roads`) are three libraries that do not know each other. Things beside a road (`src/Shvlchck.Roadsides`) use the roads, races (`src/Shvlchck.Races`) use cars, roads and the clock (`src/Shvlchck.Courses`), and the map, the dial and the words (`src/Shvlchck.RaceViews`) use the races. Only games that name them in their project carry them. [Cars and roads](../man/AI-Guide.md#cars-and-roads) in the guide shows how a game uses them, and [their rules](../../.github/agents/SHVLCHCK-Driving.agent.md) say what a change must keep. Their own tests need no game:

```sh
dotnet test --project tests/Shvlchck.Cars.Tests
dotnet test --project tests/Shvlchck.ChaseCameras.Tests
dotnet test --project tests/Shvlchck.Roads.Tests
dotnet test --project tests/Shvlchck.Roadsides.Tests
dotnet test --project tests/Shvlchck.Courses.Tests
dotnet test --project tests/Shvlchck.Races.Tests
dotnet test --project tests/Shvlchck.RaceViews.Tests
```

The tests of the races take about a minute, because computer drivers drive whole races on three tracks.

`racing.driving.txt` and `racing.a-race.txt` of [the recorded runs](#the-recorded-runs-of-common-ground) show whether a change alters how a car drives, how a road is built and how cars push each other.

## Change the parts for games with turns

Ways, sight, what each side has seen, pointing and the view on a grid (`src/Shvlchck.Grids`) and the computer opponent (`src/Shvlchck.TurnPlanning`) are two libraries that do not know each other. Battles in turns (`src/Shvlchck.Battles`) use both. Only games that name them in their project carry them. The tool that measures games (`tools/Shvlchck.Measuring`) is only for programs beside a game. [Games with turns on a grid](../man/AI-Guide.md#games-with-turns-on-a-grid) in the guide shows how to use them, and [their rules](../../.github/agents/SHVLCHCK-Turns.agent.md) say what a change must keep. Their own tests need no game:

```sh
dotnet test --project tests/Shvlchck.Grids.Tests
dotnet test --project tests/Shvlchck.TurnPlanning.Tests
dotnet test --project tests/Shvlchck.Battles.Tests
dotnet test --project tests/Shvlchck.Measuring.Tests
```

For battles, `RandomBattleTests` play thousands of random ones, and `OpponentTests` let the computer play against itself. [The trials](../../tests/Shvlchck.Battles.Tests/Trials/README.md) are battles of several kinds of games as files. Look at them before you change the format. [Fights](systems/Fights.md) has the reasons.

`OpponentTests` in the same folder show whether the computer still plays well. Whether it plays exactly the same can no longer be compared, because the balance program of Turned Earth left with the game. Measure a change to its strength with a small program and `tools/Shvlchck.Measuring`, as [the guide](../man/AI-Guide.md#measure-whether-a-game-is-fair) shows.

## Change the parts for card games

Decks, hands and piles (`src/Shvlchck.Cards`) know nothing of pictures. How cards lie, move and turn over (`src/Shvlchck.CardViews`) uses them, and so do the rules of a match (`src/Shvlchck.CardMatches`). The computer opponent (`src/Shvlchck.CardOpponents`) uses only what those rules show to everybody. Looking for cards and building decks (`src/Shvlchck.CardCollections`) uses the rules for decks and draws nothing. What a card looks like (`src/Shvlchck.CardFaces`) knows none of this, and gets only words, numbers and names of signs. Showing a match with effects (`src/Shvlchck.CardMatchViews`) connects the rules, the movement and the [effects](systems/Effects.md). The finished table (`src/Shvlchck.CardTables`) puts all of them but the decks and the opponent together. None of them knows [dragging](#change-drag-and-drop-and-the-soft-movements), and only games that name them in their project carry them. [Card games](../man/AI-Guide.md#card-games) in the guide shows how a game uses them, and [their rules](../../.github/agents/SHVLCHCK-Cards.agent.md) say what a change must keep. Their own tests need no game:

```sh
dotnet test --project tests/Shvlchck.Cards.Tests
dotnet test --project tests/Shvlchck.CardMatches.Tests
dotnet test --project tests/Shvlchck.CardOpponents.Tests
dotnet test --project tests/Shvlchck.CardCollections.Tests
dotnet test --project tests/Shvlchck.CardViews.Tests
dotnet test --project tests/Shvlchck.CardFaces.Tests
dotnet test --project tests/Shvlchck.CardMatchViews.Tests
dotnet test --project tests/Shvlchck.CardTables.Tests
```

## Change drag and drop and the soft movements

Drag and drop (`src/Shvlchck.Dragging`) is a library that only games which name it in their project carry. The soft movements (`SmoothedValue`, `SmoothedTurn` and `SmoothedPose`) are in `src/Shvlchck.Graphics`. [Drag things to places](../man/AI-Guide.md#drag-things-to-places) and [A value that follows a goal](../man/AI-Guide.md#a-value-that-follows-a-goal) in the guide show how a game uses them, and [their rules](../../.github/agents/SHVLCHCK-Dragging.agent.md) say what a change must keep. Their own tests need no game:

```sh
dotnet test --project tests/Shvlchck.Dragging.Tests
dotnet test --project tests/Shvlchck.Graphics.Tests
```

`SmoothedValue` also moves the camera of a 2D level (`LevelCamera`), which Common Ground uses. After a change to it, compare pictures of its spaces from before and after.

## Change buttons and text fields

The controls for editors and tools are in `src/Shvlchck.Panels`, and [their rules](../../.github/agents/SHVLCHCK-Panels.agent.md) say what a change must keep. Typing, the mouse wheel and windows for files go through `Shvlchck.Platform`, `Shvlchck.Core` and `Shvlchck.Engine`, and letters from `.ttf` files are in `src/Shvlchck.Graphics/Fonts`. These tests cover all of it:

```sh
dotnet test --project tests/Shvlchck.Panels.Tests
dotnet test --project tests/Shvlchck.SFXEDTR.Tests
dotnet test --project tests/Shvlchck.Core.Tests
dotnet test --project tests/Shvlchck.Platform.Tests
dotnet test --project tests/Shvlchck.Graphics.Tests
```

The look is compared with saved pictures at 100, 150 and 200 percent. When you change it on purpose, look at the new pictures `actual-*.png` beside the test program, and then copy them to `tests/Shvlchck.Panels.Tests/Pictures` without `actual-`. To see the real program, run `dotnet run --project games/Spaces/src` and open "Buttons for editors".

## Change the shelf

The shelf in `editors/Shelf` is started with `start/Windows/Shelf.cmd` on Windows and `start/MacOS/Shelf.command` on a Mac (the folder `start` has one such file for each program, see [its README](../../start/README.md)), or with `dotnet run --project editors/Shelf/src`. Its tests are in `tests/Shvlchck.Shelf.Tests`, and one of them makes a real game, so they take about a minute. It reads [New-Game-Prompt.md](../man/New-Game-Prompt.md) while it runs: keep the headings "From nothing to a game" and "The prompt", and write each step on one line.

The sizes and colors of the wooden case are in `src/data/case.json`, in pixels of a screen at 100 percent, and its pictures are in `img/wood`. `art/wood.py` made them from random numbers, so that they can be made again. It needs Python with NumPy and Pillow, which nothing else here does:

```sh
python editors/Shelf/art/wood.py editors/Shelf/img/wood
```

A test compares the sizes of the pictures with `case.json`. One pixel of a picture is one unit, so the wood is a little soft on a screen that is set to more than 100 percent.

## Change scenes and large figures

Scenes (`src/Shvlchck.Scenes`) and large figures (`src/Shvlchck.Figures`) are libraries that only games which name them in their project carry. [Stories with scenes and large figures](../man/AI-Guide.md#stories-with-scenes-and-large-figures) in the guide shows how a game uses them, and [their rules](../../.github/agents/SHVLCHCK-Scenes.agent.md) say what a change must keep. These tests cover both, with a whole story and the small example:

```sh
dotnet test --project tests/Shvlchck.Scenes.Tests
dotnet test --project tests/Shvlchck.Figures.Tests
dotnet test --project tests/Shvlchck.Samples.Tests
```

## Change painted places and first-time tips

Painted places (`src/Shvlchck.PaintedPlaces`) and tips (`src/Shvlchck.Tips`) know nothing of scenes or of each other, and only games that name them in their project carry them. [Painted places](../man/AI-Guide.md#painted-places) and [Tips for the first time](../man/AI-Guide.md#tips-for-the-first-time) in the guide show how a game uses them, and [their rules](../../.github/agents/SHVLCHCK-Scenes.agent.md) say what a change must keep. Their own tests need no game:

```sh
dotnet test --project tests/Shvlchck.PaintedPlaces.Tests
dotnet test --project tests/Shvlchck.Tips.Tests
```

`tests/Shvlchck.Samples.Tests` compares a painted hill with a saved picture.

## Change a shader

Shaders are small programs for the graphics card. They are the `.hlsl` files in `src/Shvlchck.Graphics/Shaders/`. Parts that several of them share are in `.hlsli` files there. The engine uses the converted files in `Converted/` next to them: `.dxil` for Direct3D 12 and `.msl` for Metal. After changing a shader, convert them all again and keep the new files:

```sh
dotnet run --project tools/Shvlchck.Cli -- shaders
```

This works on Windows only, and needs Visual Studio with **Desktop development with C++**. The first run downloads and builds the converter, which took about a minute. It is kept in `artifacts/native/shader-converter/` and is made from these parts:

| Part | Version |
|---|---|
| [SDL_shadercross](https://github.com/libsdl-org/SDL_shadercross) | Commit `45ffcfb83004651755c816c196666d0d7456ee63`. It has no releases |
| [SPIRV-Cross](https://github.com/KhronosGroup/SPIRV-Cross) | Commit `f11ba9f0b21ba8fc15153d50a2a1ae31ab1cf8f7` |
| [DirectXShaderCompiler](https://github.com/microsoft/DirectXShaderCompiler) | 1.9.2602 |
| [SDL3](https://github.com/libsdl-org/SDL) | 3.4.22 |

The download addresses and checksums are in `tools/Shvlchck.Cli/Shaders/ShaderConverterSource.cs`. `Converted/converted-from.txt` records which shaders and converter made the files, and a test fails when it is out of date.

Three things about the converter are easy to miss:

- **It leaves out what a pixel shader does not read.** Direct3D can connect the two shaders only when what is missing comes last. So a vertex shader that is used with several pixel shaders puts what only some of them read at the end, as `BrightMeshCorner.hlsli` does. Otherwise the pipeline cannot be made, and the message says only that a parameter is incorrect.
- **On a Mac, a texture that is only read with `Load` can get a wrong number,** because the converter counts it differently from the ones with a sampler. A test of the command line tool compares the numbers in the `.msl` files with those in the `.hlsl` files.
- **A row of a matrix that is read both in a branch and after it can become a pointer,** such as `constant float4*(...)`. A Mac refuses that, and Windows does not notice. Read the row once, before the branch, as `PatternPainting.vert.hlsl` does. The same tests find this mistake.

Bright light has shaders of its own, whose names begin with `Bright`. When you change how something is drawn in plain light, look at both. `ScreenLight.hlsli` has the curve that turns bright light into colors for the screen. [Light and weather](systems/Light-and-Weather.md) has the decisions about light.

Things that lamps light have shaders of their own too, so that a picture without lamps needs none of them: `LampLitMesh`, `LitSprite`, and the same with `Hazy` and `Bright`. `WorldLighting.hlsli` adds up the light for all of them. Its lamps come from `LampLight.cs` and `LampLightUniforms.cs`, in the same order.

### Add a painted pattern

Honeycomb, cracks, runes and the other patterns of magic have no picture files. `MixedPatterns.hlsli` has a formula for each. A formula says only how high the pattern is at a place, from 0 to 1. Colors, edges, the three styles, mixing, masks, growing and hits are done for it, and the same formula works on the ground, a wall, a ball, a band and a figure. To add one, such as ripples of sand:

1. Add a name and the next free number to `PatternForm` in `src/Shvlchck.Graphics/PatternForm.cs`, and the same name and number to `EffectPattern` in `src/Shvlchck.Effects/Files/PatternNames.cs`. That is 27. The sentence of the second one is shown in the editor. A test compares the two lists.
2. Add the number at the top of `MixedPatterns.hlsli`, a function such as `FindSand`, and a `case` in `FindHeight`. 0 is nothing, 0.5 is the edge in a style with hard edges, and 1 is the brightest place.
3. Choose where the function looks:
   - **`place.Solid`** is a place in a room. It has no seam on a ball, so take it when you can. `FindLumpsAt` and `FindCellAt` use it. Then name the pattern in `Lift`, so that it can flow up through a ball.
   - **`FindTile`** gives rows of tiles, for signs that repeat.
   - **`FindAround`** gives the direction and the distance from the middle, for what has a middle. When `Repeat` counts something, such as the rays, name the pattern in `IsCount`, so that a large figure does not get more of them.
4. Draw lines with `FindLine`. It keeps them at least as wide as a pixel of the art. When the pattern has pieces, give each a number for chance in `Piece`, and it can grow piece by piece.
5. Say in `FindPixelsOfPiece` how many pixels one piece needs in pixel art. Without that, small pieces turn into noise.
6. A sign that repeats needs a place in the middle of a band: add it to `isRowOfSigns` in `PatternPainting.frag.hlsl`.
7. Convert the shaders, as above, and save the schemas again, which a failed test explains.
8. Look at the pattern in the chooser of SFXEDTR. When its small picture shows too much or too little, give it a line in `FindRepeat` of `PatternPictures`.

`PatternDrawingTests` then checks the new pattern by itself: whether it is seen in all three styles, keeps to whole pixels in pixel art and has no seam on a ball.

**A mask** says which part of a painting shows its pattern, such as a ring. To add one, give it the next number in `PatternMask` and in `EffectPatternMask`, and a `case` in `PaintFlat` of `PatternPainting.frag.hlsl`. The next number is 7, which `BandMask` has now. That one is only for bands and in no file, so move it up by one, in `PatternInstance.cs` and in the shader.

### Add a look of the whole picture

An old TV, rain on the lens and the others are in one shader, `PictureLooks.frag.hlsl`. To add one, such as a kaleidoscope:

1. Write a record struct with its numbers in `src/Shvlchck.Graphics`, like `FisheyeLens`, and add it to `PictureLooks`. Say there and in [the guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture) at which place in the fixed order it comes.
2. Add its numbers to `PictureLooksUniforms` and to the shader, in the same order. At strength 0, the picture must stay the same.
3. For effects, add the name to `ScreenForm` and the numbers to `ScreenValues` in `src/Shvlchck.Effects/Files/PictureValues.cs`, with the list that says which numbers belong to it, and use them in `EffectScreen`. Decide there what calm effects do.
4. Say in `FindBestBackdrop` of `EffectStage` in the editor where it is seen best, and write a recipe.
5. Convert the shaders, as above, and save the schemas again, which a failed test explains.

**A change from one scene to the next** is in `PictureChange.frag.hlsl`. It gets a name in `ChangeForm`, and one in `PictureValues.cs`. At 0 it must show exactly the old picture, and at 1 exactly the new one. `PictureChangeDrawingTests` checks this for every name.

### Add a painted shape

Clouds, glows, rings, stars, bands, marks and warning areas are not mixed. `PaintingPatterns.hlsli` has a formula for each, and one formula is enough for every way in which they are drawn. To add one that is not a pattern but a shape of its own:

1. Add a name and the next free number to `PaintingPattern` in `src/Shvlchck.Graphics`. That is 13. 4 and 5 are not free, because they are the two kinds of bands (`BandPattern` and `BladePattern` in `PaintingInstance`).
2. Add the same number at the top of `PaintingPatterns.hlsli`, a method such as `PaintSpiral`, and a `case` in `Paint`. The method gets a place from -1 to 1 to the right and up. In pixel art, it is already the middle of a pixel of the art.
3. Use the methods there for edges and steps: `FindInside` makes an edge soft or hard, and `StepAlong` cuts a change into the few colors of a style. Then all three styles work.
4. Say in `Painting.Detail` what that number means for the new pattern, and use `Wear` for how it goes away.
5. Convert the shaders, as above.
6. For effects, add the name to `ShapeForm` in `src/Shvlchck.Effects/Files/PaintedParts.cs` and to `ReadyShape` in `src/Shvlchck.Effects/Playing/ReadyPart.cs`, which turns it into a `PaintingPattern`. A value that only this pattern has gets a check in `PartChecker`. Save the schema again, which a failed test explains.
7. Add it to `PaintingDrawingTests`: they check every pattern for whole pixels in pixel art, few colors in a cartoon, and no garbage.

## Change a saved picture

The tests compare some examples of the guide with the pictures in `tests/Shvlchck.Samples.Tests/Pictures/`. When a picture should change, save new ones, look at them, and only then replace the old ones.

The `Forest` pictures show light, shadows and standing sprites. They come from `Guide/ForestGame.cs`, an example in the guide. When they differ, the test saves the new ones as `actual-Forest-*.png` in its build folder, and its message says where. Look at them, and then copy them over the old ones without `actual-`.

The `PixelArt` pictures come from `Guide/PixelArtGame.cs` and work the same way. The code that compares pictures is in `tests/Shared/`, and several test projects share it.

## Export a program

Exporting makes a program that runs on its own, without .NET or any other file. Windows programs are exported on Windows, and Mac programs on a Mac. It also needs:

- **On Windows:** Visual Studio with **Desktop development with C++**.
- **On a Mac:** Apple's command line tools (`xcode-select --install`) and [CMake](https://cmake.org/download).

```sh
dotnet run --project tools/Shvlchck.Cli -- export games/Starter
```

The data is checked first, and a problem stops the export. The first export downloads SDL3's source and builds it, which can take a few minutes. [Exporting a game](../man/Exporting.md) explains names, icons, licenses and what players see. The zip is named after the project, and the program inside after the `title` in `game.json`:

| System | Exported program |
|---|---|
| Windows | `games/Starter/release/Starter.zip` |
| macOS | `games/Starter/release/Starter-macOS.zip` |

Git ignores these zips. For a release, export with `--to artifacts/for-release/<version>`, put every program that we offer there, and publish them on GitHub's Releases page as one release whose tag is the version. The READMEs link to `releases/latest/download/<Name>.zip`, so every release needs all of them, and no other release may be the latest.

The files in `artifacts/publish/` are for finding the cause of a crash. Players do not need them.

### Publish a release

Each version that we release gets one release on GitHub's Releases page, with the download of every program that we still offer. Today these are SFXEDTR, IMGEDTR, Starter and ActionRoguelite. An AI model prepares the files and the text, and never publishes anything.

1. Push `development`, and bring it into `main`.
2. Open [the page for a new release](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases/new). In the list of tags, type the version, such as `27.1.1.0`, and choose **Create new tag**. The target is `main`.
3. Type the version as the title too, and paste the text.
4. Open the folder `artifacts/for-release` with the version, select all files, and drag them into the box for files. Wait until all are uploaded.
5. Leave the tick at **Set as the latest release**, and click **Publish release**.
6. Open every download link once. The links lead to `releases/latest/download/`, so a program that is missing leaves a dead link.

- **No other release may be the latest,** such as `video-decoders-1`, which has the video decoders. Take that tick away there.
- **Mac versions are added to the same release later:** open it, click the pencil, drag the `-macOS.zip` into the box, and click **Update release**. The READMEs link to the Releases page for them, because a direct link would lead nowhere until there is one.

## Change the engine's intro

`src/Shvlchck.Videos` reads the two videos in `media/EngineIntroVideo` and decodes them with dav1d and Opus. `Mp4` reads the file, `Decoders` calls the libraries, and `VideoStream` decodes on a thread of its own. The library is only for the engine: it has no public types, and reads only what these two files use. `src/Shvlchck.Engine/Intro` decides when the intro plays and when it ends, and `VideoPainter` in `src/Shvlchck.Graphics` draws the pictures.

```sh
dotnet test --project tests/Shvlchck.Videos.Tests
```

These tests and `--intro` need the libraries once, from `decoders` or `decoders --build`. Without them, the tests that decode are skipped. [Video decoders](Video-Decoders.md) says how the libraries are built and published. A game without `engineIntro` has none of this in it: the switch `Shvlchck.EngineIntro` removes the code while exporting, and `build/Shvlchck.Game.targets` adds the libraries and the video only when the switch is on.

## A game outside the repository

A game that `new` makes in another folder may never change a file of the engine, because other games use the same one. A `ProjectReference` to a library would write its `bin` and `obj` folders here, so such a game has none:

1. The game's `Directory.Build.props` reads the path in `engine-folder.txt` and imports `build/Shvlchck.OutsideGame.props`. A wrong path is the error `SHV1006`.
2. Before the game is compiled, `build/Shvlchck.OutsideGame.targets` builds `build/Shvlchck.AllLibraries.csproj`, with all libraries in `src/`. Their output goes to `artifacts/engine/` of the game.
3. The game uses the finished libraries from there. An export leaves out those that the game does not use.
4. The `engine` project in the game's folder does the same with `tools/Shvlchck.Cli` and starts it. The commands find out with `Setup/Workplace.cs` where the game is, and save everything there.

An editor knows the engine's types after the first build. The files that every such game gets are in `tools/Shvlchck.Cli/New/OutsideGame/`, and the rest is a copy of `games/Blank`. A new library needs no change here. `OutsideGameBuildTests` really makes, builds, tests and plays such a game, and compares every file of the engine before and after.

## Automatic builds

After a push to `development` or `main`, GitHub builds, tests and exports Starter on Windows. It also starts the exported game alone in another folder, but a failure there does not turn the run red, because GitHub's computers may have no usable graphics card. The step **See whether the exported game starts** has the answer. To get the exported program, open the repository's **Actions** tab, choose the newest **Build and export** run and look under **Artifacts** at the bottom. The steps are in `.github/workflows/build.yml`.

Nothing is built on a Mac automatically. Mac versions are built and tested by hand on a Mac, with `dotnet test` and then the [export command](../man/Exporting.md).

### The recorded runs of Common Ground

`RecordedRunTests` in `tests/Shvlchck.Spaces.Tests` play eight spaces of Common Ground with fixed keys: running and jumping, walking from above, balls and platforms, floating, driving, a race, and a fight of each kind. They fail when a number in every 30th step is more than 0.01 away from the saved one, so a change that should not alter how things move has to leave them green.

They also write every digit into `artifacts/recorded-runs`, as `racing.driving.txt` and so on. To see whether even the last digit stayed the same, keep a copy of that folder before a change and compare it afterwards. To see whether Windows and a Mac give the same results, run the tests on both and compare the files.

When a change alters a run on purpose, the message of the failed test says how to keep the new one. Play that space first, because no test can tell how a movement feels.

## Contributing

SHVLCHCK is an open source project, and contributions are welcome.

Please follow these steps:

1. **Search existing issues** before opening a new one to avoid duplicates.
2. **Open an issue** to discuss the change you want to make.
3. **Fork the repository** and create a feature branch from `main`.
4. **Make your changes** — keep commits focused and write clear commit messages.
5. **Run the test suite** and ensure all tests pass before submitting.
6. **Open a pull request** against `main` and fill in the pull request template.

* [Code of conduct](https://github.com/APrettyCoolProgram/.github/blob/main/.github/CODE_OF_CONDUCT.md)
* [Contributing guidelines](https://github.com/APrettyCoolProgram/.github/blob/main/.github/CONTRIBUTING.md)
* [Issue templates](https://github.com/APrettyCoolProgram/.github/blob/main/.github/ISSUE_TEMPLATE/)
* [Pull request template](https://github.com/APrettyCoolProgram/.github/blob/main/.github/PULL_REQUEST_TEMPLATE/)

***

❰ [Back to repository main page](../../README.md)
