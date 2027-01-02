# Making a game with SHVLCHCK: a guide for AI models

You have not seen this engine before, so do not guess names from other engines. This page has what you need for a small game. Read all of it once before you write code.

SHVLCHCK is a set of C# libraries (.NET 11) for 2D and 3D games on Windows and macOS. It has no editor for whole games. A game is a normal C# program with a folder of JSON files, pictures and sounds next to it.

- Run the commands as this page shows them from the repository folder, the one with `Shvlchck.slnx`. A game in a folder of its own has [other commands](#where-the-game-is).
- Do not add packages or other libraries, and do not change the engine in `src/` to make a game work.
- **Use only systems that the engine has.** Before you write code, compare what the game needs with [the list of systems](Engine-Systems.md). If one is missing, such as a shop or experience, stop and tell the user. Never build it in the game, and do not copy it from an older game.
- **Copy from `games/Spaces`, which is Common Ground, and from no other game.** It is a map with a small space for each system, and all of its systems are the engine's. Never copy its files by hand: [the command `add`](#take-places-from-common-ground) copies a space with everything that it needs. [Its manual](../../games/Spaces/docs/man/README.md) lists the spaces, and the `README.md` beside the code of each one says what usually goes wrong. The games in `games/prototypes` are older, and some have systems of their own.
- **Whatever another game could use too belongs in the engine,** also a part that draws, such as fences that join or the bar of a boss. Look for it in the list before you write it. What makes your game itself stays in the game: its story, how points count, its levels and its pictures.
- `AGENTS.md` has the rules for the folder that it is in. That of the repository also counts for the games in it.

**Find your place again**

| When you need to | Read |
|---|---|
| Start a project | [Which systems there are](Engine-Systems.md) · [Where the game is](#where-the-game-is) · [Take places from Common Ground](#take-places-from-common-ground) · [Commands](#commands) · [The files of a game](#the-files-of-a-game) |
| Make one change and check it | [Work in small steps](#work-in-small-steps) · [Play without a window](#play-without-a-window) · [Read the results](Reading-a-Run.md) · [Test](#test) |
| Put something on screen | [Draw](#draw) · [Pictures from the library](#pictures-from-the-library) · [A picture instead of a block](#a-picture-instead-of-a-block) · [Soft movement](#a-value-that-follows-a-goal) · [Input](#input) · [Drag and drop](#drag-things-to-places) · [Menus](#menus) · [Settings](#a-page-for-settings) · [Buttons and text fields](#buttons-sliders-and-text-fields) · [Sound](#sound) |
| Choose the parts of a game | [2D levels](#2d-levels) · [Run and jump](#run-and-jump) · [Games seen from above](#games-seen-from-above) · [Which parts for which game](#fights-and-enemies) · [Quests and chests](#quests-doors-keys-and-chests) · [A bag](#things-in-a-bag-and-a-chest) · [Upgrades](#numbers-that-things-and-upgrades-change) · [Rooms in 3D](#rooms-in-3d) · [Stories](#stories-with-scenes-and-large-figures) · [Painted places](#painted-places) · [Cards](#card-games) · [Turns](#games-with-turns-on-a-grid) · [Physics](#physics) · [Cars and roads](#cars-and-roads) |
| Keep a game repeatable | [Data files](#data-files) · [Player files](#what-is-kept-for-the-player) · [Tips](#tips-for-the-first-time) · [Files beside the game](#files-beside-the-game) · [Files that players change](#files-that-players-change) · [Random numbers](#random-numbers) · [Report the state](#report-the-state) |
| Find a problem | [Common mistakes](#common-mistakes) · [Limits](#what-the-engine-does-not-have) · [Larger examples](#larger-examples) |
| Make an editor or a tool | [Buttons, sliders and text fields](#buttons-sliders-and-text-fields) · `editors/SFXEDTR` |
| Give the game to players | [Export](#export) · [Before you give it to players](Exporting.md#before-you-give-it-to-players) |

## Where the game is

A game is in one of two places, and works the same in both:

- **In a folder of its own**, anywhere on the computer. Choose this unless you were asked to add a game to the engine's repository. The folder has an `AGENTS.md` and a file `engine-folder.txt` with the path of the engine. Never change anything in the engine's folder. If you cannot read it, or the engine lacks something, say so.
- **In the engine's repository**, in `games/<Name>`, beside Common Ground and the other games that come with the engine. The rule about missing systems is the same there. Only [the games with which the engine grows](Engine-Systems.md#the-engines-own-games) are an exception.

This makes a game in a folder of its own. Run it in the engine's folder, and everything else in the game's folder. The folder must be new or empty:

```sh
dotnet run --project tools/Shvlchck.Cli -- new StarCatch "C:/Games/Star Catch"
```

This guide shows the paths and commands of a game in the repository. For a game in a folder of its own, change them like this:

| In this guide | In the folder of the game |
|---|---|
| `dotnet run --project tools/Shvlchck.Cli -- check games/StarCatch` | `dotnet run --project engine -- check .` The other commands change in the same way |
| `dotnet run --project games/StarCatch/src` | `dotnet run --project src` |
| `dotnet test --project tests/Shvlchck.StarCatch.Tests` | `dotnet test` |
| `games/StarCatch/src/`, `games/StarCatch/docs/`, `games/StarCatch/release/` | `src/`, `docs/`, `release/` |
| `tests/Shvlchck.StarCatch.Tests/` | `tests/` |
| `artifacts/` | `artifacts/`, also in the game's folder |
| A `ProjectReference` to one of the engine's libraries | Nothing. The game already has all of them, and adding one is an error |
| `"$schema": "../../../../schemas/input.schema.json"` in `data/` | `"$schema": "../../engine/schemas/input.schema.json"` |
| A line in `games/README.md` | Nothing |

All other paths, such as `src/Shvlchck.Engine`, `schemas/` and `games/Spaces`, are in the engine's folder. Read them there.

### Take places from Common Ground

A new game is nearly empty. It has a window, a title screen, settings with the keys, a manual and one empty screen to play on, and all of that works. Do not write a fight, a quest, a bag or a card table from nothing. Copy the place of Common Ground that is closest to what the game needs, and change it:

1. List the places. Each has a sentence that says what is in it:

   ```sh
   dotnet run --project tools/Shvlchck.Cli -- add
   ```

2. Copy the ones that the game needs, one after the other. A place brings its code, data, schemas, sounds, keys, libraries and tests:

   ```sh
   dotnet run --project tools/Shvlchck.Cli -- add fights/from-above games/StarCatch
   dotnet run --project tools/Shvlchck.Cli -- add quests-and-things/quests-keys-and-chests games/StarCatch
   ```

   In a game with a folder of its own, this is `dotnet run --project engine -- add fights/from-above`.

3. Run the tests. They pass right away. Each place has a line on the title screen, and `-- fights/from-above` after the command that starts the game begins right there.
4. Read the page that the command names, such as `games/Spaces/src/Fights/README.md`. It says which file to change for what, and what usually goes wrong.
5. Put the places together into your game. They are separate at first, and `SpaceList.cs` is the list. For a fight with a quest in it, choose the place that is closest to the game, such as the fight. Bring the parts of the other one into it: the lines that make them, step them and draw them. Then take the lines of the places that nobody needs any more out of `SpaceList.cs`, and delete their folders and tests.
6. Replace the stand-ins. Everything is made of blocks and plain sounds, and the next command lists what is left. [A picture instead of a block](#a-picture-instead-of-a-block) shows how:

   ```sh
   dotnet run --project tools/Shvlchck.Cli -- placeholders games/StarCatch
   ```

   A file, such as a sound, is replaced with one command, which changes its name everywhere. The new file is in the data folder already:

   ```sh
   dotnet run --project tools/Shvlchck.Cli -- swap placeholder_sword sounds/my-sword.wav games/StarCatch
   ```

A place is a class with the interface `ISpace`. It is made from `SpaceTools`, which has the data, the graphics card, the sound and the random numbers. `Step` goes on with the rules, `Draw` only shows, and `ReportState` says what is true, for `run` and the tests. A place ends by itself when `IsOver` is true, and the title screen comes back.

More than blocks is in the engine too: [a map with pictures](#draw-a-map-seen-from-above), [heroes, enemies and hearts](#draw-heroes-enemies-and-hearts), [night and lamps](#night-lamps-and-glow) and [music that follows the game](#music-that-follows-the-game). **Look at the two libraries before you draw something yourself or leave it plain:** [`pictures`](#pictures-from-the-library) has people, animals, houses and things, and [`effects`](#play-an-effect-from-the-library) has sparks, smoke, fire, rain and many more.

**Make the title screen your own.** That of a new game is plain and dark, so every game looks the same at first. Its heading, colors and places are in `src/data/menus.json`. When you add a `note` below the heading, move the lines down with `itemsTop`, such as from 190 to 250. Otherwise the note lies on the first one.

When you draw pictures with a program of your own, keep that program in the folder of the game, such as in `art/`. Otherwise nobody can change the pictures later.

### Music, best times and pictures from the start

`new` can give the game more than the empty screen. Its last lines name what there is:

```sh
dotnet run --project tools/Shvlchck.Cli -- new StarCatch "C:/Games/Star Catch" --with music,best-times,pictures
```

`music` is a song that follows the game, `best-times` is a clock with a list of the best times, and `pictures` is a village from the library in which somebody walks around. Take them when they fit the game. [The page about the commands](Command-Line.md#new) says more.

## Commands

If the build says that SDL3 is missing, run this once: `dotnet run --project tools/Shvlchck.Cli -- setup`

```sh
dotnet run --project tools/Shvlchck.Cli -- new StarCatch
dotnet run --project games/StarCatch/src
dotnet run --project tools/Shvlchck.Cli -- check games/StarCatch
dotnet run --project tools/Shvlchck.Cli -- run games/StarCatch --steps 120 --screenshots end
dotnet test --project tests/Shvlchck.StarCatch.Tests
dotnet run --project tools/Shvlchck.Cli -- export games/StarCatch
```

1. **new** makes a nearly empty game that works: a title screen, settings, a manual, a pause menu, and one empty screen to play on. [Take places from Common Ground](#take-places-from-common-ground) says how it becomes your game.
2. **dotnet run** opens the window. This is for people. You cannot see it, and it does not end by itself.
3. **check** reads all data files without starting the game, and lists every mistake with its file and line.
4. **run** plays the game without a window. This is how you see what your game does.
5. **dotnet test** runs the game's tests. Plain `dotnet test` runs those of the whole repository.
6. **export** makes the game for players, as a zip in `games/StarCatch/release/`. It takes a minute or more. On Windows it needs Visual Studio with "Desktop development with C++". [Exporting a game](Exporting.md) has the details.

## Work in small steps

1. Change one thing in the rules, the picture or the data.
2. Use **run** with written input that reaches the change. Read the state that it prints, and open the screenshots and look at them.
3. Write a test for the rule.
4. Use **check** after changing data.

A run without a window lists which sounds started, but it cannot tell you how the game sounds or feels. Say in your report that a person has to try that.

## Play without a window

```sh
dotnet run --project tools/Shvlchck.Cli -- run games/StarCatch --input play.txt --steps 600 --seed 7 --screenshots 0,60,end
```

| Option | Meaning |
|---|---|
| `--steps <number>` | How many steps to play. 60 steps are usually one second. Without it, as many as the input has |
| `--input <file>` | What the player does: a script (`.txt`) or a recording (`.json`). After its end the player does nothing |
| `--seed <number>` | What the random numbers follow from. It is 0 if you leave it out |
| `--screenshots <steps>` | After how many steps to save a picture. 0 is before the first step, and `end` is after the last one |
| `--size <size>` | The size of the pictures, such as `640x360`. Without it, the size of the window |
| `--output <folder>` | Where to save. Without it, `artifacts/runs/<Name>`, which is emptied first |

Give `--steps`, `--input` or both. The command prints the final state as JSON, and saves it in `state.json` together with the state at each screenshot. The pictures are next to it, such as `step-60.png`. The command also prints how often each sound file started. The list `sounds` in `state.json` has every effect and all music that started, with the step, file, volume, pan and pitch. A sound that goes on has `isLoop`, and `stoppedStep` once it was stopped. Its volume, pan and pitch are those at its start. The steps are counted like the screenshots, so a sound of step 60 belongs to what `step-60.png` shows, and 0 is while the game loads. The same program, data, seed and input give the same `state.json` every time on the same computer.

| Exit code | Meaning |
|---|---|
| 0 | All went well |
| 1 | A problem that is not in the game's code, such as a mistake in a data file or script |
| 2 | Wrong options |
| 3 | The game's code threw an error, or one step took longer than 30 seconds. The message names the step |
| 4 | The game does not build. The errors of the compiler follow |

A script has one instruction on each line. The names are the actions in the game's `data/input.json`:

```text
# Everything after a # is a comment.
wait 30 steps
press menu-select
hold move-left for 45 steps
hold move-right and move-up for 10 steps
hold move-left at 0.5 for 20 steps
move mouse to 640 360
wait 1 step
lose focus
wait 1 step
```

- A new game starts on its title screen, where "Play" is already selected. So a script starts with `press menu-select`.
- `press` takes two steps: one with the key down and one with it up. All other keys are up during both.
- `at 0.5` is a stick that is pushed halfway.
- `move mouse` takes no step, so another instruction must follow. The numbers are pixels from the left and from the top.
- `drop file songs/castle.txt` is the player dragging a file onto the window. The path starts at the folder of the script, or is a whole one, and can have spaces. It takes no step either. [Files that the player drags onto the window](#files-that-the-player-drags-onto-the-window) says what a game does with it.
- `lose focus` is the player switching to another window. It takes no step either. In the next step, `input.WasFocusLost` is true, and a game that can be paused should pause then. It must not go on by itself when the player comes back.
- `press control keyJ` presses a key while a page waits for one. Only [the page for choosing keys](#let-players-choose-their-keys) needs it.
- Programs with text fields also have [instructions for typing, the mouse wheel and files](#type-without-a-window).

A person can also record a game with `dotnet run --project games/StarCatch/src -- --record my-game.json`, and `--play my-game.json` shows it again. Runs, recordings and tests always start like a new player. They never read or change the player's real files.

## The files of a game

```sh
games/StarCatch/
  docs/man/README.md    explains the game and its controls to players
  release/              the exported game, made by the export command
  src/
    Program.cs          starts the game
    StarCatchGame.cs    connects the places and menus to the input, picture and sound
    SpaceList.cs        the places of the game. The title screen has a line for each
    Play/               the first place: its rules, and the C# types of its data
    Shared/             what all places use, such as ISpace and SpaceTools
    data/               game.json, input.json, menus.json, play/ and everything a person may want to tune
    schemas/            made from the C# types of the data files, see "Data files"
    sounds/             descriptions of the sounds, see "Make sounds"
tests/Shvlchck.StarCatch.Tests/
```

Keep everything that is needed to work on the game in `src/`. Change the manual when the game or its controls change. Add every new game to `games/README.md`, with one line about it and links to its manual, source and download. A test fails until it is there. It is in `tests/Shvlchck.Samples.Tests`, so the game's own tests do not run it. This guide names a game's files from there, such as `data/input.json`. The commands of `tools/Shvlchck.Cli` take `games/StarCatch`, but `dotnet run` needs `games/StarCatch/src`.

`Program.cs` only starts the game. Do not open windows or read arguments yourself:

<!-- from games/Blank/src/Program.cs -->
```csharp
return args is [string first, .. string[] others] && SpaceList.Find(first) is SpaceEntry { Create: not null } space
```

This is a complete game class. The names `move-left` and `move-right` are in its `input.json`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SquareGame.cs -->
```csharp
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A square that starts at a random place and moves with the player.</summary>
internal sealed class SquareGame(GameStart start) : Game
{
    private const float UnitsPerSecond = 6f;

    private SpriteSheet? white;
    private float x = start.Random.NextFloat(-5f, 5f);
    private float previousX;

    // Once, before the first step. Textures, fonts and sounds are made here.
    protected override void Load(GameDevices devices)
    {
        white = new SpriteSheet(devices.Graphics.White, pixelsPerUnit: 1f);
    }

    // Always the same number of times per second. Everything that changes the game belongs here.
    protected override void Update(StepTime time, InputState input)
    {
        previousX = x;
        x += (input.GetStrength("move-right") - input.GetStrength("move-left")) * UnitsPerSecond * time.StepSeconds;
    }

    // Once for each picture, which can be more or less often than Update. It must not change the game.
    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.1f, 0.1f, 0.2f));
        frame.Draw(new Sprite(white!) { Position = new Vector3(float.Lerp(previousX, x, frame.Blend), 0f, 0f) });
    }

    // For the run command and for tests.
    protected override void ReportState(GameState state)
    {
        state.Add("x", x);
    }
}
```

In a real game the speed and the colors belong in a data file. `GameStart` gives the constructor four things: `Data`, `PlayerFiles`, `Random` and `IsExported`. The last one is true in the game that players have. Use it to turn off what only helps while you make the game, such as a key that reads the data files again.

## The main ideas

- **Steps and pictures are separate.** `Update` runs a fixed number of times per second, usually 60. `Draw` runs as often as the screen shows a new picture. Keep the place from the step before, and draw at `float.Lerp(previous, current, frame.Blend)`, or movement looks rough.
- **A game repeats exactly.** Everything must follow from the input, the seed and the data. Never use `System.Random`, `DateTime`, `Stopwatch`, threads or the order of a `HashSet` in the rules.
- **Rules know nothing about pictures.** Put them in classes of their own, such as `Match`, so that tests can use them.
- **The world has units, not pixels.** X points right, Y points **up**, and Z points toward the viewer. A new `Camera` looks at 0,0 and shows 10 units from bottom to top, so Y goes from -5 to 5. The width depends on the window: at 16:9, X goes from about -8.9 to 8.9.
- **The screen has pixels.** For `DrawOnScreen` and the mouse, 0,0 is the top left corner and Y points **down**.
- **Numbers belong in data files.** Every size, place, speed, time, color and count that a person may want to change goes in `data/`, not in the code.
- **The engine has a version of its own.** `EngineInfo.Version` says it, such as for a game's credits or an error message. It is not the game's version in `game.json`. An exported program carries it without any work, and `engine-version.json` in the game's folder says which version the game was started with.

## Draw

Pictures are PNG or JPG files. Where game data wants the path of a `.png`, a `.jpg` can be too. Take JPG for painted pictures and photos without see-through parts, because it is about a tenth as large, and PNG for everything else. Save a JPG as baseline, in color or gray. A progressive one does not work, and the message says so. Draw several parts of one picture instead of loading many pictures. A white or gray part can have any color with `Tint`. For a plain square, box or line, `devices.Graphics.White` is one white pixel that is always there. Never free it.

<!-- from games/Starter/src/StarterGame.cs -->
```csharp
Texture picture = graphics.CreateTexture(Image.Load(data, look.Picture));
```

<!-- from games/Starter/src/StarterGame.cs -->
```csharp
frame.Draw(new Sprite(parts)
{
    Region = look.PlayerPart.Pixels,
    Position = new Vector3(Vector2.Lerp(match.PreviousPosition, match.Position, blend), 0f),
    Size = new Vector2(rules.PlayerSize),
    Tint = look.PlayerColor,
    Layer = 1,
});
```

- `Position` is the **center** of a sprite. `Rotation` is counterclockwise, in radians.
- Without `Size`, the pixels and the sheet's `pixelsPerUnit` decide the size.
- Of two sprites with the same Z, the one that is drawn later covers the other. A higher `Layer` always covers a lower one.
- For pixel art, use `CreateTexture(image, TextureFilter.Pixelated)` and turn on [pixel art](#pixel-art).
- A picture that is drawn smaller than it is, or at a slant in 3D, flickers when it moves. Give it smaller copies, each half as large as the one before. The graphics card then takes the ones that fit:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LiftGame.cs -->
```csharp
pattern = devices.Graphics.CreateTexture(picture, smallerCopies: 4);
```

  Use as many as it takes until the last copy is about as small as the thing on the screen. On a sheet with many parts, the parts should have edges of the same color, because very small copies mix the edges of neighbors.

This game shows a camera, the mouse, and text in the world and on the screen:

<!-- from tests/Shvlchck.Samples.Tests/Guide/AimGame.cs -->
```csharp
internal sealed class AimGame(GameStart start) : Game
{
    private readonly Camera camera = new()
    {
        Target = new Vector3(100f, 50f, 0f),
        ViewHeight = 20f,
        MinimumViewWidth = 30f,
    };

    private Font? font;
    private Vector2 aim;

    protected override void Load(GameDevices devices)
    {
        font = Font.Load(start.Data, "fonts/plain.json", devices.Graphics);
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (input.MousePosition is Vector2 mouse && camera.ScreenToWorld(mouse, input.ScreenSize) is Vector3 place)
        {
            aim = new Vector2(place.X, place.Y);
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);

        // In the world: units, Y points up, and the camera moves it.
        frame.Draw(new Text(font!, "Here")
        {
            LineHeight = 1f,
            Position = new Vector3(aim, 0f),
            Alignment = TextAlignment.Center,
        });

        // On the screen: pixels from the top left, Y points down, and no camera moves it.
        float lineHeight = frame.ScreenSize.Height * 0.06f;
        frame.DrawOnScreen(new Text(font!, $"X {aim.X:0.0}, Y {aim.Y:0.0}")
        {
            LineHeight = lineHeight,
            Position = new Vector3(lineHeight, lineHeight, 0f),
        });
    }

    protected override void ReportState(GameState state)
    {
        state.Add("aim", aim);
    }
}
```

- The `Position` of a text is the **top** of its first line, and `Alignment` says what X is. `\n` starts a new line, and so does `WrapWidth`. `Measure()` gives the size, and `SplitIntoLines()` the lines as they are drawn, to show a long text a few lines at a time.
- The font of a new game has the characters of a US keyboard, without accented letters. Any other character is an error. `font.CanDraw(text)` finds out.
- `Font.LoadTrueType(data, "fonts/roboto-regular.ttf", lineHeight, graphics)` makes a font from a `.ttf` file, with the accented, Greek and Cyrillic letters that the file has. It is sharp only when `LineHeight` is the same number of whole pixels and the position is whole too, so it suits texts on the screen. It shows an empty box for a character that the file does not have. Put the license of the font beside it as `<name>-license.txt`, and the export adds it to the licenses of the game.
- The player can make the window larger. Work with `frame.ScreenSize`, never with fixed pixel sizes.
- The width of the world changes with the shape of the window. To keep a whole field visible in every window, set `ViewHeight` to the height of the field and `MinimumViewWidth` to its width. In a narrow window the camera then shows more height. Without `MinimumViewWidth`, the sides are cut off there.

3D uses the same world and the same frame. Sprites and models can be mixed:

<!-- from tests/Shvlchck.Samples.Tests/Guide/CrateGame.cs -->
```csharp
private readonly Camera camera = new()
{
    View = CameraView.Perspective,
    Rotation = Quaternion.CreateFromYawPitchRoll(yaw: -0.35f, pitch: -0.3f, roll: 0f),
};
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/CrateGame.cs -->
```csharp
crate = devices.Graphics.CreateMesh(MeshData.CreateBox(new Vector3(3f)));
ball = devices.Graphics.CreateMesh(MeshData.CreateBall(radius: 0.5f));
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/CrateGame.cs -->
```csharp
frame.Draw(new MeshInstance(crate!, picture!) { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, smoothTurn) });
```

The picture is on every side of a box, and goes around a ball once, like a map of the world on a globe. `new MeshData(vertices, indices)` makes any other shape.

### A camera that follows

`FollowCamera` looks at something from above and follows it smoothly. The numbers can be a data file, because `FollowCameraSettings` can be the type of a property:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BallGame.cs -->
```csharp
private readonly FollowCamera camera = new(
    new FollowCameraSettings
    {
        DegreesDown = 35f,
        DegreesAround = 0f,
        Distance = 20f,
        DegreesOfView = 40f,
        SecondsBehind = 0.15f,
        SecondsBehindInHeight = 0.4f,
    },
    target: Vector3.Zero);
```

In `Update`, follow after everything has moved. `RightOnScreen` and `UpOnScreen` are directions on the ground. They turn what the player presses into a push, so that right is right on the screen however the camera is turned:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BallGame.cs -->
```csharp
float right = input.GetStrength("move-right") - input.GetStrength("move-left");
World.Step(camera.RightOnScreen * right, time.StepSeconds);
camera.Follow(World.Ball.Position, time.StepSeconds);
```

In `Draw`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BallGame.cs -->
```csharp
frame.UseCamera(camera.GetCamera(frame.Blend));
```

`JumpTo` looks at another place right away, such as after a fall.

### A value that follows a goal

`SmoothedValue` is one number that goes to a goal softly, for a door, a card, a color or a bar. The goal may be another one in every step. The number then turns around without a jerk, because it keeps its speed:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LiftGame.cs -->
```csharp
private readonly SmoothedValue height = new(secondsBehind: 0.15f, stepsPerSecond: 60);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/LiftGame.cs -->
```csharp
previousHeight = height.Value;
height.StepTo(isLifted ? LiftedHeight : 0f);
```

- `BlendedValue` is the same number, but remembers the step before by itself: `value.Get(frame.Blend)` is what to draw. Use it for several values that only the picture needs.
- Give it the steps per second of your `game.json`, and call `StepTo` once in each `Update`. It almost reaches a goal that stands still after three times `secondsBehind`, and never goes past it when it starts from rest.
- `JumpTo` puts it somewhere at once. `SecondsBehind` can change on the way. `Velocity` says how fast it moves and where to, for example to tilt a thing that is carried.
- **Let movement only follow the rules.** Decide in the rules at once what happens, and let the picture come after. Then nobody has to wait for a movement, and a test without a window gets the same game.

`SmoothedPose` does the same for a whole thing. A `Pose` is its place, its turn and its size. This coin jumps to the other side of a table, turns over on the way, and can be called back while it flies:

<!-- from tests/Shvlchck.Samples.Tests/Guide/CoinGame.cs -->
```csharp
private static readonly Pose Left = new(new Vector3(-4f, 0f, 0f), Quaternion.Identity, Scale: 1f);
private static readonly Pose Right = new Pose(new Vector3(4f, 0f, 0f), Quaternion.Identity, Scale: 1.5f).TurnOver();

private readonly SmoothedPose coin = new(Left, secondsBehind: 0.15f, stepsPerSecond: 60);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/CoinGame.cs -->
```csharp
coin.StepTo(isRight ? Right : Left, hop: 0.4f);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/CoinGame.cs -->
```csharp
Pose pose = coin.GetBetween(frame.Blend);
frame.UseCamera(camera);
frame.Draw(new MeshInstance(box!, color!)
{
    Position = pose.Position,
    Rotation = pose.Rotation,
    Scale = new Vector3(pose.Scale),
});
```

- `hop` lifts it on its way, as a share of the distance that is left. Up is always Y, so a hop suits things on a table and not on a flat map.
- `GetBetween(frame.Blend)` is where it is between two steps. You need no previous place of your own.
- `Wait` lets it stand still for some seconds, so that several things can start one after the other. `JumpTo` ends every movement at once, such as when the player does not want to wait.
- `IsAtGoal` says when it has arrived. `IsNear` asks the same for a place and a distance of your own.
- `TurnOver` is the same thing with its other side up, `FindPlace` finds a place on a thing that is turned, and `LeanBack` tilts a thing against its movement, such as a card that is carried.
- `SmoothedTurn` is only the turn, for a hand on a clock or a head that looks around. It always goes the shorter way, so it never turns around fully.
- They have no fixed end time, no curve that you choose, and one size for all directions.

### Light and shadows

Without a light, everything has exactly its own colors. `UseLight` lights the models of the whole picture, and they throw shadows:

<!-- from tests/Shvlchck.Samples.Tests/Guide/ForestGame.cs -->
```csharp
private readonly Light sun = new()
{
    // The way that the light travels: a little to the right, down, and away from the viewer.
    Direction = new Vector3(0.5f, -1f, -0.3f),
    Color = new Color(1f, 0.95f, 0.85f),
    Strength = 0.8f,
    AmbientStrength = 0.25f,
};
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/ForestGame.cs -->
```csharp
frame.UseCamera(Camera);
frame.UseLight(sun);
```

- There is one such light in a picture, for all layers. [Lamps](#lamps-in-a-world-with-depth) come on top of it. Like the camera, the last one given counts. `AmbientStrength` and `AmbientColor` are the softer light from everywhere, which also reaches the shadows.
- Where both strengths together are 1, a surface that faces the light has its own color. More makes it brighter, up to white.
- `IsLit = false` on a `MeshInstance` keeps its own color, for things that glow. It also throws no shadow.
- A shape of your own needs nothing extra: the engine works out which way its triangles face, and the sides have sharp edges. For a round shape, set `Normal` of each `MeshVertex` to the direction away from the surface.
- Shadows are drawn around the `Target` of the camera. `ShadowDistance` says how far, in units, and is twice the height of the view when you leave it out. Farther shadows are less sharp.
- Shadows show how high something is. A shadow needs ground below it: over a gap there is none to see.
- Texts are never lit, and sprites only with [`IsLit`](#lamps-in-a-world-with-depth). See-through models throw no shadow.

### Sky and haze

A sky changes its color from the horizon to the top, and a haze takes the color from what is far away. Together they give a 3D world its distance:

<!-- from tests/Shvlchck.Samples.Tests/Guide/ValleyGame.cs -->
```csharp
private readonly Sky sky = new()
{
    TopColor = new Color(0.3f, 0.55f, 0.85f),
    HorizonColor = new Color(0.8f, 0.88f, 0.92f),
    GroundColor = new Color(0.55f, 0.65f, 0.5f),
};

// 40 units behind the first 10, half of every color is gone.
private readonly Haze haze = new() { StartDistance = 10f, HalfDistance = 40f };
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/ValleyGame.cs -->
```csharp
frame.UseSky(sky);
frame.UseHaze(haze);
```

- Both need a camera with `CameraView.Perspective`. There is one of each in a picture, for all layers, and the last one given counts.
- The sky takes the place of the color from `Clear`. Without more it is only colors. [A sun, clouds and the time of day](#sun-moon-clouds-and-the-time-of-day) can be added.
- The haze has the color of the sky's horizon, so far things fade into the sky. Set `Color` for another one, such as brown for dust.
- `MostHaze` below 1 keeps mountains visible, however far away they are.
- `HasHaze = false` on a `MeshInstance` takes it out of the haze, such as a cloud or the sun.
- The haze changes models, sprites and texts of the world, but nothing on the screen. A game that uses neither looks exactly as it would without them.

### Sun, moon, clouds and the time of day

A sky can have a sun, a moon, stars, clouds, northern lights, shooting stars and a rainbow. Each is optional, and a sky without any of them is drawn as before. The easiest way is a sky from the library, which brings the light and the haze that belong to it. This copies one with a whole day:

```sh
dotnet run --project tools/Shvlchck.Cli -- effects whole-day games/StarCatch
```

The parts below are from a game in which a day goes by in a minute, with fog in the morning and a lantern at night:

<!-- from tests/Shvlchck.Samples.Tests/Guide/DayGame.cs -->
```csharp
sky = EffectSky.Load(start.Data, "effects/whole-day.json");
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/DayGame.cs -->
```csharp
sky!.Step(time.StepSeconds * (input.IsDown("wait") ? TimesFaster : 1f));
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/DayGame.cs -->
```csharp
// This gives the frame the sky, the light with its shadows, and the haze.
sky!.Use(frame);
frame.UseGroundFog(morningFog);
```

- **`Day` is the time,** a `TimeOfDay`, when the file has an `hour`. Set `Hours` at any time, or call `Day.SetClock(TimeOnly.FromDateTime(DateTime.Now))` in each step for a world in which it is as late as for the player. `SecondsPerDay` lets it run, and 0 stops it.
- **The rules of a game can ask it.** `Day.Hours` and `Day.SunHeightDegrees` count in steps and need no picture. Below 0 degrees it is night.
- **The sun rises at 6 and sets at 18.** It rises on the left and sets on the right for a viewer who looks to where it stands at noon, which `sunToward` in the file says. At night the moon gives the light. They change places when neither gives any, so nobody sees shadows jump.
- **Save a sky** with its `Seconds`, and go back with `GoTo`.
- **`Mood`** makes nights colder. Give it to the `Mood` of your `WorldEffects` when you use them.
- **Use [bright light](#light-that-is-brighter-than-white) with it.** The skies of the library are made for it. Without it everything works, but the sun cannot dazzle. Then a `sunStrength` of about 0.85 fits.
- **Connect `IsCalm` to a setting.** Stars then twinkle less, and shooting stars are weaker.

**Without a file,** use `TimeOfDay` alone, or give a `Sky` of your own a `SkySun`, `SkyMoon`, `SkyStars`, `SkyClouds`, `SkyNorthernLights`, `SkyShootingStars` or `SkyRainbow`. Give the sun the same `Direction` as the light. The rainbow always stands opposite the sun. Add the length of a step to `Sky.Seconds` in each step, so that the clouds move.

**Fog on the ground** fills a world up to a height and gets thinner above it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/DayGame.cs -->
```csharp
private readonly GroundFog morningFog = new() { Top = 0.2f, FadeHeight = 0.8f, HalfDistance = 8f };
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/DayGame.cs -->
```csharp
// The fog is thickest at 7 in the morning, and gone two hours before and after.
morningFog.Strength = Math.Clamp(1f - (MathF.Abs(Hours - 7f) / 2f), 0f, 1f);
morningFog.Offset += new Vector2(0.3f, 0.1f) * time.StepSeconds;
```

- **It has no edges** where it meets things or the ground, and lies in every valley below `Top`. `Lumps` makes banks of it, and `Offset` lets them drift.
- **Beams of light** are `Sunbeams`, with `frame.UseSunbeams`. They are seen where something throws a shadow into the air, so they need `UseLight`, and things such as trees or a wall with a window between the light and the camera. In the open they are only a haze toward the sun. `Dust` lets specks hang in them.
- **Water** mirrors the new sky. A lake draws all of it. The sea has its colors, its clouds and its sun or moon, but no stars, northern lights, shooting stars or rainbow.
- **The wind can carry the clouds.** Give `SkyClouds.Wind` [the wind of the world](#wind-grass-trees-and-flags).
- **What they cannot do:** clouds are painted on the sky, so nobody flies through them, and they throw no shadows. Fog and beams are not seen in mirrors. Something see-through gets the fog of what is behind it. Beams come only from the light that throws shadows, not from lamps, and only as far as shadows are drawn. A day always has twelve hours of light.
- **While the sun moves, shadows move.** The picture of the shadows turns with the sun, so their edges stay calm in a day of several minutes. In a day of one minute, they still crawl a little.

### Wind, grass, trees and flags

One `Wind` blows over the whole world. It has a direction, a speed and gusts that travel over the land. Everything that moves in it asks the same wind, in the picture and in the rules of the game. The library has winds and grass to begin with:

```sh
dotnet run --project tools/Shvlchck.Cli -- effects gusts games/StarCatch
dotnet run --project tools/Shvlchck.Cli -- effects meadow games/StarCatch
```

The parts below are from a game with a lawn, three trees and a flag, in which gusts carry a light ball:

<!-- from tests/Shvlchck.Samples.Tests/Guide/WindGame.cs -->
```csharp
wind = EffectWind.Load(start.Data, "effects/gusts.json");
grass = EffectGrass.Load(start.Data, "effects/meadow.json");
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/WindGame.cs -->
```csharp
wind.Step(time.StepSeconds);

// The rules ask the same wind that bends the grass.
BallPosition += wind.Wind.FindVelocity(BallPosition) * (0.2f * time.StepSeconds);
```

- **`FindVelocity(place)`** gives the wind at a place now, and with a second number the wind so many seconds later. `FindSpeed` gives only how fast it is. Both count in game steps and need no picture.
- **`Speed`** is the average in units per second: 3 is a breeze, 8 is fresh and 20 is a storm. `Gusts` is how uneven it is, from 0 to 1, and `GustSize` how far it is from one gust to the next.
- **Direction and speed can change at any time,** and no gust jumps. Turn the wind slowly, over some seconds. A new `GustSize` makes other gusts at once, so change it only when nobody looks.
- **`EffectWind.Share`** from 0 to 1 lets a wind come up and go to rest, together with the dust of a sandstorm.
- **The wind is level and the same at every height.** Hills and houses do not stop it. A game that wants a calm corner uses less of it there.

**Grass** grows on any mesh. The game says how many blades there are, and a `GrassLook` what they look like:

<!-- from tests/Shvlchck.Samples.Tests/Guide/WindGame.cs -->
```csharp
// Blades grow only where the ground is not steep, so the sides and the bottom of this box stay bare.
MeshData land = Lift(MeshData.CreateBox(new Vector3(HalfLawn * 2f, 1f, HalfLawn * 2f)), -0.5f);
ground = devices.Graphics.CreateMesh(land);
lawn = devices.Graphics.CreateGrassField(land, new GrassPlan { BladesPerUnit = 80f });
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/WindGame.cs -->
```csharp
// Give the ground the average color of the grass, and nobody sees where the blades end.
frame.Draw(new MeshInstance(ground!, white!) { Tint = grass!.Look.GroundColor });
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/WindGame.cs -->
```csharp
pushes[0] = new GrassPush(BallPosition, BallRadius);
frame.Draw(new Grass(lawn!, grass.Look) { Wind = wind!.Wind }, pushes);
```

- **`GrassPlan.FindAmount`** says for each place how much grows there, from 0 to 1, for paths and bare spots. The same `Seed` gives the same meadow in each run.
- **Up to eight things push the grass aside.** It stands up again as soon as they are gone. For grass that stays down, use [a memory of the ground](#footprints-tracks-and-fog-that-parts).
- **In the distance there are fewer and wider blades,** without a jump. `FullDistance` is where that begins, and `Reach` where they end. Color the ground with `GroundColor`, and nobody sees that end.
- **How much a game can afford:** a million blades around the camera cost under half a millisecond at 2560 by 1440 on a good graphics card. Without one, begin with 100,000. 20 bytes on the graphics card for each blade, at most 2 million in one field. Making a million takes about a quarter of a second, so do it in `Load`.
- Grass throws no shadow unless `ThrowsShadow` is set, which costs about as much again. It always takes shadows.

**Many things with one command.** `MeshCopies` holds a place, a turn, a size and a color for each copy of a mesh, and a `CopiedMesh` draws all of them. Copies far outside the picture are left out. With a `Sway` they bend in the wind:

<!-- from tests/Shvlchck.Samples.Tests/Guide/WindGame.cs -->
```csharp
// A trunk and its leaves are two shapes with the same foot. Every tree is a copy of them.
trunk = devices.Graphics.CreateMesh(Lift(MeshData.CreateBox(new Vector3(0.3f, 2.4f, 0.3f)), 1.2f));
crown = devices.Graphics.CreateMesh(Lift(MeshData.CreateBall(1.2f), 3f));
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/WindGame.cs -->
```csharp
// Both parts of a tree bend together, and only the leaves flutter.
Sway tree = new(TreeHeight, Bend: 8f);
frame.Draw(new CopiedMesh(trunk!, white!, trunks!) { Wind = wind.Wind, Sway = tree });
frame.Draw(new CopiedMesh(crown!, white!, crowns!) { Wind = wind.Wind, Sway = tree with { Flutter = 0.05f } });
```

- **Give a trunk and its leaves the same foot, `Height` and `Bend`,** and they stay together. Only the leaves get `Flutter`.
- **Without `Sway`,** copies stand still. Use them for stones, posts and fences. `Replace` changes them all, which is for now and then and not for each step.
- Copies are always solid. Something see-through is drawn one by one.

**A flag** hangs down without wind, and waves faster and flatter in a strong one:

<!-- from tests/Shvlchck.Samples.Tests/Guide/WindGame.cs -->
```csharp
frame.Draw(new Flag(white!, new Vector3(-2f, 3f, 0f), new Vector2(1.5f, 1f)) { Wind = wind.Wind });
```

- **It is a formula and no simulation.** It does not wrap around its pole, touch anything or tear. `Weight` makes the cloth heavier.

**The rest of the world** takes the wind when you give it: `SkyClouds.Wind`, `Water.Wind` and `Sea.Wind`, and `UseWind(wind)` of an `EffectPlayer` or a `ParticleCloud`. Without it, they keep their own numbers. The waves of the sea do not get higher in a strong wind. Choose them yourself.

**A whirlwind and a sandstorm** are in the library too:

- The whirlwind is an effect that a game plays and moves with `MoveTo`. It only looks like one: what it does to things is a rule of your game. Push the grass at its foot.
- The sandstorm is a wind and an effect in one file. Load it with `EffectWind` and give its `Haze` to `frame.UseHaze`. Play it with an `EffectPlayer`, and move it to the camera in each step. Give the sky the color of the haze, because haze does not cover the sky.

### Rain, snow and thunderstorms

A `Weather` lets rain, hail, snow or ash fall around the camera, and makes the world wet or white. The library has seven to begin with: `drizzle`, `downpour`, `hail`, `soft-snow`, `blizzard`, `falling-ash` and `thunderstorm`:

```sh
dotnet run --project tools/Shvlchck.Cli -- effects thunderstorm games/StarCatch
```

The parts below are from a game with a yard and a roof on posts, over which a thunderstorm comes:

<!-- from tests/Shvlchck.Samples.Tests/Guide/WeatherGame.cs -->
```csharp
effects = new EffectPlayer(devices.Graphics, ParticleView.Space);
storm = EffectWeather.Load(start.Data, "effects/thunderstorm.json");
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/WeatherGame.cs -->
```csharp
float change = time.StepSeconds / SecondsToClear;
storm!.Share = Math.Clamp(storm.Share + (input.IsDown("fair") ? -change : change), 0f, 1f);

// The weather starts the lightning, so its step comes before that of the player.
storm.Step(time.StepSeconds, Eye, effects!);
effects!.Step(time.StepSeconds);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/WeatherGame.cs -->
```csharp
frame.UseCamera(camera);
frame.UseSky(sky);
frame.UseHaze(haze);
frame.UseLight(sun);

// After the sky, the haze and the light, because it makes them darker.
storm!.Use(frame, sky, haze, sun);
```

- **`Share`** lets a weather come up and go away. The world stays wet or white for a while after it.
- **A game that keeps its own sky** calls `Use(frame)` instead, and the weather changes no sky, haze or light.
- **Nothing falls under a roof, and it stays dry there.** The engine finds roofs by itself, by looking at the world once from above. Call `Weather.FindRoofs()` after a house was built or a roof moved.
- **Everything that takes light gets wet and white,** with a [material](#metal-glass-wood-and-ground) and without one, and grass too. Glass, sprites, 2D figures and meshes without light stay as they are.
- **What falls costs almost nothing,** and the heaviest rain on wet ground cost about 0.6 milliseconds at 2560 by 1440 on a good graphics card.

**Wet and white** are two numbers from 0 to 1, `Weather.Wetness` and `Weather.SnowCover`. They change slowly by themselves. A game can read them for its rules, set them, and has to save nothing else:

<!-- from tests/Shvlchck.Samples.Tests/Guide/WeatherGame.cs -->
```csharp
/// <summary>What a saved game keeps of the weather.</summary>
public SavedWorld World => new(storm!.Weather.Wetness, storm.Weather.SnowCover);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/WeatherGame.cs -->
```csharp
storm!.Weather.Wetness = saved.Wetness;
storm.Weather.SnowCover = saved.SnowCover;
```

- **`Settle()`** makes the world at once as wet or as white as it can get, for a scene in which it has rained for hours.
- **`SecondsToWet`, `SecondsToDry`, `SecondsToCover` and `SecondsToMelt`** say how fast it goes. A very large `SecondsToMelt` is a winter.
- **Puddles** fill the low places of flat ground when it is more than half wet, and show the surroundings. For one flat area, such as a street, they can mirror the world exactly, which draws it a second time while it is wet:

<!-- from tests/Shvlchck.Samples.Tests/Guide/WeatherGame.cs -->
```csharp
storm.Weather.MirrorArea = new PuddleArea(new Vector2(-30f, -30f), new Vector2(30f, 30f), Height: 0f);
```

- **One picture has one such mirror.** Where [water](#water-that-mirrors-the-world) is seen, the water has it.

**Lightning** strikes at moments that are the same in each run, never more than three times in a second, and lights the clouds and the world. Thunder comes later, because sound is slower than light. It is a wish, as with [other effects](#play-an-effect-from-the-library):

<!-- from tests/Shvlchck.Samples.Tests/Guide/WeatherGame.cs -->
```csharp
foreach (EffectWish wish in storm.Wishes)
{
    if (wish.Kind == EffectWishKind.Sound)
    {
        sounds!.Play(thunder!, wish.Volume, distance: wish.Distance);
    }
}
```

- **Thunder and rain are heard** with `Shvlchck.SoundMaking`, which makes them while they play. [Sounds that are made while they play](#sounds-that-are-made-while-they-play) shows the lines for it. Thunder from far away is deeper and rolls longer.
- **`thunder` in the file** names what is heard: the file of an effect with a sound that plays once, or a WAV file of your own.
- **`LightningDegrees` and `LightningSpread`** say where it strikes. Without them it is all around, and often behind the camera.
- **Connect `IsCalm`** to the same setting as `EffectPlayer.IsCalm`. Then lightning lights the world only a little.

**A weather without a file** is a `Weather` with a `Kind`, an `Amount` and, if you like, the `Wind` of the world. Call its `Step` in each step, and `frame.UseWeather(weather)` in each picture. Change the `Kind` only while the `Amount` is 0.

### Footprints, tracks and fog that parts

A `GroundMemory` remembers what went over the ground around a place, mostly around the player. Three things show it: snow, sand, mud and soil get dents with a raised edge, [grass](#wind-grass-trees-and-flags) stays down, and [fog on the ground](#sun-moon-clouds-and-the-time-of-day) opens and swirls. The library has five to begin with: `footprints-in-snow`, `footprints-in-sand`, `wheel-marks-in-mud`, `trampled-grass` and `fog-that-parts`:

```sh
dotnet run --project tools/Shvlchck.Cli -- effects footprints-in-snow games/StarCatch
```

The parts below are from a game in which somebody walks over a snowy field with low fog:

<!-- from tests/Shvlchck.Samples.Tests/Guide/TrailGame.cs -->
```csharp
memory = new GroundMemory(reach: 10f, cellSize: 0.025f);
footprints = EffectMarks.Load(start.Data, "effects/footprints-in-snow.json");
footprints.SetUp(memory);
```

In each step, the memory follows the player, and the game presses a foot whenever one comes down:

<!-- from tests/Shvlchck.Samples.Tests/Guide/TrailGame.cs -->
```csharp
// The area goes along with the player. What gets too far away is forgotten.
memory!.Follow(Player);

if (walked >= (steps + 1) * StepLength)
{
    steps++;
    LeaveFootprint(isLeft: steps % 2 == 0);
    sounds!.Play(stepInSnow!);
}

if (velocity != Vector2.Zero)
{
    memory.Stir(Player, velocity, Opening);
}

memory.Step(time.StepSeconds);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/TrailGame.cs -->
```csharp
private void LeaveFootprint(bool isLeft)
{
    Vector2 left = new(Direction.Y, -Direction.X);
    Vector2 foot = Player + (left * (isLeft ? FootAside : -FootAside));
    footprints!.Press(memory!, foot - Direction, foot, isLeft);
}
```

Each picture gets the memory, and the ground says that it shows marks:

<!-- from tests/Shvlchck.Samples.Tests/Guide/TrailGame.cs -->
```csharp
frame.UseGroundMemory(memory!);
frame.Draw(new MeshInstance(ground!, white!) { Position = new Vector3(0f, -0.5f, 0f), Marks = GroundMarks.InSnow });
```

- **The marks are only seen.** Light and shadow show them, but the ground keeps its shape. Nothing in the physics sinks in, stumbles over an edge or gets slower. When mud should slow a car down, that is a rule of your game. `memory.Find(place)` says what is there.
- **`Marks` is for the ground only.** `InSnow` shows marks where a [weather](#rain-snow-and-thunderstorms) has made it white, such as on a street. `InGround` shows them in the ground itself, for sand, mud and soil. Grass and fog need nothing but the memory.
- **It needs a perspective camera,** and ground that takes light. Low light from the side shows marks best, and light from straight above hardly shows them.

**What to press.** Without a file, give `Press` a shape with a `Depth`, and `Flattens` for the grass:

| Shape | For | When |
|---|---|---|
| `GroundPress.Foot` | Shoes and paws | Once, when the foot comes down |
| `GroundPress.Wheel` | Wheels, with a tread. One for each wheel | In each step, from where the wheel was to where it is |
| `GroundPress.Round` | Balls, bodies, and whoever walks through high grass | In each step, from the last place to this one |

`Stir` opens the fog. Call it in each step in which somebody moves.

**How long marks stay.** `SecondsToFill` is for dents, and null means for good, which is how it begins. `SecondsToRise` is for grass, and `SecondsToClose` for fog. Pressing the same place twice makes it no deeper than the deepest press, and nothing gets deeper than `MostDepth`.

**How large and how fine.** A memory is a square, and `reach` is how far it goes to each side. It has at most 1024 cells along one side:

| Size of a cell | Reaches at most | Good for |
|---|---|---|
| 0.01 | 4.8 | Paws of small animals, close to the camera |
| 0.025, the usual one | 12 | Shoes, wheels |
| 0.05 | 24 | Trucks, tanks, giants |
| 0.1 | 48 | Grass, fog and wide tracks |

- **A foot needs cells of at most a tenth of its length,** or it looks like a box with steps.
- **What leaves the square is forgotten.** The marks fade out before its end, and the rest do not move or get softer when it goes along. Somebody who comes back finds fresh snow.
- **One picture has one memory.** With several players, put it in the middle of them, or around the one who is seen.
- **The usual size takes about 10 MB,** and half of that on the graphics card. Make it once in `Load`. Then it makes no garbage.
- **It is the same in each run,** because it lives in the steps of the game. A saved game does not keep it.
- **What it costs:** nothing while nothing changes, and under 0.2 milliseconds for each step while a car, a figure and fog move at once. Snow, grass and fog each added at most 0.41 milliseconds to a picture on a good graphics card.

**Or a mark of an effect?** Effects can leave [marks](#make-a-hit-feel-strong) too, such as burned ground, cracks and bullet holes. They are painted colors and lie on anything solid, also on walls and roofs:

| Take a mark of an effect | Take a `GroundMemory` |
|---|---|
| Something hits or burns a place, now and then | Something walks or rolls on and on |
| On a wall, a floor or a thing | On level ground, in grass or in fog |
| At most 64 at once, unless the game asks for more | Any number, but only around one place |
| In 2D and 3D | Only in 3D |

### Night, lamps and glow

`WorldEffects` changes the light of the whole world. Make it once, change it in `Update`, and give it to every picture:

<!-- from tests/Shvlchck.Samples.Tests/Guide/NightGame.cs -->
```csharp
// Everything above layer 5 keeps its colors, such as hearts above people.
private readonly WorldEffects effects = new() { LightColor = Night, DarkCorners = 0.3f, LastLayer = 5 };

// A quarter of the light comes and goes, up to 3 times in one second.
private readonly LampFlicker flame = new(amount: 0.25f, changesPerSecond: 3f);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/NightGame.cs -->
```csharp
frame.UseCamera(camera);
frame.UseEffects(effects);

// The night makes the grass dark, except around the lantern.
frame.Draw(new Sprite(white!) { Size = new Vector2(30f, 20f), Tint = new Color(0.4f, 0.6f, 0.3f) });

// The lantern shines by itself with a halo, and its lamp lights what is around it.
Color yellow = new(1f, 0.85f, 0.45f);
frame.Draw(new Sprite(white!) { Size = new Vector2(0.4f, 0.6f), Layer = 1, Tint = yellow, Glow = new Glow(1f, Halo: 1f) });
frame.Draw(new Lamp(Reach: 4f)
{
    Color = yellow,
    Strength = 0.9f * flame.GetBrightness(seconds, lampNumber: 1),
});
```

- **`LightColor`** is the light where no lamp shines. White changes nothing, and a dark blue is a night.
- **A `Lamp`** lights only what is already there. Draw the lantern itself as a sprite. Lamps add up, shine through walls, and need `UseEffects` in the same picture.
- **`Glow`** of a `Sprite` or `Text` keeps its own brightness in the dark. With `Halo` it also gets a soft shine around it. Something in front covers it.
- **`Mood`** changes all colors: a tint, how colorful, how much contrast. `ColorMood.Blend` goes from one to another. `DarkCorners` and `Flash` do what their names say.
- **`LastLayer`** is the highest layer that is changed. Whatever is above it, and everything from `DrawOnScreen`, keeps its colors.
- **Never flash more than three times in one second,** and let players turn flashes and flickering off. `LampFlicker` stays below that limit by itself.
- Only sprites, models and texts of the world are changed. All of it also works with `CameraView.Perspective`, but [lamps](#lamps-in-a-world-with-depth) light things there in another way. A game that uses none of this looks exactly as it would without it.

### Lamps in a world with depth

With `CameraView.Perspective`, the same `Lamp` lights the things around it from its side, together with the [light](#light-and-shadows) of the picture. Give that light little strength for a night:

<!-- from tests/Shvlchck.Samples.Tests/Guide/AlleyGame.cs -->
```csharp
// What is left of the light where no lamp shines.
private readonly Light moon = new()
{
    Direction = new Vector3(0.4f, -1f, -0.5f),
    Color = new Color(0.6f, 0.7f, 1f),
    Strength = 0.1f,
    AmbientColor = new Color(0.5f, 0.6f, 1f),
    AmbientStrength = 0.08f,
};
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/AlleyGame.cs -->
```csharp
// A street lamp: a cone that shines down from 4 units above the ground.
frame.Draw(new Lamp(Reach: 9f)
{
    Position = new Vector3(-3f, 4f, 0f),
    Color = WarmWhite,
    Strength = 5f,
    Direction = -Vector3.UnitY,
    ConeDegrees = 80f,
});

// A torch: a lamp that shines to all sides and flickers.
frame.Draw(new Lamp(Reach: 6f)
{
    Position = new Vector3(4f, 1.5f, 0f),
    Color = Orange,
    Strength = 2f * flame.GetBrightness(seconds, lampNumber: 1),
});

// Somebody stands below the street lamp. Without IsLit, they would be as bright as by day.
frame.Draw(new Sprite(person!)
{
    Position = new Vector3(-3f, 0.9f, 0f),
    Size = new Vector2(0.8f, 1.8f),
    Facing = SpriteFacing.Upright,
    IsLit = true,
});
```

- **Lamps need `UseLight` in the same picture,** and not `UseEffects`. They work with shadows of the sun, haze, moods, glow and [bright light](#light-that-is-brighter-than-white).
- **They light meshes, and sprites with `IsLit`.** Particles are sprites, so `IsLit` works for them too. Leave it out for what shines by itself, such as sparks. `MeshInstance.IsLit = false` and `OwnLight` stay as they are.
- **`Strength` has to be higher than in a flat world,** often 2 to 8. The light gets weaker as real light does, and ends softly at `Reach`.
- **A `Direction` makes a cone.** `ConeDegrees` is its whole width, and `ConeSoftness` says how much of it fades toward the edge.
- **One picture has 32 lamps, and all of them can light the same thing.** When you draw more, those that matter least go out softly, so nothing jumps. Lamps that light nothing in view do not count.
- **Lamps throw no shadows.** Their light goes through walls and below tables. Keep `Reach` short near a wall, or use a cone that points away from it.
- A lamp cannot be seen. Draw a bulb or a flame at its place, with `OwnLight` or a `Glow`.

### Light that is brighter than white

Without help, every color ends at white, and a fire is no brighter than paper. `UseBrightLight` changes that for a picture: a fire can be 5 times as bright as white, light adds up as it really does, and very bright things glare. A last pass turns all of it into colors for the screen.

These parts are from a dark forge in 3D with a glowing bar of iron:

<!-- from tests/Shvlchck.Samples.Tests/Guide/ForgeGame.cs -->
```csharp
// The eyes get used to the dark, but a forge should never look more than twice as bright as it is.
private readonly BrightLight brightLight = new()
{
    GlareStrength = 0.15f,
    Eyes = new EyeAdaptation(StepsPerSecond) { MostBrighter = 2f },
};
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/ForgeGame.cs -->
```csharp
seconds += time.StepSeconds;
brightLight.Eyes!.Step();
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/ForgeGame.cs -->
```csharp
frame.UseCamera(camera);
frame.UseLight(light);
frame.UseBrightLight(brightLight);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/ForgeGame.cs -->
```csharp
// With 1, the iron would have the color of its texture. With 5, it glows.
frame.Draw(new MeshInstance(box!, iron!) { Position = IronPlace, Scale = new Vector3(2f, 0.3f, 0.3f), OwnLight = 5f });
```

- **What can be brighter than white:** a mesh with `OwnLight`, a sprite or text with a `Glow` above 1, a `Light` or `Lamp` with a high `Strength`, and the sun. A bright color gets whiter as it gets brighter, so red metal turns orange, then yellow, then white.
- **`Brightness`** works like the exposure of a camera. **`Eyes`** changes it slowly by itself: dark places get brighter after a while, and bright ones dazzle at first. Call `Step` in every step, and `AdaptAtOnce` after a jump to another place. Leave `Eyes` out when the brightness must always be the same.
- **`WhiteFrom`** is the brightness that becomes the white of the screen. More keeps the differences between very bright things.
- **`GlareStrength`** lets light run out of everything brighter than `GlareFrom`, far over the picture. A `Halo` belongs to a single sprite and stays near it.
- **A sun** appears with a `SunBrightness` above 0, together with `UseSky`, `UseLight` and a perspective camera. It stands where the light comes from, and does not glare when something covers it. Above 100, it glares no more than at 100.
- It works with `UseEffects` and everything in it. `LastLayer` and `DrawOnScreen` keep things out of moods as before. What is drawn on the screen keeps its exact colors.

**Some colors of your files look different with bright light:**

| What | How it looks |
|---|---|
| Solid colors in which red, green and blue are all 203 or less, out of 255 | Exactly as in the file |
| Solid colors with a higher part | A little darker, to leave room for what is brighter than white. White becomes 238 |
| Everything see-through, such as smoke, soft edges and haze | Mixed like real light, which is brighter. Half of a white over black is 188 and not 128 |
| Whatever is drawn on the screen, such as texts and menus | Exactly as in the file |

With a `WhiteFrom` of 1, all solid colors stay exact, and what is brighter than white is only white. It can still glare. Decide early whether a game uses bright light, because its see-through pictures have to be judged with it.

**A 2D game in pixel art usually should not use it.** It would gain lamps that add up without a hard end, and glare. But its light colors and its soft shadows change, and the glare is smooth and not made of the pixels of the art. `LightColor`, `Lamp` and `Glow` with a `Halo` give a pixel art game nearly the same look with its exact colors, and [bending](#blur-the-background-and-bend-the-picture) works without bright light. If you want the glare all the same, set `WhiteFrom` to 1, and make glowing things brighter than 1.

### Blur the background, and bend the picture

`UseBackgroundBlur` blurs what is far away, as a camera does. Only a perspective camera can do that. `GetDistance` finds how far away something is, so that it stays sharp:

<!-- from tests/Shvlchck.Samples.Tests/Guide/ForgeGame.cs -->
```csharp
// Everything up to a little behind the iron stays sharp.
blur.SharpUntil = camera.GetDistance(IronPlace, frame.ScreenSize) + 1f;
frame.UseBackgroundBlur(blur);
```

A `Bend` moves the picture behind it: `BendShape.Heat` for hot air, and `BendShape.Ring` for a blast, whose `Size` the game lets grow. It works in 2D and 3D:

<!-- from tests/Shvlchck.Samples.Tests/Guide/ForgeGame.cs -->
```csharp
// The air above the iron bends what is behind it.
frame.Draw(new Bend(BendShape.Heat, new Vector2(2.4f, 2f))
{
    Position = IronPlace + new Vector3(0f, 1.1f, 0f),
    Strength = 0.08f,
    Seconds = seconds,
});
```

- **Both work with and without bright light.** A game that uses neither pays nothing for them.
- **Near things stay sharp,** also when they are closer than what the player looks at. There is no blur in front.
- **Something see-through has no distance of its own.** It is as blurred as what is behind it.
- **A bend needs something behind it that can move.** Nobody sees it in front of a plain wall. It bends its own layer and those below it, and solid things in front of it stay as they are in 3D.
- **In pixel art,** set `PixelSize` to the size of one pixel, such as 1/16 with 16 pixels in a unit. Then every pixel of the art moves by whole pixels.
- **Several bends on one layer do not bend each other.** Give them different layers if they should.
- With `UseEffects`, a bend cannot be on a layer above `LastLayer`.
- Finished versions of all this are in [the library of effects](#play-an-effect-from-the-library), such as sun glare, a toy world, heat haze and a shock wave.

### Water that mirrors the world

A lake, a pool or a puddle in a world with depth: water mirrors what stands around it, and shows its ground where one looks down. The library has five, and this copies one:

```sh
dotnet run --project tools/Shvlchck.Cli -- effects mountain-lake games/StarCatch
```

The parts below are from a game in which each click throws a stone into the lake. The game gives the outline of the water as a mesh, so a pond can have any shape:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LakeGame.cs -->
```csharp
// The outline of the water: a flat mesh whose corners all have the same Y. Seen from above, they run counterclockwise.
private static MeshData CreateShore()
{
    Vector2 end = LakeCorner + LakeSize;
    return new MeshData(
        [
            new MeshVertex(new Vector3(LakeCorner.X, 0f, end.Y), Vector2.Zero, Color.White),
            new MeshVertex(new Vector3(end.X, 0f, end.Y), Vector2.Zero, Color.White),
            new MeshVertex(new Vector3(end.X, 0f, LakeCorner.Y), Vector2.Zero, Color.White),
            new MeshVertex(new Vector3(LakeCorner.X, 0f, LakeCorner.Y), Vector2.Zero, Color.White),
        ],
        [0, 1, 2, 0, 2, 3]);
}
```

Read the water, and say where rings can run:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LakeGame.cs -->
```csharp
lake = EffectWater.Load(start.Data, "effects/mountain-lake.json");
lake.AddRings(LakeCorner, LakeSize, cellSize: 0.1f, IsWater);
```

Step it, and touch it where something hits it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LakeGame.cs -->
```csharp
if (input.WasPressed("throw") && input.MousePosition is Vector2 mouse
    && camera.ScreenToGround(mouse, input.ScreenSize, height: 0f) is Vector3 place)
{
    lake!.Touch(new Vector2(place.X, place.Z), radius: 0.4f, depth: 0.3f);
}

lake!.Step(time.StepSeconds);
```

Draw it like everything else. The ground belongs to the game:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LakeGame.cs -->
```csharp
// The ground of the lake is drawn too, 1.5 units below the water. The water shows it.
frame.Draw(new MeshInstance(box!, white!) { Position = new Vector3(0f, -2f, 0f), Scale = new Vector3(20f, 1f, 12f), Tint = Sand });
frame.Draw(new MeshInstance(box!, white!) { Position = new Vector3(0f, 0f, -6.5f), Scale = new Vector3(20f, 5f, 1f), Tint = Red });
frame.Draw(new MeshInstance(box!, white!) { Position = new Vector3(4f, -0.5f, 0f), Scale = new Vector3(0.5f, 3f, 0.5f) });

lake!.Draw(frame, shore!);
```

- **It needs `CameraView.Perspective`.** With a flat camera, drawing water is an error that says so. For water in a flat game, paint it.
- **`Look` has its numbers,** and all can change at any time: how clear it is, its color, how steep and long the ripples are, how strongly it mirrors, and how soft the shore is. Without a file, use `Water` with a `WaterLook` and `Frame.Draw`.
- **The mirror draws the world a second time.** That costs about as much as the world itself at `MirrorSize`, so 0.5 has a quarter of the pixels. `Mirror = 0` draws it only once.
- **All water at the same height shares one mirror,** such as all puddles of a yard. Water at a second height mirrors only the sky. The first water that is drawn and in view has the mirror, so draw the most important one first.
- **Under water there is no special picture.** Seen from below, the surface shows what is above it for a steep look, and the color of the deep water for a flat one. Nothing under water gets hazy or blue. Keep the camera above it, or use a haze of your own.
- **The surface stays flat.** It has ripples, but no waves that lift a boat. For those, take [a sea](#waves-rivers-and-things-that-float). `Rings.GetHeight` says how high a ring lifts something that swims.
- **`LightPatterns`** is the net of light that the sun throws onto the ground of shallow water. It gets weaker with depth, and is not seen in the shade. At 0, which counts without it, the water costs nothing more.
- **Rings** are the same in each run. Call `Touch` in every step a little for a wake. Calm water costs nothing. A ring is smooth when it is at least six cells wide, and one side can have 512 cells.
- **Smoke and sparks above the water** are drawn after it, and those below its surface before it. Give the water the layer of the ground, and flat things that belong on top of it a higher one.
- **Not in the mirror:** marks on the ground, shields, bends and the soft edges of smoke. Lamps glitter on the water, but have no glow of their own in it.
- **`IsCalm`** makes the glitter and the net of light weaker. Connect it to the setting that the effects use.

### Waves, rivers and things that float

A sea has large waves up to the horizon, and a river flows along a line. In both, a game can ask how high the water is at a place, which way it leans and where it flows. `Shvlchck.Floating` uses that, so that bodies of the [physics](#physics) float. A game that wants it needs both in its `.csproj` file:

<!-- from editors/SFXEDTR/src/SFXEDTR.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Floating/Shvlchck.Floating.csproj" />
```

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Physics/Shvlchck.Physics.csproj" />
```

**A sea** needs no mesh. The parts below are from a game in which a crate falls into it. This copies the water, and `stormy-sea` is the other one:

```sh
dotnet run --project tools/Shvlchck.Cli -- effects gentle-sea games/StarCatch
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/SeaGame.cs -->
```csharp
sea = EffectWater.Load(start.Data, "effects/gentle-sea.json");
sea.AddRings(corner: new Vector2(-10f), size: new Vector2(20f), cellSize: 0.1f, isWater: _ => true);
```

The body says how the crate moves, and the shape where it takes up room in the water:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SeaGame.cs -->
```csharp
crate = new Body(
    new BodyShape { Mass = 500f, Size = new Vector3(CrateSize), Balls = [new BodyBall(Vector3.Zero, CrateSize / 2f)] }, highestSpeed: 20f);
world.Add(crate);
floating = new FloatingBodies(world, sea.FindPoint);
floating.Add(crate, FloatShape.CreateBox(new Vector3(CrateSize)), density: 0.5f);
```

Step the water first, then what floats, and then the world. Where something fell in, start a ring, and an effect such as `large-splash`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SeaGame.cs -->
```csharp
sea!.Step(time.StepSeconds);
floating!.Step(time.StepSeconds);
world.Step(time.StepSeconds);

foreach (Splash splash in floating.Splashes)
{
    sea.Touch(new Vector2(splash.Place.X, splash.Place.Z), radius: 0.5f, depth: 0.3f);
    SplashCount++;
}
```

Draw the sea after what stands in it, as with a lake:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SeaGame.cs -->
```csharp
sea!.DrawSea(frame);
```

- **Large waves mirror the sky,** with its colors and the sun, and not every single thing. A boat has no mirror image on them. That is so because each wave looks another way, and one picture from below cannot be right for all of them.
- **The waves in C# are those in the picture.** `FindPoint` of an `EffectWater` gives a `WaterPoint` with `Height`, `Slope` and `Velocity`. The small ripples are only seen, and lift nothing.
- **Waves cannot cut through themselves.** A wave can be at most a seventh as high as it is long, and the steepness has a limit. The check of the file says what to write instead.
- **`IsCalm` does not make waves lower,** because things float on them.
- **For waves of your own,** give `SeaWaves` up to 16 of them, each with a length, a height, a direction and a steepness. `SeaWaves.CreateWind` makes them from a few numbers. Draw them with `Frame.Draw(new Sea(waves, look))`.
- **The sea goes to the horizon,** and has a ground only where the game draws one. Give a scene with it a [sky with haze](#sky-and-haze).
- **`density`** is how heavy something is compared with water: 0.5 floats half in the water, and more than 1 sinks. Use the `Mass` that belongs to it for the body, which decides how hard it pushes others.

**A river** is a line of points, each with a width. It is faster in the middle, in narrow places and before a fall, and white behind rocks and below a fall:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RiverGame.cs -->
```csharp
River river = new(
    [
        new RiverPoint(new Vector3(-8f, 2f, -16f), Width: 5f),
        new RiverPoint(new Vector3(0f, 1.9f, -10f), Width: 4.4f),
        new RiverPoint(new Vector3(0f, 1.8f, -4f), Width: 4.4f) { Fall = 1.6f },
        new RiverPoint(new Vector3(0f, 0.1f, 3f), Width: 5f),
        new RiverPoint(new Vector3(8f, 0f, 9f), Width: 4f),
    ],
    [new RiverRock(new Vector2(0.8f, 1f), Radius: 0.5f)]);
water = EffectWater.Load(start.Data, "effects/quiet-river.json");
water.River = river;
surface = devices.Graphics.CreateMesh(river.CreateSurface(cellSize: 0.2f));
```

Draw it with that mesh. The bed, the banks and the rocks belong to the game:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RiverGame.cs -->
```csharp
water!.Draw(frame, surface!);
```

- **Water runs down.** A point that is higher than the one before it is an error that says which one.
- **`Fall`** is how far the water drops at a point. The river leaves a gap there, and an effect fills it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RiverGame.cs -->
```csharp
// The effect of the waterfall begins at the foot of the fall and looks the way that the water goes.
effects = new EffectPlayer(devices.Graphics, ParticleView.Space);
Effect waterfall = Effect.Load(start.Data, "effects/waterfall.json");
effects.Start(waterfall, new Vector3(0f, 0.2f, -4f)).PointAlong(Vector3.UnitZ);
```

- **`waterfall` is made for a fall of 1.6 units that is 4.4 wide.** For another one, change its size with `Adjust`, or its numbers in SFXEDTR.
- **Things float down a river too.** Give `water.FindPoint` to `FloatingBodies`. The banks and rocks must be ground of the physics, or a log leaves the river and falls. The game decides what happens to it at the end.
- **What floats is the same in each run,** when the game steps everything in the same order. It makes no garbage. 50 crates on a stormy sea take 1.2 milliseconds in each step on a fast PC.
- **What it cannot do:** water does not lift or stop somebody who walks, a boat does not keep water out of its inside, things that float make no waves, and waves do not break on a beach.

### Water, weather, slime and jelly in 2D

Everything here is for a flat camera. The library has twelve to begin with: `calm-pond-2d`, `stream-2d`, `waves-2d`, `under-water-2d`, `drizzle-2d`, `downpour-2d`, `soft-snow-2d`, `blizzard-2d`, `ground-fog-2d`, `green-slime-2d`, `lava-slime-2d` and `wobbling-jelly-2d`:

```sh
dotnet run --project tools/Shvlchck.Cli -- effects calm-pond-2d games/StarCatch
```

The parts below are from a flat level with a pond, rain, slime and a hero of jelly who jumps into the water:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SplashGame.cs -->
```csharp
ArtStyle style = ArtStyle.PixelArt with { PixelsPerUnit = 32f };
water = EffectSideWater.Load(start.Data, "effects/calm-pond-2d.json", style);
Pond = water.AddLine(left: -4f, right: 6f, height: -0.5f);

rain = EffectFlatWeather.Load(start.Data, "effects/downpour-2d.json", style);
rain.Falling.SetLedges(Ledges);
rain.Falling.AddWater(Pond);

slime = EffectSlime.Load(start.Data, "effects/green-slime-2d.json", style);
slime.Place = new Vector2(-9f, 0f);
jelly = EffectJelly.Load(start.Data, "effects/wobbling-jelly-2d.json", style);
```

- **The style decides how all of it looks:** `ArtStyle.Realistic` is smooth, `Cartoon` has hard edges and few colors, and `PixelArt` keeps to the pixels of the art. Set `PixelsPerUnit` to that of your pictures, or the pixels do not fit together.
- **Your own pictures are never blurred.** In pixel art, water moves them by whole pixels.

In each step:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SplashGame.cs -->
```csharp
// The weather starts the lightning, so its step comes before that of the player.
rain!.Step(time.StepSeconds, new Vector2(0f, 1f), new Vector2(16f, 9f), effects!);
effects!.Step(time.StepSeconds);
water!.Step(time.StepSeconds);
slime.Step(time.StepSeconds);
jelly!.Step(time.StepSeconds);
```

The two vectors are the middle and the size of what the camera shows. In each picture, water comes after what it mirrors:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SplashGame.cs -->
```csharp
// Whatever is on a lower layer is mirrored in the water, and colored below its surface.
water!.Draw(frame, WaterLayer, bottom: -4f);
rain.Draw(frame);
effects!.Draw(frame, WaterLayer);
```

**Water.** A `WaterLine` is the surface of one pond. Tell it what falls in:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SplashGame.cs -->
```csharp
// The faster the fall, the higher the splash and the waves.
Pond.Splash(Hero.X, width: 1f, fallSpeed: -speed.Y);
```

- **`Splash`** throws drops as high as the thing fell. **`Push`** makes only waves, for somebody who wades or climbs out.
- **`FindHeight(x)`** says how high the water is, for a boat, or to see who is in it. Nothing floats by itself.
- **It comes to rest,** is the same in each run, and is a part of the game. It costs almost nothing when it is still.
- **A camera inside the water** needs nothing else. Give the pond a view of its own with `under-water-2d`.

**Rain, snow and fog.** `FlatWeather`, as `Falling`, has four depths, and only the one of the game lands on something. Where it lands, the game says with ledges:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SplashGame.cs -->
```csharp
/// <summary>What rain can land on: a bank, whose right end is the shore, and a thin ledge above it.</summary>
private static readonly Ledge[] Ledges = [new Ledge(-12f, -4f, 0f), new Ledge(-11f, -9f, 2.5f) { Thickness = 0.3f }];
```

- **For a level of tiles,** `Ledge.FindInTiles` finds them all. At most 512 are known at once, so give those near the camera when a level has more.
- **Nothing lands below another ledge,** so the ground under a roof stays dry and free of snow. `Thickness` says how far down the ground is solid, and nothing falls inside it.
- **Snow gets higher on every ledge.** `Settle()` puts all of it there at once. It is only seen, and nobody stands higher.
- **`FindLight`** makes the world gray or lights it with a flash:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SplashGame.cs -->
```csharp
world.LightColor = rain!.FindLight(Color.White);
frame.UseEffects(world);
```

- **`Ground`** is how high the ground is, for fog and for where lightning strikes.
- **`Share`, `IsCalm`, the wish for thunder and the sounds** work as in [a world with depth](#rain-snow-and-thunderstorms).

**Slime** lies around its `Place`. With a `Ceiling`, which is how high above the ground that is, it drips. `Push` pushes it away, such as from feet. Where slime hurts somebody is a rule of your game. **Without a file,** `frame.Draw(slime, drops)` draws any drops that the game moves by itself.

**Jelly** bends one picture. Tell its `Wobble` what happens, with `Land`, `Jump`, `Push` or `Hit`, and let the effect draw the sprite:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SplashGame.cs -->
```csharp
jelly!.Draw(frame, CreateBox(Hero + new Vector2(0f, 0.5f), Vector2.One, Color.White));
```

- **The size of the thing in the game does not change.** Its lower edge stays where it is, so it does not sink into the ground.
- **Each thing that wobbles needs an `EffectJelly` of its own.**

**What it costs** on a good graphics card at 2560 by 1440: a pond 0.15 milliseconds, a view full of water 0.4, fog 0.1, and rain, snow, slime and jelly less than 0.1 each.

### Metal, glass, wood and ground

In a world with depth, a thing can be made of something. It then shines in the sun and in the light of lamps, and mirrors what is around it. The library has 17 materials, and this copies one:

```sh
dotnet run --project tools/Shvlchck.Cli -- effects gold games/StarCatch
```

The parts below are from a game with a yard of paving stones that gets wet, a golden ball, a ball of glass and lava. A material is read once, and many things can wear it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/YardGame.cs -->
```csharp
gold = EffectSurface.Load(start.Data, "effects/gold.json");
glass = EffectSurface.Load(start.Data, "effects/clear-glass.json");
paving = EffectSurface.Load(start.Data, "effects/paving.json");
lava = EffectSurface.Load(start.Data, "effects/lava.json");
```

Give it to a mesh in place of a texture:

<!-- from tests/Shvlchck.Samples.Tests/Guide/YardGame.cs -->
```csharp
frame.Draw(new MeshInstance(ball!, gold!.Material) { Position = new Vector3(-1.2f, 0.5f, 0f) });
```

**What it mirrors** is a picture that the engine takes at a place of the game, from what the game draws anyway. Say where, and use it in every `Draw`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/YardGame.cs -->
```csharp
private readonly Surroundings surroundings = new() { Place = new Vector3(0f, 1f, 0f) };
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/YardGame.cs -->
```csharp
frame.UseSurroundings(surroundings);
```

- **It is taken once,** on the first picture with it, and costs nothing after that. After a door opened or the night came, call `TakeAgain`. For the next room, change `Place` too.
- **Without it, things mirror only the sky.** Metal has no color but what it mirrors, so without a sky and surroundings it is nearly black.
- **`SetRoom`** says where the walls and the floor are, so that a floor and large things mirror each thing at the right place:

<!-- from tests/Shvlchck.Samples.Tests/Guide/YardGame.cs -->
```csharp
// The floor mirrors what is around it at the right place, when it knows how large the yard is.
surroundings.SetRoom(new Vector3(-20f, 0f, -20f), new Vector3(20f, 12f, 20f));
```

- **Taking it again while the game runs** takes less than a millisecond on a fast PC. `IsSpread` spreads it over seven pictures.
- **What moves is not seen in it,** and things do not mirror each other or themselves. Water, glass and what is on the screen are not in it either.

**Glass** shows what is behind it, bent and in its color. It needs a perspective camera, and has to know how thick it is:

<!-- from tests/Shvlchck.Samples.Tests/Guide/YardGame.cs -->
```csharp
// A solid ball of glass is as thick as it is wide.
glass.Material.Thickness = BallSize;
```

- **Several panes** show the ones behind them. They are drawn from far to near, as other see-through things on the same `Layer`.
- **What glass cannot do:** it shows neither its back nor what is inside it, throws no shadow, and is not seen in water. It can only show what is on the picture, or in the surroundings.

**Anything can be wet.** `Wetness` goes from 0 to 1, and can change in every step:

<!-- from tests/Shvlchck.Samples.Tests/Guide/YardGame.cs -->
```csharp
float change = time.StepSeconds / SecondsUntilWet * (input.IsDown("rain") ? 1f : -1f);
paving!.Material.Wetness = Math.Clamp(paving.Material.Wetness + change, 0f, 1f);
```

**Lava** moves only when the game steps it, and lights nothing by itself. Put a [lamp](#lamps-in-a-world-with-depth) beside it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/YardGame.cs -->
```csharp
lava!.Step(time.StepSeconds);
```

- **For a material of your own,** make a `Material` with a color, `Roughness`, `Metalness`, `Coat` for varnish, `Bumps`, a glow and a `MaterialPattern`, or change a copy in SFXEDTR.
- **`PatternSize` is in units of the world:** a ring of wood, a pebble, or the height of a row of paving stones. It stays the same when the thing is scaled.
- **Ground goes on from one piece to the next.** The materials for a floor, gravel, grass, paving and soil, stay in their place in the world. For anything else, set `IsPatternInWorld`.
- **Patterns cost,** because the graphics card works them out for each pixel. A plain material costs little more than a texture, and a floor of gravel that fills half of a full HD picture about 2 milliseconds on a fast card. Lava is the most expensive.
- **A texture that is seen from far away** can also get smaller copies, with `smallerCopies` of `CreateTexture`. No material needs that.
- **A thing without a material is drawn as before.** Materials always look realistic, in every art style.

### Particles and shaking

`Shvlchck.Particles` lets many little pictures fly: dust, sparks, smoke, leaves or fireflies. It works in 2D and 3D, and needs a line in the `.csproj` file:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Particles/Shvlchck.Particles.csproj" />
```

A burst begins all at once, and a stream goes on:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SparksGame.cs -->
```csharp
// Little pictures of one kind that begin together. In a real game, this is in a data file.
private static readonly ParticleBurst Sparks = new()
{
    Color = new Color(1f, 0.9f, 0.6f),
    EndColor = new Color(1f, 0.4f, 0.1f),
    Count = 30,
    Size = 0.12f,
    Seconds = 0.6f,
    Spread = 0.1f,
    Speed = 4f,
    UpwardSpeed = 5f,
    Gravity = 15f,
    Fade = ParticleFade.Late,
};
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/SparksGame.cs -->
```csharp
// There are never more than 500 at once. When it is full, new ones are left out.
private readonly ParticleMaker maker = new(new ParticleCloud(mostAtOnce: 500, ParticleView.Flat));
private readonly ViewShake shake = new();
```

Move everything in `Update`, and begin a burst or a shake when something happens:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SparksGame.cs -->
```csharp
float seconds = time.StepSeconds;
maker.Cloud.Step(seconds);
shake.Step(seconds);
maker.AddStream(Smoke, Anvil, seconds);
secondsUntilBlow -= seconds;

if (secondsUntilBlow <= 0.0)
{
    secondsUntilBlow += SecondsBetweenBlows;
    maker.AddBurst(Sparks, Anvil);

    if (!IsCalm)
    {
        shake.Begin(strength: 0.2f, seconds: 0.4f);
    }
}
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/SparksGame.cs -->
```csharp
frame.UseCamera(camera);
frame.ShakeView(shake.GetOffset(frame.Blend));
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/SparksGame.cs -->
```csharp
maker.Cloud.Draw(frame, white!, frame.Blend, layer: 1);
```

- **Put bursts and streams into a data file.** `ParticleBurst` and `ParticleStream` describe themselves for the schema.
- **`ParticleView`** is `Flat` for a game seen from the side, `FromAbove` for one seen from above, where a particle has a place on the ground and a height, and `Space` for 3D. `ParticleCloud.GetPlace` makes a place from the ground and a height.
- **They have random numbers of their own,** so a recorded game plays the same with and without them. Never let a rule depend on them.
- **`ShakeView` comes after `UseCamera`.** It moves only the picture. The camera stays, so the mouse still finds the right place, and `DrawOnScreen` stands still. The strength is in units of the world.
- **Let players turn shaking off,** as `IsCalm` does here.
- To sort particles with people and trees, do not call `Draw` of the cloud. Take each one with `CreateSprite`, and give it the layer of its place.

### Things that burst, painted clouds and bands

**For fire, smoke, explosions and fireworks, [take an effect from the library](#play-an-effect-from-the-library).** It has all of this in one file, and is drawn in three art styles. What follows is for a game that needs something of its own.

A particle can have habits: it can bounce, circle around a point, be pulled to one, follow the wind of its cloud, and burst into others. In this game, a rocket bursts into stars:

<!-- from tests/Shvlchck.Samples.Tests/Guide/FireworkGame.cs -->
```csharp
// A rocket flies like every particle. When its time is over, it bursts into the stars.
private static readonly ParticleHabits BurstsAtTheTop = new() { Burst = Stars, WindShare = 0.5f };
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/FireworkGame.cs -->
```csharp
maker.Cloud.UseWind(Vector3.UnitX, strength: 1f);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/FireworkGame.cs -->
```csharp
// The maker steps its cloud, and lets things burst.
maker.Step(time.StepSeconds);
secondsUntilRocket -= time.StepSeconds;

if (secondsUntilRocket <= 0.0)
{
    secondsUntilRocket += SecondsBetweenRockets;
    maker.Add(Rocket, new Vector3(0f, -3f, 0f), habits: BurstsAtTheTop);
}
```

A `Painting` is a cloud, a glow, a ring or a star that the graphics card paints by itself, without a picture file:

<!-- from tests/Shvlchck.Samples.Tests/Guide/FireworkGame.cs -->
```csharp
// A real fire has many small clouds that rise and cool down. The part "puffs" of an effect does that.
frame.Draw(new Painting(PaintingPattern.Cloud, new Vector2(1.5f, 2f))
{
    Position = new Vector3(0f, -3.5f, 0f),
    Facing = SpriteFacing.Front,
    Color = new Color(0.2f, 0.18f, 0.18f),
    GlowColor = new Color(1f, 0.35f, 0.05f),
    HotColor = new Color(1f, 0.85f, 0.45f),
    Heat = 0.8f,
    Seconds = (float)seconds,
});
```

A `Ribbon` is a band along places that the game remembers, such as the last twenty of a comet:

<!-- from tests/Shvlchck.Samples.Tests/Guide/FireworkGame.cs -->
```csharp
// A place in memory that is used once and makes no garbage. The first point is the front.
Span<RibbonPoint> points = stackalloc RibbonPoint[TailLength];

for (int index = 0; index < tail.Count; index++)
{
    float rest = 1f - ((float)index / TailLength);
    points[index] = new RibbonPoint(tail[index], Width: 0.4f * rest, new Color(0.3f, 0.6f, 1f, rest));
}

frame.Draw(new Ribbon(), points[..tail.Count]);
```

- **`Step` of the maker takes the place of `Step` of its cloud.** Without it, nothing bursts.
- **`Heat` turns smoke into fire,** and `Wear` makes holes until nothing is left. Give each cloud another `Seed`, or all of them look the same.
- **`Softness` lets a cloud fade where it meets the ground,** in a world with depth. `IsLit` gives it the light of the sun and of lamps. The first cloud with softness makes the engine draw the distances, which costs a little.
- **`Look` is for art styles:** few colors, hard edges, a dark outline, or pixels of one size. A band has no pixels. In pixel art, draw small squares instead, as the effects do.

### Play an effect from the library

[SFXEDTR](../../editors/SFXEDTR/docs/man/README.md) has a library of finished effects, such as fire, smoke, explosions, fireworks, swings, shots and hits, magic, things that break and dissolve, lamps, moods, old screens, scene changes, water and materials. A game takes a copy of one and plays it with `Shvlchck.Effects`. This lists all of them, and copies one with its sounds into `data/effects` and `data/sounds`:

```sh
dotnet run --project tools/Shvlchck.Cli -- effects
dotnet run --project tools/Shvlchck.Cli -- effects heavy-hit games/StarCatch
```

A game in the engine's repository needs two lines in its `.csproj` file:

<!-- from tests/Shvlchck.Samples.Tests/Shvlchck.Samples.Tests.csproj -->
```xml
<ProjectReference Include="../../src/Shvlchck.Effects/Shvlchck.Effects.csproj" />
```

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Particles/Shvlchck.Particles.csproj" />
```

In `games/StarCatch/src`, both begin with `../../../src/`. The parts below are from a game in which each click makes a heavy hit. Load the effect once:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BlastGame.cs -->
```csharp
effects = new EffectPlayer(devices.Graphics, ParticleView.Flat);
heavyHit = Effect.Load(data, "effects/heavy-hit.json");
effects.Prepare(heavyHit);
sounds = new EffectSounds(data, devices.Mixer);
sounds.Prepare("sounds/heavy-hit.wav");
```

Start it at a place, and step everything in `Update`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BlastGame.cs -->
```csharp
if (input.WasPressed("hit") && input.MousePosition is Vector2 mouse
    && camera.ScreenToWorld(mouse, input.ScreenSize) is Vector3 place)
{
    effects!.Start(heavyHit!, place);
}

effects!.IsCalm = IsCalm;
effects.Step(time.StepSeconds);
shake.Step(time.StepSeconds);
flash.Step(time.StepSeconds);
DoWhatEffectsWishFor();
```

To change a few values of a file without a copy of it, give `Load` an `EffectVariant` with other colors, numbers or choices, such as `"ring.seconds"` for the seconds of the part `ring`.

An effect never changes the game. It says what it would like, and the game does it or not. [`EffectFeel`](#make-a-hit-feel-strong) does all of it but the sounds, and `EffectSounds` in `Shvlchck.SoundMaking` plays those. To decide for yourself, read the wishes:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BlastGame.cs -->
```csharp
foreach (EffectWish wish in effects!.Wishes)
{
    switch (wish.Kind)
    {
        case EffectWishKind.Shake:
            shake.Begin(wish.Strength, wish.Seconds);
            break;

        case EffectWishKind.Flash:
            flash.Begin(wish);
            break;
    }
}

sounds!.Play(effects.Wishes);
```

`EffectSounds` plays WAV files and [sounds that are made while they play](#sounds-that-are-made-while-they-play). Without `Prepare`, a sound is loaded when it is first heard. To let sounds come from [a place](#sounds-that-come-from-a-place-and-rooms), give `Play` a method that finds the place of a wish.

<!-- from tests/Shvlchck.Samples.Tests/Guide/BlastGame.cs -->
```csharp
world.Flash = flash.GetColor(frame.Blend);
frame.UseEffects(world);
frame.ShakeView(shake.GetOffset(frame.Blend));
effects!.Draw(frame, frame.Blend, layer: 1);
```

- **`Start` gives back the playing effect.** `MoveTo` lets it follow something, `PointAlong` turns what flies forward, and `Adjust` makes it larger, faster or stronger. `End` lets it finish softly, which an effect without an end needs, such as a torch. `Stop` takes it away at once.
- **The same seed looks the same.** Give it to `Start` as `seed`. Without it, each start looks a little different. Never let a rule of the game depend on an effect.
- **The art style** is the one in the file. For another one, give `Effect.Load` a style: `ArtStyle.Realistic`, `ArtStyle.Cartoon` or `ArtStyle.PixelArt`. [A game can also have its own](#how-often-an-effect-moves).
- **There is a limit:** 1,000 particles and 32 effects at once, unless you give the player other numbers. When there is no room, the least important goes first: smoke, puffs of fire, lamps and bends, then particles and pieces, and rings and flashes last. A part can say `"importance": "high"` in its file. An effect that goes on until the game ends it, such as a campfire, keeps its place. For very many hits at once, give the player more: 200 small explosions within one second need room for about 120 effects and 2,500 things.
- **Wind:** `UseWind` of the player gives a direction and a strength. Smoke, embers and ash follow it.
- **Fire goes on until you call `End`.** An explosion ends by itself. The files say in `height` how high an effect is, in units, so that you can choose a fitting `Adjust`.
- **Lamps need `UseEffects` in 2D and `UseLight` in 3D.** Without it, they do not shine, and the rest of the effect plays. Moods are loaded with `EffectMood.Load` and used with `Apply` on a `WorldEffects`. A [sky](#sun-moon-clouds-and-the-time-of-day) is read with `EffectSky.Load`. It has a `Step` for `Update` and `Use(frame)` for `Draw`, which also brings its light, haze, fog and beams.
- **[Bright light](#light-that-is-brighter-than-white) and [background blur](#blur-the-background-and-bend-the-picture)** are loaded with `EffectBrightLight.Load` and `EffectBlur.Load`. Both have a `Step` for `Update` and a `Use(frame)` for `Draw`. `FocusOn` of the blur moves the focus softly to another distance. A file does not make things bright: give your lamps and hot things a high `Glow` or `OwnLight`.
- **[Water](#water-that-mirrors-the-world)** is loaded with `EffectWater.Load`. It has a `Step` for `Update`, and `Draw` for each area.
- **[Materials](#metal-glass-wood-and-ground)** are loaded with `EffectSurface.Load`. Give their `Material` to a mesh. Only lava needs a `Step`.
- **Bends are drawn with the particles.** In 2D, the `layer` that you give to `Draw` decides what they bend: everything on it and below it.
- **Some effects write words or numbers,** such as `healing`, `damage` and `victory`. Give the player a font as `WordFont` before you start one, or `Start` stops the game. The `effects` command says so when you copy one.
- **Words lie over the picture,** on the screen layer with the number that you give to `Draw`. Draw effects on a low layer, or a large word lies over your menus, such as a page with results.
- **An effect that plays many times a second,** such as a small hit in a crowd, should not shake or vibrate each time. In your copy, set `"isOff": true` on its parts of the kind `feel`.
- **Connect `IsCalm` to a setting** that players can find.
- **To change an effect or build one from parts,** use SFXEDTR, or change your copy. `"isOff": true` leaves a part out. `check` finds mistakes. The library never changes your copy.
- **Some files have a `sound`,** such as rain, the sea and footprints. The effect player does not play it, but a [`SoundMaker`](#sounds-that-are-made-while-they-play) does.
- **Is the effect not there?** Then it belongs into the library too, as [the rules for a new game](../../.github/agents/SHVLCHCK-NewGame.agent.md#special-effects) say.

### What the library has

<!-- effect table: made from the files of the library, see EffectTableTests -->
The library has 326 effects. 249 of them are seen, and [77 are only heard](#sounds-that-are-made-while-they-play). The cost is what the heaviest effect of a group had in the air at once, and how much of the view it painted, as the editor shows it under the view. A group with no particles costs little: its parts are shapes, words and changes to a figure. A look of the whole picture costs one or more passes over all of it, so use few at once. The sentence that says what one effect is for is listed by the `effects` command, and [Play an effect from the library](#play-an-effect-from-the-library) shows a tested game that uses one.

#### Hits

| Group | Effects | For | Cost at most | It cannot |
|---|---|---|---|---|
| Bullets | Bright trail (`bright-trail`), Ricochet (`ricochet`) | Seeing where a shot goes | 52 particles, 2% | Find what the bullet hits |
| Comic hit | Black and white moment (`black-and-white-moment`), Speed lines (`speed-lines`) | Drawn-film drama at a hit | No particles | Look right in a calm game. Calm effects leave it out |
| Digging | Burst from the ground (`burst-from-the-ground`), Clod bursts (`clod-burst`), Soil from a shovel (`flying-soil`), Running mound (`running-mound`) | Something under or out of the ground | 108 particles, 10% | Change the ground of the game |
| Heavy hit | Freeze and zoom (`freeze-and-zoom`), Ground slam (`ground-slam`) | A blow that stops the game for a moment | 40 particles, 34% | Freeze a game that does not leave out its steps |
| Hit on a figure | Copies behind a dash (`copies-behind-a-dash`), Outline (`outline`), Outline through walls (`outline-through-walls`), White flash (`white-flash`) | A sign on the figure that was hit | No particles | Work without a `FigureLook` |
| Hit sparks | Earth hit (`earth-hit`), Metal hit (`metal-hit`), Wood hit (`splinters`), Stone hit (`stone-chips`), Water hit (`water-splash`) | What flies off the material that is hit | 43 particles, 5% | Know the material. The game picks the effect |
| Marks | Bullet hole (`bullet-hole`), Crack (`crack`), Scorch mark (`scorch-mark`) | What stays after a hit | 55 particles, 2% | Move along with a thing, and more than 64 at once unless the game asks for more |
| Numbers and words | Critical hit (`critical-hit`), Damage number (`damage`), Healing (`healing`), Miss (`miss`) | Damage, healing and words | 43 particles, 15% | Draw anything but numbers and short words, and need a font |
| Shaking and flashes | Earthquake (`earthquake`), Heavy hit (`heavy-hit`), Small hit (`small-hit`) | A felt knock | 39 particles, 38% | Flash more than three times in a second |
| Shots | Cannon (`cannon-shot`), Flying shell (`flying-shell`), Pistol (`pistol-shot`), Shell hits (`shell-hit`), Shotgun (`shotgun-shot`) | The muzzle and where a shell strikes | 110 particles, 98% | Choose the weapon or hit |
| Swings | Claws (`claws`), Double cut (`double-cut`), Heavy axe (`heavy-axe`), Sword (`sword`), Whip (`whip`) | A crescent behind a blade | 68 particles, 11% | Work without the game saying where the blade is |
| Warning areas | Warning circle (`warning-circle`), Warning slice (`warning-slice`), Warning strip (`warning-strip`) | A hit that is announced | 0 particles, 30% | Damage anybody when it fills |

#### Breaking and changing

| Group | Effects | For | Cost at most | It cannot |
|---|---|---|---|---|
| Dissolving | Appearing (`appearing`), Blown to dust (`blown-to-dust`), Burning away (`burning-away`), Melting into light (`melting-into-light`) | A thing that vanishes or appears | 109 particles, 24% | Take it out of the rules. The game does that |
| Hidden things | Invisible shimmer (`invisible-shimmer`), Scanner (`scanner`), Seen in lamplight (`seen-in-lamplight`) | What one should not or only barely see | 10 particles, 0% | Hide a thing from the rules, only from the eye |
| Shattering | Breaking clay (`breaking-clay`), Bursting metal (`bursting-metal`), Crumbling earth (`crumbling-earth`), Shattering glass (`shattering-glass`) | Things that break into pieces of themselves | 84 particles, 19% | Break a mesh without a `BrokenMesh` |
| Teleport and hologram | Hologram (`hologram`), Lost signal (`lost-signal`), Teleport (`teleport`) | A figure that jumps or is only light | 42 particles, 20% | Move the figure. The game does that between |

#### Fire and blasts

| Group | Effects | For | Cost at most | It cannot |
|---|---|---|---|---|
| Bending | Heat haze (`heat-haze`), Shock wave (`shock-wave`) | Heat and the wave of a blast | 14 particles, 36% | Bend what is drawn above its layer |
| Embers and ash | Falling ash (`falling-ash`), Rising embers (`rising-embers`) | A mood after or near a fire | 176 particles, 2% | Set anything on fire |
| Explosions | Big blast (`big-blast`), Magic burst (`magic-burst`), Plasma blast (`plasma-blast`), Poison cloud (`poison-cloud`), Small pop (`small-pop`) | Bombs, spells and pops | 141 particles, 319% | Hurt anybody, or break real things |
| Fire | Burning house (`burning-house`), Torch fire (`burning-torch`), Campfire (`campfire`), Candle (`candle`), Flames on the ground (`ground-flames`) | Flames that go on | 222 particles, 122% | Spread. The game starts one effect for each place |
| Fireworks | Colored ball (`colored-ball`), Crackling stars (`crackling-stars`), Finale (`finale`), Golden willow (`golden-willow`) | Parties and finales | 541 particles, 5% | Light a world by day |
| Smoke | Chimney smoke (`chimney-smoke`), Dust cloud (`dust-cloud`), Steam (`steam`) | Smoke, steam and dust | 43 particles, 98% | Fill a room, or block sight in the rules |

#### Magic and energy

| Group | Effects | For | Cost at most | It cannot |
|---|---|---|---|---|
| Beams | Charged beam (`charged-beam`), Draining beam (`draining-beam`), Steady beam (`steady-beam`) | A ray that joins two places | 22 particles, 8% | Stop at walls. The game says where it ends |
| Black hole | Black hole (`black-hole`), Implosion (`implosion`) | Matter that is pulled in | 58 particles, 112% | Pull the things of the game. That is a rule of the game |
| Charging up | Charge released (`charge-released`), Large charge (`charging-large`), Small charge (`charging-small`) | Gathering strength before a blow | 84 particles, 139% | Move a figure or raise the stones of a real floor |
| Conditions | Asleep (`asleep`), Burning (`burning`), Cursed (`cursed`), Frozen (`frozen`), Poisoned (`poisoned`), Stunned (`stunned`), Turned to stone (`turned-to-stone`) | A state that stays on a figure | 46 particles, 27% | Choose when it ends. The game calls `End` |
| Flying magic | Comet (`comet`), Fireball (`fireball`), Magic missile (`magic-missile`), Meteor (`meteor`), Rain of arrows (`rain-of-arrows`) | Missiles that the game moves | 136 particles, 63% | Aim or hit. The game moves it with `MoveTo` and ends it |
| Healing and strength | Aura (`aura`), Healing light (`healing-light`), Stronger (`stronger`), Weaker (`weaker`) | Good and bad changes to a figure | 26 particles, 70% | Change a number of the game |
| Ice | Cold breath (`cold-breath`), Creeping frost (`creeping-frost`), Crystals from the ground (`ice-crystals`) | Cold that freezes what it meets | 76 particles, 138% | Slow anybody. That is a rule of the game |
| Lightning | Chain lightning (`chain-lightning`), Electric arc (`electric-arc`), Far flicker (`far-flicker`), Forked bolt (`forked-bolt`) | A strike between places | 29 particles, 118% | Pick who is hit |
| Magic circles | Turning magic circle (`large-circle`), Simple magic circle (`simple-circle`), Warning runes (`warning-runes`) | A mark on the ground for a spell | 57 particles, 72% | Lie on a wall in 3D |
| Portals | Portal on the ground (`portal-on-the-ground`), Portal ring (`portal-ring`), Tear in the air (`tear-in-the-air`) | A way into another place | 37 particles, 97% | Carry anybody. The game does that |
| Shields | Breaking shield (`breaking-shield`), Bubble shield (`shield-bubble`), Honeycomb shield (`shield-honeycomb`), Shield wall (`shield-wall`) | Protection that shows where it is hit | 108 particles, 103% | Stop anything. That is a rule of the game |

#### Rewards and signs

| Group | Effects | For | Cost at most | It cannot |
|---|---|---|---|---|
| Celebration | Confetti (`confetti`), Level up (`level-up`), Victory (`victory`) | A win or a new level | 135 particles, 36% | Draw the game's own letters. The words are plain text |
| Combo and countdown | Combo (`combo`), Countdown (`countdown`) | Counts and starting signals | 14 particles, 13% | Keep the count. The game says the number with `Say` or stops the effect |
| Picking up | Coin picked up (`coin`), Gem picked up (`gem`), Heart picked up (`heart`), Picked up (`picked-up`) | A reward that flies to its counter | 13 particles, 6% | Count. The game counts and says where the counter is |
| Shine | Card shine (`card-shine`), Soft pulsing (`soft-pulsing`) | Drawing the eye to a card | 3 particles, 68% | Work in a world with depth |
| Treasure | Light from a chest (`light-from-a-chest`), Opening chest (`opening-chest`), Treasure light (`treasure-light`) | Something precious and a chest that opens | 48 particles, 38% | Draw the chest. The game draws it and picks the moment |

#### Weather and sky

| Group | Effects | For | Cost at most | It cannot |
|---|---|---|---|---|
| Fog and sunbeams | Beams through the trees (`beams-through-trees`), Dusty room (`dusty-room`), Fog that parts (`fog-that-parts`), Morning mist (`morning-mist`) | Mist over a lake, fog that parts, and light that is seen in the air | No particles. Passes over the picture at half its size | Be seen in mirrors, or come from lamps |
| Fog in 2D | Ground fog in 2D (`ground-fog-2d`) | Fog that lies on the ground of a flat level | No particles. At most 0.1 milliseconds on a good graphics card | Flow around walls |
| Rain and snow | Blizzard (`blizzard`), Downpour (`downpour`), Drizzle (`drizzle`), Ash from a far fire (`falling-ash`), Hail (`hail`), Soft snow (`soft-snow`), Thunderstorm (`thunderstorm`) | Drizzle, a downpour, hail, soft snow, a blizzard, falling ash and a thunderstorm | No particles, but one for a bolt. Up to 0.6 milliseconds on a good graphics card | Come in at the side of a roof, or play its sounds by itself |
| Rain and snow in 2D | Blizzard in 2D (`blizzard-2d`), Downpour in 2D (`downpour-2d`), Drizzle in 2D (`drizzle-2d`), Soft snow in 2D (`soft-snow-2d`) | Drizzle, a downpour with lightning, soft snow and a blizzard for a flat level | No particles, but one for a bolt. Hardly to be measured on a good graphics card | Know the ledges. The game says where they are |
| Sky and haze | Clear day (`clear-day`), Hazy evening (`hazy-evening`) | A plain sky with its air, for a world with depth | Nearly nothing | Show clouds or the time |
| Sky at night | Northern lights (`northern-lights`), Shooting stars (`shooting-stars`), Starry night (`starry-night`) | Stars, northern lights and shooting stars | Little. Northern lights cost the most | Light the ground in the colors of the northern lights |
| Sky by day | Clear noon (`clear-noon`), Gray day (`gray-day`), Rainbow after the rain (`rainbow`), Sunset (`sunset`), Whole day in a minute (`whole-day`) | Noon, sunset, clouds, a rainbow and a whole day | Little | Rain by itself, or throw the shadows of clouds |
| Wind | Gusts (`gusts`), Light breeze (`light-breeze`), Sandstorm (`sandstorm`), Storm (`storm`), Whirlwind (`whirlwind`) | A breeze, gusts, a storm, a whirlwind and a sandstorm | Whirlwind 421 particles, 138%. Sandstorm 171 particles, 342%. The others nearly nothing | Move the things of the game. The rules ask the wind and do that |

#### Water

| Group | Effects | For | Cost at most | It cannot |
|---|---|---|---|---|
| Lake | Light under water (`light-under-water`), Mountain lake (`mountain-lake`), Muddy pond (`muddy-pond`), Puddle (`puddle`), Swimming pool (`swimming-pool`) | A lake, a pond, a pool, puddles and light on the ground under water, in a world with depth | No particles. The world is drawn a second time for the mirror | Have waves, flow, or work with a flat camera. "Seen from the side" does |
| River | Quiet river (`quiet-river`), Rapids (`rapids`), Waterfall (`waterfall`) | Water that flows, and a waterfall | 143 particles, 75% | Know its way. The game brings the line |
| Sea | Gentle sea (`gentle-sea`), Stormy sea (`stormy-sea`) | Waves up to the horizon | No particles, but every pixel of the water costs | Break on a beach |
| Seen from the side | Calm pond in 2D (`calm-pond-2d`), Stream in 2D (`stream-2d`), Under water in 2D (`under-water-2d`), Waves with splashes in 2D (`waves-2d`) | A calm pond, a stream, waves with splashes, and a view from under water, for a flat level | No particles. Up to 0.4 milliseconds when water fills the view | Let things float, or know who falls in. The game says it |
| Splash | Honey splash (`honey-splash`), Large splash (`large-splash`), Small splash (`small-splash`) | Something falls into water | 628 particles, 23% | Make the ring. The game does that |

#### Nature and ground

| Group | Effects | For | Cost at most | It cannot |
|---|---|---|---|---|
| Dust and sparks | Drifting dust (`drifting-dust`), Falling leaves (`falling-leaves`), Fireflies (`fireflies`), Metal sparks (`metal-sparks`) | Air that is alive in a quiet place | 91 particles, 4% | Collide with anything but the ground |
| Footprints and tracks | Footprints in sand (`footprints-in-sand`), Footprints in snow (`footprints-in-snow`), Trampled grass (`trampled-grass`), Wheel marks in mud (`wheel-marks-in-mud`) | Marks of shoes and wheels in snow, sand and mud, and trodden grass | No particles. Under half a millisecond on a good graphics card | Change the ground for the physics, or press by itself. The game says where a foot is |
| Grass | Dry grass (`dry-grass`), Meadow (`meadow`) | A meadow or dry grass that moves in the wind | No particles. Under half a millisecond for a million blades on a good graphics card | Know what pushes it, or stay down by itself. The game says both |
| Slime and jelly | Green slime (`green-slime-2d`), Lava slime (`lava-slime-2d`), Wobbling jelly (`wobbling-jelly-2d`) | Green slime, slime of lava, and jelly that wobbles, for a flat game | No particles. Under 0.1 milliseconds | Hurt anybody, or change the size that counts for hits |

#### Materials

| Group | Effects | For | Cost at most | It cannot |
|---|---|---|---|---|
| Glass | Clear glass (`clear-glass`), Colored glass (`colored-glass`), Frosted glass (`frosted-glass`) | Clear, colored and frosted glass | No particles, but every pixel of it costs | Show its back, or throw a shadow |
| Ground | Grass (`grass`), Gravel (`gravel`), Paving (`paving`), Soil (`soil`) | Gravel, grass, paving and soil, dry or wet | No particles, but every pixel of it costs | Have blades or stones that stand out at the edge |
| Lava | Glowing cracks (`glowing-cracks`), Lava (`lava`) | Lava that moves, and a crust with glowing cracks | No particles, but it is the most expensive material | Light anything. The game puts a lamp beside it |
| Metal | Brushed metal (`brushed-metal`), Gold (`gold`), Polished metal (`polished-metal`), Scratched metal (`scratched-metal`) | Polished, brushed and scratched metal, and gold | No particles | Mirror what moves |
| Wood and stone | Dry stone (`dry-stone`), Polished wood (`polished-wood`), Raw wood (`raw-wood`), Wet stone (`wet-stone`) | Varnished and raw wood, dry and wet stone | No particles, but every pixel of it costs | Change the outline of a thing |

#### Light and moods

| Group | Effects | For | Cost at most | It cannot |
|---|---|---|---|---|
| Bright light | Eyes in the dark (`eyes-in-the-dark`), Glowing metal (`glowing-metal`), Sun glare (`sun-glare`) | Dazzle in the dark and hot things | One or more passes over the whole picture | Make a thing bright by itself. The game gives it `Glow` |
| Lamps and glow | Lantern (`lantern`), Magic stone (`magic-stone`), Neon sign (`neon-sign`), Torch light (2D) (`torch`) | Small lights in a flat world | 35 particles, 4% | Cast shadows |
| Lamps in 3D | Torch light (3D) (`flickering-torch`), Stage lights (`stage-lights`), Street lamp (`street-lamp`) | Lamps that light a world with depth | 170 particles, 14% | Light a flat picture |
| Moods | Blue night (`blue-night`), Burrow (`burrow-battle`), Cold morning (`cold-morning`), Golden evening (`golden-evening`), Mill at night (`mill-battle`), Old photo (`old-photo`), Orchard (`orchard-battle`) | The light of a time of day | Nearly nothing | Replace the lamps of the game |

#### Screen and scene changes

| Group | Effects | For | Cost at most | It cannot |
|---|---|---|---|---|
| Background blur | Close-up (`close-up`), Focus that moves (`focus-that-moves`), Toy world (`toy-world`) | Guiding the eye to what is near or far | One or more passes over the whole picture | Blur one figure and keep another sharp at the same distance |
| Old screens | Bad signal (`bad-signal`), Old film (`old-film`), Old TV (`old-tv`) | A look of an old picture | One or more passes over the whole picture | Leave texts alone when its file covers them |
| On the lens | Frost on the lens (`frost-on-the-lens`), Rain on the lens (`rain-on-the-lens`) | Weather on the camera | One or more passes over the whole picture | Leave every pixel of pixel art whole |
| Scene changes | Blinds (`blinds`), Burning picture (`burning-picture`), Closing circle (`closing-circle`), Melting picture (`melting-picture`), Shattering picture (`shattering-picture`), Slash through the picture (`slash-through-the-picture`), Through big pixels (`through-big-pixels`), TV off (`tv-off`), Wipe (`wipe`) | From one scene to the next | One or more passes over the whole picture | Hold the game still. The game does that with `IsOver` |
| Views | Big pixels (`big-pixels`), Color fringes (`color-fringes`), Danger at the edges (`danger-at-the-edges`), Fisheye (`fisheye`), Night vision (`night-vision`) | A look through something | One or more passes over the whole picture | Keep texts clear when its file covers them |

#### Sounds

| Group | Effects | For | Cost at most | It cannot |
|---|---|---|---|---|
| Blasts that are heard | Far blast (`far-blast`), Huge blast (`huge-blast`), Small blast (`small-blast`) | Bangs from small to far away | No particles. At most 8 of a kind at once | Hurt anybody or shake the view. The game does that |
| Drops that are heard | After the rain (`after-the-rain`), Drops in a cave (`cave-drops`), Dripping tap (`dripping-tap`) | Single drops in a cave, at a tap or after rain | No particles. At most 8 of a kind at once | Ring where a drop is seen to fall. The game does that |
| Filters | Behind a wall (`behind-a-wall`), Old radio (`old-radio`), Telephone (`telephone`), Under water (`under-water`) | Behind a wall, under water, on a radio and on a telephone | No particles. One filter | Know where the wall or the water is. The game says it |
| Fire that is heard | Fireplace (`fireplace`), Large blaze (`large-blaze`), Crackling campfire (`small-campfire`), Fluttering torch (`torch`) | Fires from a torch to a burning house | No particles. At most 8 of a kind at once | Be louder near a fire that is seen unless the game gives it a place |
| Hits that are heard | Dull hit (`dull-hit`), Breaking glass (`hit-on-glass`), Hit on metal (`hit-on-metal`), Hit on stone (`hit-on-stone`), Splash (`hit-on-water`), Hit on wood (`hit-on-wood`) | Blows on wood, stone, metal, glass, water and something soft | No particles. At most 8 of a kind at once | Know the material. The game picks the sound |
| Magic that is heard | Bright spell (`bright-spell`), Dark spell (`dark-spell`), Healing spell (`healing-spell`), Quick charm (`quick-charm`) | Spells that glitter, sink or heal | No particles. At most 8 of a kind at once | Cast anything. The game does that |
| Rain that is heard | Heavy rain (`heavy-rain`), Light rain (`light-rain`), Rain on a lake (`rain-on-lake`), Rain on leaves (`rain-on-leaves`), Rain on a tent (`rain-on-tent`), Rain on a tin roof (`rain-on-tin-roof`), Rain on wood (`rain-on-wood`), Steady rain (`steady-rain`) | Rain on earth, leaves, cloth, tin, wood and water | No particles. At most 8 of a kind at once | Know what it falls on. The game picks the sound |
| Rewards that are heard | Good news (`good-news`), Great victory (`great-victory`), Secret found (`secret-found`), Small reward (`small-reward`) | Short tunes for good news and wins | No particles. At most 8 of a kind at once | Be a song. The Soundtrack Editor makes those |
| Rockets that are heard | Falling shell (`falling-shell`), Hissing rocket (`hissing-rocket`), Whistling rocket (`whistling-rocket`) | Whistling and hissing before a bang | No particles. At most 8 of a kind at once | Bang by itself. The game plays a blast after it |
| Rooms | Cave (`cave`), Church (`church`), Forest (`forest`), Long corridor (`long-corridor`), Small room (`small-room`) | The echo of a room, a church, a cave, a corridor or a forest | No particles. One echo, for the room of the listener | Know the walls. The game says who is in which room |
| Running water that is heard | Forest stream (`forest-stream`), Trickle (`trickle`), Roaring rapids (`white-water`), Wide river (`wide-river`) | A trickle, a stream, rapids and a wide river | No particles. At most 8 of a kind at once | Follow a river on the screen. The game gives it places |
| Sounds that move | Bee (`bee`), Passing car (`passing-car`), Thunder after the flash (`thunder-after-the-flash`) | A bee, a car that passes and thunder that comes late | No particles. At most 8 of a kind at once | Follow a figure by itself. The game moves it |
| Steps | Heavy person on stone (`heavy-step-on-stone`), Step on grass (`step-on-grass`), Step on gravel (`step-on-gravel`), Step on leaves (`step-on-leaves`), Step on metal (`step-on-metal`), Step in mud (`step-on-mud`), Step on sand (`step-on-sand`), Step in snow (`step-on-snow`), Step on stone (`step-on-stone`), Step in water (`step-on-water`), Step on wood (`step-on-wood`) | Steps on the ground that the game names | No particles. At most 8 of a kind at once | Know the ground or the moment of a step. The game says both |
| Swings that are heard | Heavy swing (`heavy-swing`), Light swing (`light-swing`), Whirling rope (`rope-swing`) | A blade, an axe or a rope that pushes the air | No particles. At most 8 of a kind at once | Hit. The game plays a hit too |
| Thunder | Distant thunder (`distant-thunder`), Near thunder (`near-thunder`), Thunder over the hills (`thunder-over-the-hills`) | Thunder that is near or far away | No particles. At most 8 of a kind at once | Flash. The game shows the lightning first |
| Waves that are heard | Lake shore (`lake-shore`), Ocean beach (`ocean-beach`), Quiet beach (`quiet-beach`), Waves in a storm (`storm-waves`) | Small waves on a shore up to a storm | No particles. At most 8 of a kind at once | Break where a wave is seen |
| Wind that is heard | Breeze in the leaves (`breeze-in-leaves`), Howling wind (`howling-wind`), Cold mountain wind (`mountain-wind`), Storm wind (`storm-wind`), Wind over grass (`wind-over-grass`) | A breeze, a howling wind and a storm | No particles. At most 8 of a kind at once | Bend the grass. The wind of the engine does that |
<!-- end of effect table -->

### Rewards and signs

A coin that is picked up flies to where the game counts coins. The effect gets that place as its second point, with `ReachTo`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RewardGame.cs -->
```csharp
effects!.Start(coin!, table).ReachTo(counter);
```

- **The game counts at once,** and the picture only flies. The effect never changes the game.
- **For any other thing that should fly to a place,** a particle of a copy can say `"fliesToEnd"`: after which part of its life it leaves its own way and sets out, such as 0.35.
- **A shine over a card** (`card-shine`) and a soft pulse (`soft-pulsing`) are started with `ShowOn` on the look of the card, as [a condition](#cast-a-spell) is.

**A bar that follows late,** such as for health, is no effect. The bar shows the health at once, and a pale bar behind it follows with [`BlendedValue`](#a-value-that-follows-a-goal), so that one sees how much was lost:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RewardGame.cs -->
```csharp
private readonly BlendedValue lateHealth = new(SecondsBehind, stepsPerSecond: 60);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/RewardGame.cs -->
```csharp
lateHealth.StepTo(Health);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/RewardGame.cs -->
```csharp
DrawBar(frame, lateHealth.Get(frame.Blend), new Color(1f, 0.9f, 0.7f));
DrawBar(frame, Health, new Color(0.85f, 0.2f, 0.25f));
```

### Make a hit feel strong

A strong hit is a small sequence, and not one large effect:

1. **Contact.** Sparks, a bright star and a sound, at the place of the hit.
2. **A freeze** of a few hundredths of a second. The game stands still, and only the effects move.
3. **Then the shake,** and whoever was hit is thrown back. Both are seen well then, because everything was still before.

The library has all of it, in the groups Swings, Hit sparks, Heavy hit and Numbers and words. `EffectFeel` does for a game what effects wish for: it shakes, zooms, flashes, makes a picture black and white, [vibrates the gamepad](#make-the-gamepad-vibrate), and says when to stand still. Only the sounds are left out: `EffectSounds` plays them, as in the example above. The parts below are from a game in which somebody swings an axe at a post.

**Stand still.** Leave out everything of the game while `IsFrozen` is true, but never the effects:

<!-- from tests/Shvlchck.Samples.Tests/Guide/HitGame.cs -->
```csharp
if (!feel.IsFrozen)
{
    StepWorld(time.StepSeconds, input);
}

effects!.IsCalm = IsCalm;
effects.Step(time.StepSeconds);
feel.Step(time.StepSeconds, effects.Wishes);
```

In `Draw`, call `Show` after `UseCamera` and before `UseEffects`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/HitGame.cs -->
```csharp
frame.UseCamera(camera);
feel.Show(frame, frame.Blend, world);
frame.UseEffects(world);
```

- **Recordings stay right,** because a freeze is counted in steps, and calm effects do not change it. A key that is pressed for the first time during a freeze is lost. When a game must not lose it, remember it and use it in the next step that is not frozen.
- **To leave the freeze out,** set `CanFreeze` to false, such as in a game for several people at once. Everything else stays. Do not make it a setting of the player: a recording would go on differently.
- **Two hits at once** do not stop the game for twice as long.
- **To let the hits be felt,** give `EffectFeel` the gamepad once, as below.

<!-- from tests/Shvlchck.Samples.Tests/Guide/HitGame.cs -->
```csharp
feel.Vibration = devices.Vibration;
```

**A swing leaves a crescent.** Start its effect when the blade begins to move, and say in each step where the blade begins and ends. The band turns with the blade, so it is round even when a swing takes only four steps:

<!-- from tests/Shvlchck.Samples.Tests/Guide/HitGame.cs -->
```csharp
band = effects!.Start(swing!, FindOnAxe(distance: 1.5f));
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/HitGame.cs -->
```csharp
band.Swing(handle: FindOnAxe(distance: 0.5f), tip: FindOnAxe(distance: 1.5f));
```

**The hit itself** is several effects at one place. What flies off differs by what is hit: `metal-hit`, `stone-chips`, `splinters`, `earth-hit` and `water-splash`.

<!-- from tests/Shvlchck.Samples.Tests/Guide/HitGame.cs -->
```csharp
effects!.Start(splinters!, place).PointAlong(-Vector3.UnitX);
effects.Start(heavy!, place);
effects.Start(damage!, place).Say(points);
effects.Start(flash!, place).ShowOn(postLook);
```

- **Words and numbers** need a font. Give the player one as `WordFont`. `Say` takes a number or a short word. Words move aside for each other, stay inside the picture and have an edge, so that they can be read in front of anything.
- **A `look` changes a figure:** a flash of one color, an outline, or copies behind a fast move. Make one `FigureLook` for each figure, give it to the effect with `ShowOn`, and draw the figure with it in place of `frame.Draw`. It takes a sprite, a mesh or several of them. Without an effect, it draws the same as before.

<!-- from tests/Shvlchck.Samples.Tests/Guide/HitGame.cs -->
```csharp
private readonly FigureLook postLook = new();
```

- **An outline can show through walls,** in a game with depth. `Thickness` says how far in front of the figure something must be to count as a wall.
- **Marks stay** when their effect is over, such as burned ground, cracks and bullet holes. There are at most 64, unless you give the player `mostMarks`. The oldest fade first, and `ClearMarks` removes all, such as in a new level.
- **In a game with depth, a mark lies on whatever solid thing is there,** up to its edge. For a wall, give the effect the direction away from it with `PointAlong`. A mark needs a camera with a perspective view and ground that is drawn as meshes. It also colors another solid thing that is within its reach and faces the same way, and it does not move along with a thing.
- **Warning areas** fill up until the hit comes: `warning-circle`, `warning-slice` and `warning-strip`. Their edge and the moving front can be told apart without colors. Use `Adjust` to make the time and the size fit your attack.
- **`IsCalm` leaves out the black and white and the zoom,** and makes shaking and flashes softer. For everybody, a picture in black and white counts as a flash, and there are at most three in one second.

### Cast a spell

The library has beams, lightning, shields, portals, magic circles, ice, and conditions such as burning or cursed. They are played like every other effect. Some of them also need to know from the game where something is. The parts below are from a game in which a witch casts lightning, a beam and ice.

**Lightning and beams** go from the place of the effect to another place. `ReachTo` names one place, and `ReachAlong` several, over which lightning jumps from one to the next:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SpellGame.cs -->
```csharp
effects!.Start(chain!, witch).ReachAlong(others);
```

Both ends can move. For a beam that goes on, say in each step where it begins and ends:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SpellGame.cs -->
```csharp
ray.MoveTo(witch);
ray.ReachTo(onShield);
```

- **A beam goes through everything.** The game finds out what it hits, and says where it ends.
- **A beam goes on** until `End`. Lightning ends by itself.
- **The same seed gives the same lightning.** It is only a picture: decide first who is hit, and then start it.
- **Lightning counts as a flash.** When there are too many in one second, the next is only half as bright, so that a player still sees where it goes.

**A shield ripples where it is hit.** Say where, and the ripple, the sparks and the sound come from there. Up to 8 ripples are seen at once:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SpellGame.cs -->
```csharp
shield.Hit(onShield);
```

- **The shield stays** until `End`. The place can also be inside or outside of the ball, because only the direction counts.
- **It is only a picture too.** Whether something is stopped is a rule of the game.
- **Where a shield or a portal meets the ground, it glows.** In a game with depth, the ground must be drawn as meshes. In 2D, the file says with `groundBelow` how far below the middle the ground is.

**A condition** changes a figure with a `FigureLook`, as [a hit does](#make-a-hit-feel-strong). It goes on until the game ends it. Ice then bursts, and stone crumbles:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SpellGame.cs -->
```csharp
frozen = effects!.Start(ice!, others[1]);
frozen.ShowOn(looks[1]);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/SpellGame.cs -->
```csharp
frozen.End();
```

- **The place of a condition is the middle** of the figure. The library expects one that is two units tall, with its feet one unit lower. For another size, use `Adjust`.
- **One figure can have several at once.** It shows up to three tints. Each condition also has a sign of its own, such as crystals at the feet, so that nobody has to tell colors apart.
- **A figure needs a picture or a mesh of its own.** The tint covers only what is drawn with its `FigureLook`.

**What flies,** such as a fireball, is moved by the game with `MoveTo` and turned with `PointAlong`. Call `End` when it arrives, and its burst begins there.

**To draw a pattern without an effect,** such as runes on a door, use `PatternPainting`. A `MixedPattern` says which of the 26 patterns it has, how two are mixed, and how much of it has grown:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SpellGame.cs -->
```csharp
MixedPattern runes = new(PatternForm.RuneRing) { Repeat = 12f, Spin = 0.4f };
frame.Draw(new PatternPainting(runes, new Vector2(2.4f))
{
    Position = witch,
    Color = new Color(0.5f, 0.3f, 1f),
    HotColor = Color.White,
    Seconds = seconds,
});
```

### Break, dissolve and change the picture

The library has effects with which things break into pieces of themselves, burn away, appear, turn into a hologram or hide. It also has looks of the whole picture, such as an old TV, and ways from one scene to the next. The parts below are from a game with a pot that breaks, a letter that burns and a ghost that only a lamp shows.

**A thing breaks** with a `FigureLook`, as [a condition](#cast-a-spell) has one. Start the effect at the place of the hit, and draw the thing with its look:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BreakGame.cs -->
```csharp
PlayingEffect pieces = effects!.Start(breaking!, hit);
pieces.PointAlong(Vector3.UnitX);
pieces.ShowOn(pot);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/BreakGame.cs -->
```csharp
pot.Draw(frame, CreateThing(potPlace, new Color(0.7f, 0.35f, 0.2f)));
```

- **Go on drawing the thing** also when it is broken. The look draws nothing whole any more, and `IsGone` is true. Its pieces are drawn with the effects.
- **`Restore` makes it whole again,** such as at the beginning of a new round. An effect that lets a thing appear does the same.
- **Whether it is broken is a rule of the game.** Take it out of the walls and other rules yourself, at the moment of the hit.
- **The effects expect a thing about two units tall for a figure, and half a unit for a brick.** For another size, use `Adjust`.
- **A mesh needs its pieces before.** Make a `BrokenMesh` from its `MeshData` while the game loads, and give it to `BreaksInto`. It cuts boxes, balls and other solid shapes without holes and dents. Without it, a figure of several meshes falls apart into these. Dispose of it at the end.

**What burns, crumbles or melts into light** works the same way. It is gone when the effect has covered all of it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BreakGame.cs -->
```csharp
effects!.Start(burning!, letterPlace).ShowOn(letter);
```

**What is seen only in the light of a lamp** has to know the lamp. Without it, the first lamp of the effect counts:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BreakGame.cs -->
```csharp
ghost.Lamp = new Lamp(3f) { Position = ghostPlace + new Vector3(MathF.Sin(seconds) * 4f, 0f, 1f) };
```

For a scan, call `Hide` of the look first. The thing is then seen only while the scan passes.

**A look of the whole picture** is an `EffectScreen`. It is there at once, unless you call `HideAtOnce`, and comes and goes with `Show` and `Hide`. Call `Step` in every step. Several work together, and their order makes no difference:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BreakGame.cs -->
```csharp
EffectScreen.Use(frame, tv!, danger!);
```

- **The engine always goes from the lens to the screen:** rain drops, frost, fisheye, color fringes, big pixels, night vision, danger at the edges, old film, broken signal and old TV. So a drop of rain is grainy on an old film, and never lies on top of the lines of a TV.
- **What is drawn with `DrawOnScreen` stays easy to read,** such as texts and menus. A look covers it only when its file has `"coversTexts": true`. One look that wants this counts for all of them.
- **Which look fits which style:** the old TV and big pixels are made for pixel art. The film, color fringes, danger, night vision, fisheye and what is on the lens look best in a realistic game. The bad signal and danger also fit a cartoon. In pixel art, choose neither a fisheye nor rain when every pixel should stay whole.
- **Set `IsCalm`** when the player wants calm effects. Then the signal and the fringes are weak, the danger does not beat, and the old film stands still.

**A change of scenes** starts before the game changes anything, because it keeps a picture of what is seen now. The game then goes on at once with the new scene, and only the picture takes its time:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BreakGame.cs -->
```csharp
change!.Start(changer!, lastSize, Draw);
IsInCave = !IsInCave;
```

In each picture, `Draw` shows it over the new scene:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BreakGame.cs -->
```csharp
changer!.Use(frame);
```

- **One `PictureChanger` is enough for a game.** Make it while the game loads, and call its `Step` in every step.
- **`lastSize` is the `ScreenSize` of the last picture.** Keep it in `Draw`.
- **It starts from anything,** also from a menu or in the middle of another change. `Stop` ends it at once, and it always ends exactly on the new picture.
- **To hold the game still meanwhile,** look at `IsOver`. Players wait for a change, so about one second is long enough.
- **Give `point`** to begin at a place, such as at the hero: from (0, 0) at the top left to (1, 1).
- **Its sound** has its name in `SoundName`. The game plays it.

### How often an effect moves

In the pixel art style, effects move 12 times in one second, and in the cartoon style 15 times, as if somebody had drawn each picture. Realistic ones move in every picture. This is only the look of the effect: the game, its figures and its camera always move as smoothly as the screen can show. A game can have a style with a number of its own:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BlastGameTests.cs -->
```csharp
// Pixel art that moves 24 times in one second, and one that moves in every picture.
ArtStyle faster = ArtStyle.PixelArt with { PicturesPerSecond = 24f };
ArtStyle smooth = ArtStyle.PixelArt with { PicturesPerSecond = null };
```

Give it to `Effect.Load` for every effect. A game that changes more of a style can keep it in a data file, read with `ArtStyle.Format`. In SFXEDTR, **Redraw** beside **Style** shows an effect with another number.

### A picture that the game draws itself

`DrawnPicture` is a texture that is filled like the window: with a camera, sprites, 3D shapes and light of its own. Use it for a small map, a mirror or a preview. Make it in `Load`, call its `Draw` with a method that fills it, and give its `Texture` to a `SpriteSheet`. It keeps what was drawn last. Every pixel is solid, but with `isSeeThrough` only what you draw is there, so it can be one card that fades or burns. `editors/SFXEDTR/src/Library/CardPictures.cs` draws the cards of the library in this way.

### A picture that lives

A painted picture on a card, behind a title or of somebody who speaks looks better when it moves a little. `LivingPictures` moves it: the view goes slowly over it, water ripples, a light breathes, bubbles or sparks drift by, eyes glow, and a shine sweeps over. What moves is in a data file. Call `Step` once per update on the shared `LivingPictures`, even if several cards show the same painting. Use `Create` for each place you draw it. This game shows one picture twice:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LivingPictureGame.cs -->
```csharp
protected override void Load(GameDevices devices)
{
    pictures = new TextureCache(devices.Graphics, start.Data);
    living = LivingPictures.Load(start.Data, "living-pictures.json");
}

protected override void Update(StepTime time, InputState input)
{
    pictures!.Update();
    living!.IsCalm = IsCalm;
    living.Step(stepSeconds);
}
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/LivingPictureGame.cs -->
```csharp
private void DrawPicture(Frame frame, string name, Vector3 place)
{
    // It is null for the moment until the picture is there.
    if (pictures!.Find("cave.jpg") is Texture texture)
    {
        frame.Draw(living!.Create(name, texture, PictureSize, look: "sea", shine: "golden") with { Position = place });
    }
}
```

The file has looks and shines with names of your own, and the places of the eyes:

<!-- from tests/Shvlchck.Samples.Tests/Guide/living-pictures/living-pictures.json -->
```json
"sea": {
  "view": { "leastZoom": 1.03, "greatestZoom": 1.11, "speed": 1 },
  "ripple": { "form": "water", "strength": 0.006, "waves": 1.6, "speed": 0.3 },
  "glow": { "color": "#3cc8ff", "least": 0.02, "most": 0.26, "seconds": 4.6, "reach": 0.6 },
  "bits": { "form": "bubble", "way": "up", "color": "#f0fcff", "edgeColor": "#9fe6ff", "count": 10, "size": 0.016, "speed": 0.09, "strength": 0.75 },
  "eyeColor": "#7ce4ff"
}
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/living-pictures/living-pictures.json -->
```json
"cave": [{ "x": 0.363, "y": 0.646, "size": 0.03 }, { "x": 0.418, "y": 0.646, "size": 0.03 }]
```

- **The name** finds the eyes of a picture, and decides where its movements begin. So two pictures with the same look are never in step.
- **Every part can be left out.** `ripple` has the forms `water`, `heat` and `sway`, and `bits` has `spark`, `bubble`, `leaf` and `wisp`, which go `up`, `down`, `aside` or `inward`.
- **The view never shows anything beside the picture,** but it hides a little at the edges. With `greatestZoom` 1.11, the middle 80 % is always seen, and with 1.2 the middle 67 %.
- **Eyes** are at most 4 for each picture. `x` and `y` go from 0 to 1, from the top left corner.
- **Connect `IsCalm`** to [the setting](#a-page-for-settings) of the player. Then only the light breathes.
- **It works in the world and on the screen,** also turned, with a `Tint`, and in [bright light](#light-that-is-brighter-than-white). Like a sprite, it has a `Layer`. A mistake in the file is `SHV2008`.
- **32 of them, each 300 pixels wide,** took about 1.5 ms on a fast graphics card.
- **For one painting that fills the window,** with depth, fog and things between its parts, use a [`PaintedView`](#a-title-with-a-painting-that-lives).

### Metal, stone, gems and signs

A flat rectangle with a color looks like paper. A `Relief` is a rectangle with an edge that catches the light: a frame of metal, a stone with glowing cracks, a cut gem, a sheet of parchment. It needs no picture, stays sharp at every size, and works in the world and in perspective:

- **`new Relief(look, size)`** has a place, a turn and colors of its own. `frame.Draw` draws it, and `LightPlace` is where the light is. When the light or the relief moves, the bright places move too. Without a light place, the light comes from above on the left.
- **The `ReliefLook`** has a shape (`box`, `cutBox`, `oval`, `hexagon`, `diamond`, `shield`, `banner` or `sign`), a material (`metal`, `stone`, `gem`, `paper`, `glass`, `wood`, `light` or `shadow`), and a pattern that is cut into it. It can be a part of your own data file. With a `border` it is a frame with a hole. `foil` shimmers in all colors when it is tilted.
- **Signs of your own** are outlines in a file, which a `SignSheet` loads. An outline is written like a path in an SVG file, on a square of 100 by 100, with the capital letters M, L, H, V, Q, C and Z. `signs.CreateSprite(name, size)` is a flat sign, and a `Relief` with the shape `sign` a raised one. A wrong name is `SHV2009`.
- **On the screen,** `frame.DrawOnScreen` draws a relief too, with its place in pixels from the upper left corner. A `RaisedPart` is a look with its colors for a data file, and `CreateRelief` makes a relief of any size from it.
- **Large words** such as the name of a game come from `RaisedLetters`, whose letters are outlines in a file. The light or shadow of a sign reaches at most an eighth of its size beyond it.
- **`Font.LoadSharp`** reads the same fonts as `Font.Load`, for letters that are drawn very large or change their size. `Text.Outline` puts a line around them, and `Text.Turn` lays a text on something in the world that is turned.
- **`frame.BeginTogether(place)`** and `EndTogether()` keep things in the order in which they are drawn, such as the parts of a card that all lie in one plane. Without it, see-through things are sorted by how far away they are, and parts of two cards get mixed.

[The face of a card](#draw-the-face-of-a-card) uses all of it.

### Many large pictures

A game with hundreds of pictures cannot load all of them at the start. `TextureCache`, as in the example above, loads a picture when it is drawn first, without stopping the game, and lets go of those that nobody has drawn for the longest time.

- **Call `Find` in every frame,** and `Update` once in each step, also while the game is paused. Never free its textures or keep them.
- **Until a picture is there, `Find` gives null.** Draw something plain in its place. `IsLoading` says whether something is on its way.
- **Tests and `run` wait for each picture,** so their screenshots are always complete.
- **`TextureCacheSettings`** has the limit for memory, 256 MB when you say nothing. A picture of 1024 by 768 pixels takes about 4 MB with its smaller copies. What is on the screen at once must fit.
- **Save painted pictures as JPG.** One of 1024 by 768 pixels has about 180 KB, and nearly 2 MB as a PNG.

### Smooth edges

The slanted edges of 3D shapes have small steps. Add `"smoothEdges": true` to `data/game.json` to smooth them, in the window and in screenshots. The graphics card then works harder. Without the value it is off, which suits 2D games.

It changes nothing about texts, menus, the outlines inside the pictures of sprites, or shadows. In [bright light](#light-that-is-brighter-than-white), small steps stay beside something very bright. A graphics card that cannot do it gives a warning, and the game goes on without it.

### Pixel art

Without help, enlarged pixel art shimmers when the camera moves, and thin lines show between tiles. `pixelArt` in `data/game.json` prevents both. `pixelsPerUnit` says how many pixels of your pictures make one unit of the world:

<!-- from tests/Shvlchck.Samples.Tests/Guide/pixel-art-game/game.json -->
```json
"stepsPerSecond": 60,
"pixelArt": { "pixelsPerUnit": 16 }
```

The pictures need `TextureFilter.Pixelated`, and the same number as `pixelsPerUnit`. The usual filter would blur them:

<!-- from tests/Shvlchck.Samples.Tests/Guide/PixelArtGame.cs -->
```csharp
tiles = new SpriteSheet(devices.Graphics.CreateTexture(PaintTile(), TextureFilter.Pixelated), TilePixels);
```

Then draw as in any other game. The camera wishes for 20 by 11.25 tiles here, which are 320 by 180 pixels of the art:

<!-- from tests/Shvlchck.Samples.Tests/Guide/PixelArtGame.cs -->
```csharp
// 20 by 11.25 tiles of 16 pixels are 320 by 180 pixels of the art.
private readonly Camera camera = new() { ViewHeight = 11.25f, MinimumViewWidth = 20f };
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/PixelArtGame.cs -->
```csharp
protected override void Draw(Frame frame)
{
    camera.Target = new Vector3(float.Lerp(previousX, x, frame.Blend), 0f, 0f);
    frame.UseCamera(camera);
    frame.Clear(new Color(0.2f, 0.25f, 0.35f));

    // Only the tiles in view, and one more on each side.
    float halfWidth = (camera.GetViewSize(frame.ScreenSize).X / 2f) + 1f;
    int first = (int)MathF.Floor(camera.Target.X - halfWidth);
    int last = (int)MathF.Ceiling(camera.Target.X + halfWidth);

    for (int column = first; column <= last; column++)
    {
        for (int row = -4; row < 0; row++)
        {
            frame.Draw(new Sprite(tiles!) { Position = new Vector3(column + 0.5f, row + 0.5f, 0f) });
        }
    }

    // Texts on the screen are not pixel art. They stay sharp in every window.
    float lineHeight = frame.ScreenSize.Height * 0.06f;
    frame.DrawOnScreen(new Text(font!, $"X {x:0.0}")
    {
        LineHeight = lineHeight,
        Position = new Vector3(lineHeight, lineHeight, 0f),
    });
}
```

- **Every pixel of the art becomes 1, 2, 3 or more whole pixels of the window.** The engine chooses the number that fits `ViewHeight` and `MinimumViewWidth` best. So the camera shows more of the world than you wished in most windows, and up to a tenth less in some. A window with fewer pixels than the wished view shows less, because the art cannot get smaller than its own size.
- **There are no bars at the sides.** A window of another shape shows more of the world. Draw something there, and ask `camera.GetViewSize(frame.ScreenSize)` how much is visible.
- **Do not round positions yourself.** The engine puts the view and the sprites on whole pixels of the window, and movement stays smooth. `ScreenToWorld` and `WorldToScreen` fit what the player sees.
- **Put things that move together with the camera at the same blend.** Use `frame.Blend` for both, or a character trembles while the camera follows it.
- Texts, menus and everything else from `DrawOnScreen` keep the window's own size and stay sharp.
- Sprites with a `Rotation`, or with a `Size` that is no whole multiple of their pixels, are drawn too, but their pixels are not all alike. Pixel art needs the flat camera without a `Rotation`.

For levels that are larger than the window, see [2D levels](#2d-levels).

### Pictures from the library

The library has [187 pictures](Pictures.md). [The command `pictures`](Command-Line.md#pictures) lists 181 houses, fences, people, plants, things and grounds. The [six reserved pictures](Pictures.md#reserved-our-main-characters) have a list of their own. To copy a fence into your game's `src/data/pictures` folder, run this in the engine's folder.

```sh
dotnet run --project tools/Shvlchck.Cli -- pictures wooden-fence games/StarCatch
```

Then it says what the game has now and how to show it. That depends on what is beside the picture:

| Beside the picture | For | How to show it |
|---|---|---|
| A file with its pieces | Houses, plants, fences, things and grounds of maps | By its name in `ground.json`, as below |
| The same, for no map | `cartoon-chest`, `cartoon-round-signs` | `PicturePieces`, as below |
| A file with its movements | People and animals in pixel art, things that move, and `cartoon-bee` | [An animation](#an-animation), or `MapPeople` on a map, as below |
| A file with its joints, and `movements.json` | Cartoon people and animals in 3D | [Somebody with joints](#somebody-with-joints) |
| Nothing | Cartoon things and plants | [A sprite](#draw), which can also [stand in a 3D world](#sprites-that-stand-in-a-3d-world) |
| Nothing | `far-hills` and `near-hills` | `FarPicture.LoadAll` of `Shvlchck.MapViews`, behind a level |
| Nothing | Cartoon grounds and walls | The pictures of [a room from a map](#a-room-from-a-map) |

**A map needs only names.** This is the whole `ground.json` of a farm with a house, a tree and a fence:

<!-- from tests/Shvlchck.Samples.Tests/Guide/farm-game/ground.json -->
```json
"pixelsPerTile": 32,
"groundPieces": "pictures/village-ground/village-ground.json",
"pieces": {
  "house": { "file": "pictures/red-house/red-house.json" },
  "fence": { "file": "pictures/wooden-fence/wooden-fence.json", "joins": ["gate"] },
  "gate": { "file": "pictures/wooden-fence/wooden-fence.json", "piece": "gate-shut", "fromSide": "gate-side-shut" },
  "tree": { "file": "pictures/apple-tree/apple-tree.json" }
}
```

Each name in `pieces` is a mark in the legend of [the map](#a-level-from-text):

<!-- from tests/Shvlchck.Samples.Tests/Guide/farm-game/farm.json -->
```json
"p": { "shape": "empty", "mark": "path" },
"H": { "shape": "solid", "mark": "house" },
"h": { "shape": "solid", "mark": "covered" },
"f": { "shape": "solid", "mark": "fence" },
"g": { "shape": "solid", "mark": "gate" },
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/farm-game/farm.json -->
```json
"...hhhhh..ffffffff..",
"...hhhhh..f......f..",
"...Hhhhh..f.t..t.f..",
".....p....f......f..",
".....pppppg...c..f..",
".....p....f......f..",
".....p....fffgffff..",
```

- **`groundPieces`** brings the ground and the walls. Its other grounds are marks with their own names, such as `path` and `water`. A solid tile without a mark is a wall.
- **A fence joins by itself** when it has `joins`. The list names the other marks that it connects to, such as a gate, and can be empty. `fromSide` is the gate in a fence that goes up and down.
- **A fence that somebody builds** while the game runs needs `ground.SetMark(column, row, "fence")`, or `null` to take it away. The pieces beside it change by themselves. Also call `SetShape` of the map, so that nobody walks through it.
- **Something larger than a tile,** such as a house of 5 x 3 tiles, has its mark on the lower left one. The others are solid, with any mark that `ground.json` does not have. Without a mark they would be walls.
- **`piece`** chooses one of several pieces, such as `shut` or `open`. The command lists them after copying. Draw what changes while the game runs with `DrawThing`.
- **All pictures of a map have the same `pixelsPerTile`.** In the library it is 32 for pixel art, and 96 for [cartoons](#cartoons-on-a-map). Things that your game draws itself go into [`things`](#draw-a-map-seen-from-above), beside `pieces`.

Load and draw it like any [map seen from above](#draw-a-map-seen-from-above). The child comes from the library too, and `people` in the data names its file:

<!-- from tests/Shvlchck.Samples.Tests/Guide/farm-game/farm.json -->
```json
"child": { "animations": ["pictures/child/child.json"], "shadowTilesWide": 0.6, "shadowTilesDown": 0.1 }
```

<!-- from games/Blank/src/Blank.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.MapViews/Shvlchck.MapViews.csproj" />
<ProjectReference Include="../../../src/Shvlchck.TileMaps/Shvlchck.TileMaps.csproj" />
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/FarmGame.cs -->
```csharp
map = TileMap.Load(start.Data, "farm.json", farm.Map);
ground = MapGround.Load(start.Data, "ground.json", map, devices.Graphics);

MapPerson[] who = [.. map.Marks.Where(mark => farm.People.ContainsKey(mark.Name)).Select(mark => new MapPerson(mark.Name, mark))];
people = new MapPeople(start.Data, who, farm.People, "farm.json", devices.Graphics, stepsPerSecond, feetAboveTile: 0.25f);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/FarmGame.cs -->
```csharp
order.Clear();
ground!.Draw(frame, TilesInView.Find(view, frame.ScreenSize), order);
people!.AddTo(order);
order.Sort();

for (int index = 0; index < order.Count; index++)
{
    if (!ground.DrawStanding(frame, order[index]))
    {
        people.Draw(frame, order[index].Number, frame.Blend);
    }
}
```

**A map from the side** works the same way with `SideGround`. The mark of a tree or a bush is on the empty tile above the ground, and that of a vine on the empty tile below the ground from which it hangs:

<!-- from tests/Shvlchck.Samples.Tests/Guide/picture-kinds/side.json -->
```json
"groundPieces": "pictures/side-ground/side-ground.json",
"pieces": {
  "tree": { "file": "pictures/side-tree/side-tree.json" },
  "vine": { "file": "pictures/side-vine/side-vine.json" }
}
```

**Without a map,** `PicturePieces` gives each piece by its name, here for a cartoon chest in a 3D world:

<!-- from tests/Shvlchck.Samples.Tests/Guide/PictureKindsGame.cs -->
```csharp
chest = PicturePieces.Load(start.Data, "pictures/cartoon-chest/cartoon-chest.json", devices.Graphics, TextureFilter.Smooth);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/PictureKindsGame.cs -->
```csharp
frame.Draw(Sprite.CreateStanding(chest!.Sheet, chestPlace, height: 1f, view, frame.ScreenSize, chest.GetRegion("open")));
```

- **The copy belongs to your game.** You can change it, and the library stays as it is. Copying the picture again never replaces a changed file, unless `--replace` is at the end.
- **Pictures in two styles do not fit into one game.** Take either pixel art or cartoons.
- **A cartoon with movements,** such as `cartoon-bee`, is an animation like those in pixel art. Give `AnimationPicture` the value `TextureFilter.Smooth` after the graphics device, or its lines become jagged. The bee beats its wings and hovers in its movement `fly`, a little above the place where you draw it, and looks to the right.
- Water from the library does not move yet. `MapGround` shows its first picture.

#### Cartoons on a map

They need two values at the top of `ground.json`: `"pixelsPerTile": 96, "isSmooth": true`. Everything else stays the same.

- **Use only pictures whose card says "cartoon, from above",** and `cartoon-village-ground` as `groundPieces`. Pixel art has other tiles, so it cannot be on the same map.
- **`isSmooth` is for all pictures of the map.** Leave it out for pixel art, which would become blurred.
- **A gateway** is the piece `gate-open` or `gate-shut` of `cartoon-high-wall`, like the gate of a fence.
- **The library has no cartoon people for a map yet.** Those of pixel art have the right size, but another style.
- **A ground of your own that is smooth** needs some pixels between patterns that are beside each other, or their edges mix. `gap` in its file says how many. The pictures of the library have it already.

### A picture instead of a block

The places of Common Ground draw everything as blocks. The command `placeholders` lists the lines that do. This is how the blue block of the player becomes somebody from the library who stands and walks. It works the same for everybody on a map seen from above:

1. Choose a person. The list says which movements they have, and `stand` and `walk` must be there. Then copy them into the game:

   ```sh
   dotnet run --project tools/Shvlchck.Cli -- pictures --kind person --style pixel-art
   dotnet run --project tools/Shvlchck.Cli -- pictures smith games/StarCatch
   ```

2. Say in the data file of the place what the player looks like, and add the property to its C# type:

<!-- from games/Blank/src/data/play/village.json -->
```json
"playerLook": { "animations": ["pictures/smith/smith.json"], "shadowTilesWide": 0.9, "shadowTilesDown": 0.05 },
```

<!-- from games/Blank/src/Play/VillageFile.cs -->
```csharp
[DataValue("What the player looks like. The pictures need the movements 'stand' and 'walk'.")]
public required MapFigureLook PlayerLook { get; init; }
```

3. Load the pictures where the place loads everything else. `WalkingPicture` is in `Shvlchck.MapViews`. Free it in `Dispose`, and add `IDisposable` to the place if it does not have that yet:

<!-- from games/Blank/src/Play/Village.cs -->
```csharp
playerPicture = new WalkingPicture(tools.Data, file.PlayerLook, tools.Graphics, tools.StepsPerSecond);
```

4. Tell it in each step where the player looks and how far they went:

<!-- from games/Blank/src/Play/Village.cs -->
```csharp
playerPicture.Step(Player.Facing.GetDirection(), Vector2.Distance(Player.PreviousFeet, Player.Feet));
```

5. Replace the line that draws the block, such as `blocks.DrawBlock(frame, feet, ...)`:

<!-- from games/Blank/src/Play/Village.cs -->
```csharp
playerPicture.Draw(frame, feet, blend);
```

The data file has a new value now, so run the tests. One of them says which command saves the schema again.

**In a fight,** `FightPainter` draws everybody. Give it a method for those who have a picture. Whoever it returns false for stays a block:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SmithFightGame.cs -->
```csharp
painter = new FightPainter(blocks, shotLineTiles: 0.8f) { DrawPicture = DrawPlayer };
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/SmithFightGame.cs -->
```csharp
private bool DrawPlayer(Frame frame, Fighter fighter, float blend)
{
    if (fighter != player || fighter.IsBeaten)
    {
        return false;
    }

    playerPicture!.Draw(frame, Vector2.Lerp(fighter.PreviousFeet, fighter.Feet, blend), blend);
    return true;
}
```

A fighter looks along `Aim`, so the step is `playerPicture.Step(player.Aim, Vector2.Distance(player.PreviousFeet, player.Feet))`. When everybody has pictures, with swings and hits, [the parts for fights](#draw-heroes-enemies-and-hearts) take the place of `FightPainter`.

**For the rest of a place:**

| The stand-in | What takes its place |
|---|---|
| `DrawMap` | `MapGround`, as in [the map with names](#pictures-from-the-library) |
| `DrawThing`, for a chest or a door | `PicturePieces`, or `DrawThing` of `MapGround` with the pieces `shut` and `open` |
| `PlainCards` | [The cards](#show-the-cards) with pictures of your own |
| Blocks in a room in 3D | [Somebody with joints](#somebody-with-joints), and the pictures in `placeholder_rooms.json` for walls and ground |
| Blocks in an open world | [A sprite that stands](#sprites-that-stand-in-a-3d-world), or models of your own |
| A file such as `placeholder_sword.wav` | [The command `swap`](Command-Line.md#swap) changes its name everywhere |

### Sprites that stand in a 3D world

A sprite faces the positive Z direction and looks squashed from above. `Facing` changes that. This tree stands upright and turns only around the vertical axis:

<!-- from tests/Shvlchck.Samples.Tests/Guide/ForestGame.cs -->
```csharp
frame.Draw(new Sprite(sprites!)
{
    Region = new PixelRegion(128, 0, 128, 128),
    Position = placeOnGround + new Vector3(0f, TreeHeight / 2f, 0f),
    Size = new Vector2(TreeHeight),
    Facing = SpriteFacing.Upright,
});
```

| `Facing` | For | Shadow |
|---|---|---|
| `Front`, the default | 2D games, and pictures on a wall that faces the viewer | None |
| `Upright` | Trees, people and signs that stand on the ground | Yes, except from light straight above |
| `Camera` | Sparks, stars and signs in the air. It always shows its whole picture | None |

`Position` is the middle of the sprite, so lift it by half its height to stand it on the ground.

**When the camera looks down, everything upright looks shorter.** That is right for a wall, but a drawn person looks squashed. `GetUprightStretch` says how much taller the sprite has to be at its place:

<!-- from tests/Shvlchck.Samples.Tests/Guide/StandingPicture.cs -->
```csharp
float height = size.Y * camera.GetUprightStretch(placeOnGround, frame.ScreenSize);
frame.Draw(new Sprite(pictures)
{
    Position = placeOnGround + new Vector3(0f, height / 2f, 0f),
    Size = new Vector2(size.X, height),
    Facing = SpriteFacing.Upright,
});
```

- Look down by 60 degrees at most. From straight above, nothing helps, and the answer is never more than 4.
- Give the camera a narrow `FieldOfView`, such as 28 degrees. The upper end of a taller sprite is nearer to the camera, and a wide view shows it broader.
- The shadow gets longer by the same share. A light that stands high keeps it short.

**`Sprite.CreateStanding` does all of this in one line,** also the light, for something that lies or stands on the ground of a lit world:

<!-- from tests/Shvlchck.Samples.Tests/Guide/PictureKindsGame.cs -->
```csharp
frame.Draw(Sprite.CreateStanding(tree!, treePlace, height: 2.6f, view, frame.ScreenSize));
```

`SoftSpot` draws a soft dark spot below it. `RobotGame.cs` beside that example has one below its robot.

In a dark world, give it `IsLit = true`, so that the light, its shadows and [lamps](#lamps-in-a-world-with-depth) change it as they change models.

**A person can be made of several sprites,** such as a body and an arm that turns. For whole people who walk and look in all directions, take [somebody with joints](#somebody-with-joints), which does this for you. Give all of them the same `PartOf`, and they count as one thing:

<!-- from tests/Shvlchck.Samples.Tests/Guide/PersonOfParts.cs -->
```csharp
float stretch = camera.GetUprightStretch(placeOnGround, frame.ScreenSize);
SpriteFigure person = new(placeOnGround, Width: 1.5f) { Stretch = stretch };

foreach (PersonPart part in parts)
{
    frame.Draw(new Sprite(pictures)
    {
        Region = part.Picture,
        Position = placeOnGround + new Vector3(part.Middle.X, part.Middle.Y * stretch, 0f),
        Size = part.Size,
        Rotation = part.Turn,
        Facing = SpriteFacing.Upright,
        PartOf = person,
    });
}
```

- The parts cover each other in the order in which you draw them, so draw the farthest one first. Two people who stand close never mix their arms and legs.
- The figure throws one shadow, and no part throws a shadow on another.
- Leave the stretch out of `Size`. With `Stretch`, an arm that is turned keeps its right shape too.
- A `Silhouette`, a `Guise` and a `FigureLook` need the same `PartOf` in their sprites. `FigureLook` takes up to 48 sprites for one figure.
- For an outline around the whole person, draw the outlines of all parts first and the parts after them.

### Free what is no longer needed

Textures and meshes stay on the graphics card until the game ends. A game with many levels can free those of the last one:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LevelBackground.cs -->
```csharp
/// <summary>Call it from Update when a level starts, and not from Draw.</summary>
public void Show(string pictureName)
{
    Picture?.Dispose();
    Picture = graphics.CreateTexture(Image.Load(data, pictureName));
}
```

Drawing something that was freed is an `ObjectDisposedException`, and so is freeing something that is already on the picture. Tests and the `run` command find this too.

## Input

To let the player feel something, see [vibration](#make-the-gamepad-vibrate).

The code asks for actions, never for keys. `data/input.json` connects the two:

<!-- from games/Starter/src/data/input.json -->
```json
{
  "$schema": "../../../../schemas/input.schema.json",
  "formatVersion": 1,
  "actions": {
    "move-left": ["keyLeft", "keyA", "gamepadLeft", "gamepadLeftStickLeft"],
    "move-right": ["keyRight", "keyD", "gamepadRight", "gamepadLeftStickRight"],
    "move-up": ["keyUp", "keyW", "gamepadUp", "gamepadLeftStickUp"],
    "move-down": ["keyDown", "keyS", "gamepadDown", "gamepadLeftStickDown"],
    "pause": ["keyEscape", "keyP", "gamepadStart"],
    "menu-up": ["keyUp", "keyW", "gamepadUp", "gamepadLeftStickUp"],
    "menu-down": ["keyDown", "keyS", "gamepadDown", "gamepadLeftStickDown"],
    "menu-left": ["keyLeft", "keyA", "gamepadLeft", "gamepadLeftStickLeft"],
    "menu-right": ["keyRight", "keyD", "gamepadRight", "gamepadLeftStickRight"],
    "menu-select": ["keyEnter", "keypadEnter", "keySpace", "gamepadSouth", "gamepadStart"],
    "menu-back": ["keyEscape", "keyBackspace", "gamepadEast"],
    "menu-click": ["mouseLeft"]
  }
}
```

The names are your own, apart from `pause` and those that start with `menu-`, which [menus](#menus) need.

- `input.WasPressed("jump")` is true only in the first step of a press of an action named `jump`. Use it for jumping and shooting.
- `input.IsDown("jump")` is true in every step while it is held.
- `input.WasReleased("jump")` is true only in the first step after it. Use it for [putting down what the mouse carries](#carry-something-with-the-mouse).
- `input.GetStrength("move-left")` is from 0 to 1, for movement that a stick can control.
- A stick can be read in two ways. `gamepadLeftStickLeft` and its three neighbors ignore a small movement to the side, which suits menus and games that move along one line. `gamepadLeftStickSteerLeft`, `Right`, `Up` and `Down` keep the exact direction, which suits moving freely in every direction. Use all four of them together, and the plain ones for the `menu-` actions. [Common Ground](../../games/Spaces/src/data/input.json) does both.
- The names of all keys, mouse buttons and gamepad buttons are in `schemas/input.schema.json`. The left mouse button is `mouseLeft`.
- Players can [choose their own keys](#let-players-choose-their-keys) on a page for it. A game made with `new` has that page.
- `input.WheelTurn.Y` says how far the mouse wheel was turned in this step. It is above 0 when it is turned up, away from the player. One notch is 1.
- For a name that the player types, set `devices.Window.Typing` to `TypingMode.Text` and read `input.Keystrokes`. [Text fields](#buttons-sliders-and-text-fields) do all of that for you. In a game that draws its own field, `TextEditor` does the typing: give each keystroke to `Take`, and draw its `Text` and `Cursor`. Call `Start` with the initial text when editing begins. For a selection, use `MarkedStart` and `MarkedLength`. When `Take` returns text in `copied`, put it on the clipboard. Set `HasLines` for a field with several lines.
- To end the game, call `Close()` on `devices.Window`. `IsFullScreen` switches between full screen and a window. A program with several pages can name the open one in the title bar with `TitleBarText`, where null shows the title of the game again.

### Make the gamepad vibrate

`devices.Vibration` of `Load` runs the two motors of a gamepad. Ask in the step in which something happens:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BuzzGame.cs -->
```csharp
loaded!.Vibration.Vibrate(slow: 1f, quick: 0.6f, seconds: 0.12f);
```

- **The slow motor** is felt as a heavy shudder, and **the quick one** as a fine buzz. Both go from 0 to 1. A motor needs about 0.05 seconds to be felt.
- **It ends by itself,** counted in the steps of the game. Several at once do not add up: each motor runs as strongly as the strongest request.
- **Call `Stop` when your game pauses.** The engine cannot know that. It does stop by itself when the window loses the focus or is minimized, and when the game ends.
- **Let the player change it.** Add a line with `"setting": "vibrationStrength"` to a menu and `"vibrationStrength": 100` to `settings.json`, and set `PlayerStrength` to `VibrationShare` of the settings in every step. At 0 it is off. A game without this line has no such setting.
- **Nothing is felt** without a gamepad, in a run without a window or while a recording plays. Your code is the same in all cases. `HeadlessGame` lists what was asked for in `PlayedVibrations`, and `run` writes it into `state.json`.
- **Effects can ask for it** with `vibrateSlow` and `vibrateQuick` in a `feel` part. [`EffectFeel`](#make-a-hit-feel-strong) passes it on.
- A person has to judge how it feels. Say in your report that somebody has to try it. [Controls](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/Controls), a test program in the archive, has a line for each kind.

### Carry something with the mouse

This game has a box on a level table, seen from above at a slant. The player picks it up, carries it and puts it down. Anywhere beside the table, it goes back:

<!-- from tests/Shvlchck.Samples.Tests/Guide/CarryGame.cs -->
```csharp
internal sealed class CarryGame : Game
{
    private const float BoxSize = 1f;
    private const float HalfTable = 4f;

    private readonly Camera camera = new()
    {
        View = CameraView.Perspective,
        Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, float.DegreesToRadians(-60f)),
        ViewHeight = 10f,
    };

    private Mesh? box;
    private Texture? color;
    private Vector3 place;
    private Vector3 oldPlace;
    private bool isCarried;

    protected override void Load(GameDevices devices)
    {
        box = devices.Graphics.CreateMesh(MeshData.CreateBox(new Vector3(BoxSize)));

        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, new Color(1f, 0.8f, 0.35f));
        color = devices.Graphics.CreateTexture(pixel);
    }

    protected override void Update(StepTime time, InputState input)
    {
        Vector3? pointed = input.MousePosition is Vector2 mouse ? camera.ScreenToGround(mouse, input.ScreenSize) : null;

        if (input.WasPressed("menu-click") && pointed is Vector3 start && Vector3.Distance(start, place) < BoxSize)
        {
            isCarried = true;
            oldPlace = place;
        }

        if (!isCarried)
        {
            return;
        }

        place = pointed ?? place;
        bool isOnTable = MathF.Max(MathF.Abs(place.X), MathF.Abs(place.Z)) <= HalfTable;

        // Losing the focus lets go of the button too, so ask for it first.
        if (input.WasFocusLost || (input.WasReleased("menu-click") && !isOnTable))
        {
            place = oldPlace;
            isCarried = false;
        }
        else if (input.WasReleased("menu-click"))
        {
            isCarried = false;
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.Draw(new MeshInstance(box!, color!) { Position = place });
    }

    protected override void ReportState(GameState state)
    {
        state.Add("place", new Vector2(place.X, place.Z));
        state.Add("isCarried", isCarried);
    }
}
```

- `camera.ScreenToGround` finds the point below the mouse on level ground, where Y points up. Its last value is the height of the ground. For something that is carried above the table, use its own height, so that it stays below the mouse. `ScreenToWorld` is for flat games, in which everything has one Z.
- While a mouse button is held, `input.MousePosition` goes on outside the window, with numbers below 0 or beyond `input.ScreenSize`. So something can be let go there, and the game has to say what happens then.
- Pausing the game should bring back what is carried, as losing the focus does. Otherwise it is put down by letting go in the menu.
- The size of the window can change, also between a recording and its playback. Always use `input.MousePosition` together with `input.ScreenSize`, and never compare it with fixed pixels.
- Not everybody can drag. When things go to fixed places, such as squares, use [the finished part](#drag-things-to-places) instead. It also takes clicks, keys and a gamepad.

### Drag things to places

`Shvlchck.Dragging` lets the player move things to places that accept them: cards into holes, things into squares, or pieces on a board. For a bag or a chest, take [the finished page](#the-page-with-the-bag), and for cards also [these parts](#card-games). It needs a line in the `.csproj` file of the game:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Dragging/Shvlchck.Dragging.csproj" />
```

The player can do the same in three ways: hold the button and let go, click the thing and then its place, or use keys or a gamepad. Your game answers four questions with `IDragGame`: what can be picked up, which places there are, what is below the mouse, and whether a place accepts a thing. This is a row of five squares, and only food fits into the last one:

<!-- from tests/Shvlchck.Samples.Tests/Guide/Inventory.cs -->
```csharp
internal sealed class Inventory(Camera camera) : IDragGame<int, int>
{
    public const float SquareSize = 1.6f;

    private const int FoodSquare = 4;

    private readonly List<int> things = [0, 1, 3];

    public Item?[] Items { get; } = [Item.Shovel, Item.Apple, null, Item.Rope, null];

    /// <summary>The squares with something in them.</summary>
    public IReadOnlyList<int> Things => things;

    public IReadOnlyList<int> Places { get; } = [0, 1, 2, 3, 4];

    public static Vector2 GetCenter(int square)
    {
        return new Vector2((square - 2) * 2f, 0f);
    }

    public int? FindPlace(Vector2 mouse, ScreenSize screen)
    {
        if (camera.ScreenToWorld(mouse, screen) is not Vector3 place)
        {
            return null;
        }

        foreach (int square in Places)
        {
            Vector2 way = Vector2.Abs(new Vector2(place.X, place.Y) - GetCenter(square));

            if (MathF.Max(way.X, way.Y) <= SquareSize / 2f)
            {
                return square;
            }
        }

        return null;
    }

    public int? FindThing(Vector2 mouse, ScreenSize screen)
    {
        return FindPlace(mouse, screen) is int square && Items[square] is not null ? square : null;
    }

    public bool CanDrop(int thing, int place)
    {
        return Items[place] is null && (place != FoodSquare || Items[thing] == Item.Apple);
    }

    public void Move(int from, int to)
    {
        (Items[from], Items[to]) = (null, Items[from]);
        things.Remove(from);
        things.Add(to);
        things.Sort();
    }
}
```

The two names in `IDragGame<int, int>` are what you call a thing and a place: a number, an enum or a small struct. A thing is named by its square here, because there could be two apples. This row only shows dragging. A game in which somebody keeps, uses or wears things needs an inventory, which [the engine does not have](Engine-Systems.md#systems-that-are-missing).

The game asks `Step` once in each `Update` and moves something only when the answer is `Dropped`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/InventoryGame.cs -->
```csharp
private readonly DragAndDrop<int, int> drag = new(new DragSettings { ClickDistance = 0.012f });
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/InventoryGame.cs -->
```csharp
// Losing the focus lets go of the button too, so ask for it first. A game with a pause does the same there.
if (input.WasFocusLost)
{
    drag.Interrupt();
    return;
}

DragInput dragInput = new()
{
    MousePosition = input.MousePosition,
    HasMouseMoved = input.HasMouseMoved,
    ScreenSize = input.ScreenSize,
    IsGrabPressed = input.WasPressed("menu-click"),
    IsGrabReleased = input.WasReleased("menu-click"),
    StepsToNext = (input.WasPressed("menu-right") ? 1 : 0) - (input.WasPressed("menu-left") ? 1 : 0),
    IsChoosePressed = input.WasPressed("menu-select"),
    IsBackPressed = input.WasPressed("menu-back"),
};

if (drag.Step(dragInput, inventory) is { End: DragEnd.Dropped, Thing: int from, Place: int to })
{
    inventory.Move(from, to);
}
```

It draws a carried thing below the mouse, or above the square where the keys would put it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/InventoryGame.cs -->
```csharp
/// <summary>A thing is below the mouse, above the square where it would go, or a little higher when the player points at it.</summary>
private Vector2 FindItem(int square)
{
    Vector2 lift = new(0f, 0.3f);

    if (drag.Carried != square)
    {
        return Inventory.GetCenter(square) + (drag.Pointed == square ? lift : Vector2.Zero);
    }

    return drag.FollowsMouse ? mouse : Inventory.GetCenter(drag.IsAccepted ? drag.Place!.Value : square) + lift;
}
```

- `Pointed` is what the player could pick up now, `Carried` is what is carried, and `Place` is where it would go. Show whether `IsAccepted` is true before the player lets go.
- **`DragAndDrop` never moves anything.** Only `Dropped` should change your game. With every other `End`, the thing is still where it was, so the picture lets it go back. A [`SmoothedPose`](#a-value-that-follows-a-goal) makes that soft.
- Call `Interrupt` when the game pauses or loses the focus. Otherwise letting go in a menu would drop the thing.
- `GrabbedAt` is where the mouse was when it picked the thing up, in pixels. The distance from there to the middle of the thing keeps it from jumping to the mouse.
- To stop dragging, such as while the computer plays, make `Things` empty. What is carried then goes back by itself.
- Leave `IsGrabPressed` false while the mouse is over a button of your own.
- In a 3D game, only `FindThing` and `FindPlace` differ. [Card games](#drag-a-card) answers them for cards on a table.

What it cannot do:

- It carries one thing at a time, and always a whole one. Parts of a stack are up to your game.
- With `StepsToNext`, keys go through things and places in one row. For a field of squares, implement `IDragMap` instead of `IDragGame` and set `StepsRight` and `StepsUp`. [Go up, down, left and right](Dragging.md#go-up-down-left-and-right) says how.
- Things go to places from your list. For putting something down anywhere, see [Carry something with the mouse](#carry-something-with-the-mouse).
- It draws nothing and plays no sound. A list does not scroll by itself while something is carried.

### Files that the player drags onto the window

A game reads only its own data and the player's settings and saves. The one exception is a file that the player drags onto the window. `DroppedFiles` has it for one step:

<!-- from tests/Shvlchck.Samples.Tests/Guide/DropGame.cs -->
```csharp
foreach (DroppedFile file in input.DroppedFiles)
{
    try
    {
        devices!.Mixer.PlayMusic(new SongPlayer(Song.Load(file)));
        message = "Playing";
    }
    catch (ShvlchckException)
    {
        message = "This file cannot be played";
    }
}
```

Players drag anything, so always catch `ShvlchckException` and tell them. `Song.Load` takes a project of the Soundtrack Editor with any file name. Its error codes say why one cannot be played, and [Troubleshooting](../TROUBLESHOOTING.md) lists them. For other kinds of files, `file.ReadBytes()` gives the contents, up to 64 MB. `Name` and `Path` can have characters that the font does not have. Replace those before you draw them.

The file is read when you ask, so one that is dragged again is read again. Keep the `DroppedFile` if you want to read it later. A recording holds only the path.

## Menus

The library `Shvlchck.Menus` has menus for the keyboard, the mouse and a gamepad, and settings for the volumes, full screen and the strength of [vibration](#make-the-gamepad-vibrate). A new game already uses it, in `GameFlow.cs` and `data/menus.json`. To change a text, place, size or color of a menu, change `menus.json`. A new line or screen also needs an action or a value in `GameScreen`. For a game without it, add the second of these lines to its `.csproj` file:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Engine/Shvlchck.Engine.csproj" />
<ProjectReference Include="../../../src/Shvlchck.Menus/Shvlchck.Menus.csproj" />
```

A menu needs these actions in `data/input.json`, with exactly these names. A new game has them:

<!-- from tests/Shvlchck.Samples.Tests/Guide/menu-game/input.json -->
```json
    "pause": ["keyEscape", "keyP", "gamepadStart"],
    "menu-up": ["keyUp", "keyW", "gamepadUp", "gamepadLeftStickUp"],
    "menu-down": ["keyDown", "keyS", "gamepadDown", "gamepadLeftStickDown"],
    "menu-left": ["keyLeft", "keyA", "gamepadLeft", "gamepadLeftStickLeft"],
    "menu-right": ["keyRight", "keyD", "gamepadRight", "gamepadLeftStickRight"],
    "menu-select": ["keyEnter", "keypadEnter", "keySpace", "gamepadSouth", "gamepadStart"],
    "menu-back": ["keyEscape", "keyBackspace", "gamepadEast"],
    "menu-click": ["mouseLeft"]
```

What the lines of your menus can do is an enum of your own. The texts, places, sizes and colors are in a data file:

<!-- from tests/Shvlchck.Samples.Tests/Guide/MenusFile.cs -->
```csharp
internal sealed record MenusFile
{
    public static DataFormat<MenusFile> Format { get; } = new(
        "menus", version: 1, "The menus of the game.", MenusFileJson.Default.MenusFile);

    [DataValue("The sizes and colors that all menus share.")]
    public required MenuStyle Style { get; init; }

    [DataValue("The first screen.")]
    public required MenuScreen<MenuAction> Title { get; init; }
}

[JsonConverter(typeof(DataEnumConverter<MenuAction>))]
internal enum MenuAction
{
    Play,
    Quit,
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(MenusFile))]
internal sealed partial class MenusFileJson : JsonSerializerContext;
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/menu-game/menus.json -->
```json
{
  "$schema": "../schemas/menus.schema.json",
  "formatVersion": 1,
  "style": {
    "font": "fonts/plain.json",
    "designWidth": 1280,
    "designHeight": 720,
    "shade": "#10231cc0",
    "heading": { "lineHeight": 110, "color": "#ffffff" },
    "note": { "lineHeight": 36, "color": "#d5e6da" },
    "item": { "lineHeight": 42, "color": "#d5e6da" },
    "selectedColor": "#ffffff",
    "selectedRowColor": "#3f8f6ccc",
    "rowWidth": 680,
    "rowHeight": 56,
    "rowMargin": 24,
    "slider": { "width": 240, "height": 16, "rightSpace": 100, "emptyColor": "#ffffff30", "fullColor": "#ffd257" },
    "volumeStep": 10,
    "on": "On",
    "off": "Off"
  },
  "title": {
    "heading": "My Game",
    "headingTop": 130,
    "noteTop": 250,
    "itemsTop": 300,
    "items": [
      { "text": "Play", "action": "play" },
      { "text": "Music", "setting": "musicVolume" },
      { "text": "Full screen", "setting": "fullScreen" },
      { "text": "Quit", "action": "quit" }
    ]
  }
}
```

A line has either an `action`, which your code does, or a `setting`, which the menu shows, changes and saves by itself. The settings are `musicVolume`, `effectsVolume`, `voicesVolume` and `fullScreen`. `note` is a text below the heading, with its top at `noteTop`. Leave room for it above `itemsTop`. All places are in a screen of `designWidth` by `designHeight`, which fits itself into every window.

The settings of a new player are in `data/settings.json`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/menu-game/settings.json -->
```json
{
  "$schema": "../../../../schemas/settings.schema.json",
  "formatVersion": 1,
  "musicVolume": 50,
  "effectsVolume": 80,
  "isFullScreen": false
}
```

A game with [voices](#speak-with-a-voice) adds `"voicesVolume": 80`, and sets `Mixer.VoicesVolume` to `VoicesLoudness` of the settings. Players who saved their settings before keep them.

This is a whole game with a title screen:

<!-- from tests/Shvlchck.Samples.Tests/Guide/MenuGame.cs -->
```csharp
internal sealed class MenuGame : Game
{
    private readonly GameData data;
    private readonly MenusFile menus;
    private readonly SettingsKeeper settings;
    private GameDevices? devices;
    private MenuPainter? painter;

    // Null while the game is played.
    private Menu<MenuAction>? menu;

    public MenuGame(GameStart start)
    {
        data = start.Data;
        menus = data.Read("menus.json", MenusFile.Format);
        settings = new SettingsKeeper(
            new SafePlayerFiles(start.PlayerFiles), data.Read(PlayerSettings.FileName, PlayerSettings.Format));
        menu = new Menu<MenuAction>(menus.Title, menus.Style, settings);
    }

    protected override void Load(GameDevices devices)
    {
        this.devices = devices;
        painter = new MenuPainter(menus.Style, Font.Load(data, menus.Style.Font, devices.Graphics), devices.Graphics);
        ApplySettings();
    }

    protected override void Update(StepTime time, InputState input)
    {
        MenuInput menuInput = MenuInput.Read(input);

        if (menu is null)
        {
            // Your game goes on here. Without a menu, only pausing counts.
            if (menuInput.IsPausePressed || menuInput.WasFocusLost)
            {
                menu = new Menu<MenuAction>(menus.Title, menus.Style, settings);
            }

            return;
        }

        switch (menu.Step(menuInput).Chosen)
        {
            case MenuAction.Play:
                menu = null;
                break;

            case MenuAction.Quit:
                devices!.Window.Close();
                break;
        }

        ApplySettings();
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.18f, 0.49f, 0.36f));

        if (menu is not null)
        {
            painter!.Draw(frame, menu);
        }
    }

    protected override void ReportState(GameState state)
    {
        menu?.ReportState(state);
        settings.Current.ReportState(state.AddGroup("settings"));
    }

    private void ApplySettings()
    {
        PlayerSettings current = settings.Current;
        devices!.Mixer.MusicVolume = current.MusicLoudness;
        devices.Mixer.EffectsVolume = current.EffectsLoudness;

        if (devices.Window.IsFullScreen != current.IsFullScreen)
        {
            devices.Window.IsFullScreen = current.IsFullScreen;
        }
    }
}
```

- Make a new `Menu` for each screen that opens. It remembers which line is selected.
- Step a menu **or** the game in one `Update`, never both, or the button that chooses "Play" also does something in the game.
- `MenuInput` also has `IsBackPressed`, `IsPausePressed` and `WasFocusLost`. The menu does not use them, because only your game knows where back leads.
- `Step` gives a `MenuResponse`. `HasMoved` and `HasChosen` are for sounds.
- To put a number into the text below the heading, give `painter.Draw` a `note`. `painter.Write` draws more texts, such as high scores.
- To make lines in code, such as one for each level, use `menus.Title with { Items = [...] }`. The `Value` of a line is a second text at its right end.
- In a script, use `press menu-down` and `press menu-select`.

### From one menu to the next

Most games have several menus, and pages that open from them. `MenuFlow` leads through them: it makes the menu of each screen, remembers which line opened a page, and finds a mistake in any menu at the start. A new game already inherits from it, in `GameFlow.cs`. Your enum says which screens there are, and `FindMenu` which menu each one has:

<!-- from games/Starter/src/GameFlow.cs -->
```csharp
    protected override MenuScreen<MenuAction>? FindMenu(GameScreen screen)
    {
        return screen switch
        {
            GameScreen.Title => menus.Title,
            GameScreen.Paused => menus.Paused,
            GameScreen.Result => menus.Result,
            _ => null,
        };
    }
```

- Call `Begin` with the first screen at the end of your constructor.
- `StepMenu` gives the action of the chosen line, and your code does it. `Open` shows another screen.
- `OpenPage` opens a page over a menu or the game, and `GoBack` returns to the same line. `OpenSettings` and `OpenManual` do this for the two pages that the engine knows.
- `MenuSounds`, `RequestedFolder`, `AreLicensesRequested` and `IsQuitRequested` say what your game does after the step. Call `ForgetRequests` at its beginning.

`PlayerPages` reads the settings, the keys that the player chose, and the manual, and makes their pages:

<!-- from games/Starter/src/StarterGame.cs -->
```csharp
        pages = PlayerPages.Load(data, menus, start.PlayerFiles, controls);
        Flow = new GameFlow(menus, rules, pages);
```

Its `Files` are for everything else that your game keeps, and `LoadManualMenu` makes the page with [the manual](#the-manual-inside-the-game). Your file with the menus inherits from `GameMenus`, which has the parts that these pages need.

### A title with a painting that lives

A title can be one painting that fills the window and lives: near things move more than far ones when the view goes on or follows the mouse, clouds drift, water falls, lights breathe, and sparks fly through the air. `PaintedView` in `Shvlchck.PaintedPlaces` does it. The menu before it can have a look of its own, with raised letters, frames and plates:

<!-- from tests/Shvlchck.Samples.Tests/Guide/TitleGame.cs -->
```csharp
protected override void Load(GameDevices devices)
{
    MenusFile menus = data.Read("menus.json", MenusFile.Format);
    view = PaintedView.Load(data, "title-view.json", devices.Graphics, data.ReadGameFile().StepsPerSecond);
    painter = MenuPainter.Load(data, menus.Style, devices.Graphics);
    menu = new Menu<MenuAction>(menus.Title, menus.Style);
}

protected override void Update(StepTime time, InputState input)
{
    view!.IsCalm = IsCalm;
    view.Step(PaintedView.FindLook(input.MousePosition, input.ScreenSize));
    menu!.Step(MenuInput.Read(input));
}

protected override void Draw(Frame frame)
{
    view!.Draw(frame);
    painter!.Draw(frame, menu!);
}
```

**The painting** has a file with the schema `schemas/painted-view.schema.json`. The whole example is in `tests/Shvlchck.Samples.Tests/Guide/painted-title`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/painted-title/title-view.json -->
```json
"painting": "painting.png",
"guide": "painting-guide.png",
"focus": { "left": 0.5, "top": 0.2, "right": 0.95, "bottom": 0.9 },
"motion": { "zoom": 1.12, "way": 0.012, "seconds": 40, "follow": 0.012, "secondsOfFollow": 0.8, "depth": 1 },
```

- **The guide** is a second picture of the same shape, and can be half as large. Red says how near a place is, green how much clouds drift there, and blue where water falls. Flat areas with soft ways between them are enough. Make near things a few pixels larger in it than in the painting, or a thin line of them stays behind when they move.
- **`focus`** is what has to be in sight in a window of every shape. The rest may be cut off.
- **`look`** has clouds, water, up to 4 fogs, 8 lights and 16 parts that float. `things` are pictures that stand in the painting at a depth, can break and come together again, and can open. `air` has sparks or leaves. Leave out what you do not need.
- **Connect `IsCalm`** to [the setting](#a-page-for-settings) of the player. Then the view stands still, and the lights only breathe.
- **Call `Step` also while a page is open,** and `Dispose` when the painting is not needed any more. `FindOnScreen` says where a place of the painting is in the window.
- A mistake in the file is `SHV40002`.

**The look of the menus** is the part `look` of the style, and all pages of `Shvlchck.Menus` follow it. Without it, menus are flat as always:

<!-- from tests/Shvlchck.Samples.Tests/Guide/painted-title/menus.json -->
```json
"selectedRow": [
  { "look": { "shape": "box", "material": "stone", "corner": 12, "bevel": 6, "gloss": 0.2 }, "color": "#3a4a70" },
  { "look": { "shape": "box", "material": "metal", "corner": 12, "border": 3, "bevel": 2, "gloss": 0.7 }, "color": "#d8b070" }
]
```

- **Use `MenuPainter.Load`** and not the constructor, because a look has files of its own.
- **`heading`, `panel`, `row`, `selectedRow`, `mark`, `sliderEmpty` and `sliderFull`** are made of raised parts, which lie on each other from the back to the front. Their looks are those of a [`Relief`](#metal-stone-gems-and-signs), and all lengths are in the unit of the menu. `outline` puts a dark line around all texts.
- **The letters of headings** are outlines in a file with the schema `schemas/raised-letters.schema.json`. A heading with a letter that is not in it is written in the font. `painter.WriteRaised` writes other words with them, such as a second name of the game. Check the letters in that name first. A direct call to `WriteRaised` throws `InvalidOperationException` if even one letter is missing. Only the heading switches to the ordinary font for you.
- **A menu can stand at the side:** give its screen `left` and `rowWidth`. Its own `shade` and `panel` can leave the painting free.

### Lines above and below the game

`ScreenText` writes help and results at the edge of the picture, on a dark panel and as large as the player set the text. The names of keys come from what the player chose:

<!-- from games/Spaces/src/SpacesGame.cs -->
```csharp
words.Draw(frame, words.NameControls(text), isAtTop);
```

Here `words` is the `ScreenText`. In the text, `{swing}` becomes the key or button of the action `swing`. Font, color and size are in `screen-text.json`. `Notice` keeps a message for a while, such as what was found, and adds a second one to it:

<!-- from games/Spaces/src/QuestsAndThings/QuestsKeysAndChests/QuestSpace.cs -->
```csharp
message = new Notice((int)(file.SecondsOfMessage * tools.StepsPerSecond));
```

Call its `Step` in `Update`, and draw `Words` while it is not null.

### Let players choose their keys

`Shvlchck.Menus` has a page on which players see what each action is on the keyboard, the mouse and the gamepad, choose an action, and press the new key or button. `data/input.json` stays what a new player starts with.

Say in a data file which actions can be changed, and what players read. This is the page of a game with two:

<!-- from tests/Shvlchck.Samples.Tests/Guide/keys-game/keys.json -->
```json
  "page": {
    "heading": "Keys and buttons",
    "headingTop": 40,
    "actions": [
      { "action": "jump", "text": "Jump" },
      { "action": "pause", "text": "Keys" }
    ],
    "listTop": 210,
    "visibleLines": 4,
    "rowHeight": 50,
    "rowWidth": 1160,
    "nameWidth": 230,
    "resetWidth": 120,
    "messageTop": 610,
    "warningColor": "#ffb454",
    "texts": {
      "keyboard": "Keyboard",
      "mouse": "Mouse",
      "gamepad": "Gamepad",
      "reset": "Reset",
      "resetAll": "Reset all",
      "back": "Back",
      "press": "Press a key or button for \"{action}\". Escape or waiting {seconds} seconds changes nothing.",
      "usedTwice": "{control} is also used for \"{action}\".",
      "usedElsewhere": "{control} also does something else.",
      "neededInMenus": "{control} is needed in the menus. Press something else."
    }
  }
```

**A game made with `new` has the page already,** under **Settings** on its title screen and in its pause menu. Choose **Keys and buttons** there. It is `keys` in `data/menus.json`. When you add, rename or remove an action in `input.json`, change its `actions` to match, and `helpText` in `data/art/look.json`, which names the keys under the field. An action on the page that `input.json` does not have stops the game at the start with a message.

For another game, the class of the data file has the `MenuStyle` of your other menus, and a `ControlsScreen`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/KeysGame.cs -->
```csharp
internal sealed record KeysFile
{
    public static DataFormat<KeysFile> Format { get; } = new(
        "keys", version: 1, "The page for keys and buttons.", KeysFileJson.Default.KeysFile);

    [DataValue("The sizes and colors that all menus share.")]
    public required MenuStyle Style { get; init; }

    [DataValue("The page for keys and buttons.")]
    public required ControlsScreen Page { get; init; }

    [DataValue("The help line. {jump} becomes the name of the key or button.")]
    public required string Help { get; init; }
}
```

The game makes a `ControlsKeeper` when it starts, and the player's choices count from then on. It makes a new `ControlsMenu` each time the page opens:

<!-- from tests/Shvlchck.Samples.Tests/Guide/KeysGame.cs -->
```csharp
internal sealed class KeysGame : Game
{
    private readonly GameData data;
    private readonly KeysFile keys;
    private readonly ChosenControls controls;
    private readonly ControlsKeeper keeper;
    private MenuPainter? painter;
    private Font? font;

    // Null while the game is played.
    private ControlsMenu? page;

    public KeysGame(GameStart start)
    {
        data = start.Data;
        keys = data.Read("keys.json", KeysFile.Format);
        controls = start.Controls;
        keeper = new ControlsKeeper(new SafePlayerFiles(start.PlayerFiles), controls, keys.Page);
    }

    public int Jumps { get; private set; }

    protected override void Load(GameDevices devices)
    {
        font = Font.Load(data, keys.Style.Font, devices.Graphics);
        painter = new MenuPainter(keys.Style, font, devices.Graphics);
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (page is not null)
        {
            page = page.Step(time, input).IsLeaving ? null : page;
        }
        else if (input.WasPressed("pause"))
        {
            page = new ControlsMenu(keeper, keys.Style);
        }
        else if (input.WasPressed("jump"))
        {
            Jumps++;
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.18f, 0.49f, 0.36f));

        if (page is not null)
        {
            painter!.Draw(frame, page);
            return;
        }

        string help = keys.Help.Replace("{jump}", controls.GetName("jump", font!.CanDraw), StringComparison.Ordinal);
        painter!.Write(frame, help, keys.Style.Note, keys.Style.DesignWidth / 2f, 60f);
    }
```

- The new key takes the place of all that did the action on the same device. The other devices stay as they are.
- **Name keys in help lines with `start.Controls.GetName("jump", font.CanDraw)`,** and ask again in every picture. It gives the key that is chosen now, or the button while the player uses a gamepad. Use it only for what is drawn, never for the rules, because a recording does not know it.
- The page says when a key does two things. Players may keep that.
- Nobody can lock themselves out. The `menu-` actions cannot be on the page, and `pause` cannot get a key that menus need. Escape and waiting 8 seconds change nothing.
- Step the page **or** the game in one `Update`, never both.
- The choices are in `controls.json` among [the player's files](#what-is-kept-for-the-player). It has only what differs from `input.json`, so you can still change everything else in a new version. An action or key that the game no longer has is left out, and a damaged file counts as none.
- [Text fields](#buttons-sliders-and-text-fields) and shortcuts are typed and are no actions, so a chosen key changes nothing about them.
- Recordings hold actions and not keys, so they play the same whatever a player chose.
- In a script, `press control keyJ` presses a key while the page waits for one. The names are those of `input.json`. Everywhere else, use `press` and the name of the action:

<!-- from tests/Shvlchck.Samples.Tests/Guide/KeysGameTests.cs -->
```csharp
            game.Play(
                """
                press pause            # opens the page, where "Jump" is selected
                press menu-select      # now the page waits for a key
                press control keyJ
                wait 1 step
                """);
```

### A page for settings

A new game has a page for settings: `data/settings-page.json` says what is on it, and `GameFlow.cs` opens it. The page changes and saves everything by itself, and your game applies the settings in every step, so that each change is seen and heard at once. Leave out every line that your game does not need. These lines are known to the engine, as the `setting` of a line:

| `setting` | What the player changes | What your game does with it |
|---|---|---|
| `mainVolume` | The volume of everything | `Mixer.MainVolume = current.MainLoudness` |
| `effectsVolume`, `musicVolume`, `voicesVolume` | The volumes of effects, music and voices | `Mixer.EffectsVolume = current.EffectsLoudness`, and the same for the others |
| `silentInBackground` | Whether nothing is heard while the player uses another program | `Window.IsSilentInBackground = current.IsSilentInBackground == true` |
| `voices` | Whether people say words, murmur or are silent. It has `choices` | `speech.Mode = current.VoicesOrFirst`. See [voices](#speak-with-a-voice) |
| `fullScreen` | Whether the game covers the screen | `Window.IsFullScreen = current.IsFullScreen`, only when it changes |
| `calm` | Whether nothing shakes, flashes or flickers | Ask `current.IsCalm == true` wherever something does |
| `textSize` | How large texts are. It has `choices` | `menus.Style.WithTextSize(current.TextSize)` for each new menu, and `current.TextScale` times the line height of other texts |
| `textSpeed` | How fast the words of a story appear. It has `choices` | `typing.At(current.TextSpeed)` for the `typing` of a [conversation](#talk-to-people) |
| `keys` | [Keys and buttons](#let-players-choose-their-keys). That page opens inside this one | Nothing |
| `vibration` | How strongly a gamepad vibrates | `Vibration.PlayerStrength = current.VibrationShare` |
| `saveFolder` | Nothing: it shows the folder with the player's files | `Window.ShowFolder(folder)` with `FolderToShow` of the response |
| `portable` | Whether [the player's files are beside the game](#files-beside-the-game) | `"canBePortable": true` in `game.json` |
| `originalSettings` | Everything on the page is as for a new player, after a question | Nothing |

A line that only your game has gets a `name` instead of a `setting`, and `choices`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/settings-game/settings-page.json -->
```json
        {
          "text": "Difficulty",
          "name": "difficulty",
          "choices": [
            { "id": "easy", "text": "Easy" },
            { "id": "normal", "text": "Normal" },
            { "id": "hard", "text": "Hard" }
          ],
          "note": "How fast the wall gets lower. It counts at once."
        },
```

`data/settings.json` says what a new player has, also for such a line. Its other new values are optional, so the settings of a player who has an older version of your game stay good:

<!-- from tests/Shvlchck.Samples.Tests/Guide/settings-game/settings.json -->
```json
{
  "$schema": "../../../../schemas/settings.schema.json",
  "formatVersion": 1,
  "mainVolume": 100,
  "musicVolume": 60,
  "effectsVolume": 80,
  "isSilentInBackground": false,
  "isFullScreen": false,
  "isCalm": false,
  "textSize": "normal",
  "textSpeed": "normal",
  "vibrationStrength": 100,
  "choices": { "difficulty": "normal" }
}
```

This is a whole game with a page that has nearly every line. It takes the sizes, the colors and the page for keys from the `keys.json` of [the example before](#let-players-choose-their-keys):

<!-- from tests/Shvlchck.Samples.Tests/Guide/SettingsGame.cs -->
```csharp
/// <summary>A wall gets lower while the player waits, as fast as the difficulty says, and the picture shakes. The rest is settings.</summary>
internal sealed class SettingsGame : Game
{
    /// <summary>The plain square in the picture of a new game.</summary>
    private static readonly PixelRegion WallPart = new(X: 132, Y: 4, Width: 120, Height: 120);

    private readonly GameData data;
    private readonly PlayerFiles playerFiles;
    private readonly KeysFile menus;
    private readonly SettingsScreen screen;
    private readonly SettingsKeeper settings;
    private readonly ControlsKeeper keys;
    private readonly ViewShake shake = new();
    private GameDevices? devices;
    private MenuPainter? painter;
    private SpriteSheet? parts;

    // Null while the game is played.
    private SettingsMenu? page;

    public SettingsGame(GameStart start)
    {
        data = start.Data;
        playerFiles = start.PlayerFiles;
        menus = data.Read("keys.json", KeysFile.Format);
        screen = data.Read(SettingsScreen.FileName, SettingsScreen.Format);

        SafePlayerFiles files = new(playerFiles);
        settings = new SettingsKeeper(files, data.Read(PlayerSettings.FileName, PlayerSettings.Format), screen);
        keys = new ControlsKeeper(files, start.Controls, menus.Page);
    }

    /// <summary>How high the wall still is.</summary>
    public float WallHeight { get; private set; } = 100f;

    protected override void Load(GameDevices gameDevices)
    {
        devices = gameDevices;
        parts = new SpriteSheet(devices.Graphics.CreateTexture(Image.Load(data, "art/parts.png")), pixelsPerUnit: 1f);
        painter = new MenuPainter(menus.Style, Font.Load(data, menus.Style.Font, devices.Graphics), devices.Graphics);
        ApplySettings();
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (page is not null)
        {
            SettingsMenuResponse response = page.Step(time, input);

            if (response.FolderToShow is string folder)
            {
                devices!.Window.ShowFolder(folder);
            }

            page = response.IsLeaving ? null : page;
        }
        else if (input.WasPressed("pause"))
        {
            page = new SettingsMenu(settings, screen, menus.Style, playerFiles, keys);
        }
        else
        {
            WallHeight -= GetWallSpeed() * time.StepSeconds;
            shake.Begin(strength: settings.Current.IsCalm == true ? 0f : 0.05f, seconds: 0.1f);
        }

        shake.Step(time.StepSeconds);
        ApplySettings();
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.18f, 0.49f, 0.36f));
        frame.ShakeView(shake.GetOffset(frame.Blend));

        if (page is not null)
        {
            painter!.Draw(frame, page);
            return;
        }

        frame.Draw(new Sprite(parts!) { Region = WallPart, Size = new Vector2(3f, WallHeight * 0.05f), Tint = Color.White });
        TextStyle look = menus.Style.Note.WithTextSize(settings.Current.TextSize);
        painter!.Write(frame, $"The wall is {WallHeight:0} high", look, menus.Style.DesignWidth / 2f, 60f);
    }

    protected override void ReportState(GameState state)
    {
        state.Add("wallHeight", WallHeight);
        page?.ReportState(state);
        settings.Current.ReportState(state.AddGroup("settings"));
    }

    /// <summary>The line that only this game has. Its names are those in settings-page.json.</summary>
    private float GetWallSpeed()
    {
        return settings.GetChoice("difficulty") switch
        {
            "easy" => 1f,
            "hard" => 4f,
            _ => 2f,
        };
    }

    /// <summary>Called in every step, so that each change is seen and heard at once.</summary>
    private void ApplySettings()
    {
        PlayerSettings current = settings.Current;
        devices!.Mixer.MainVolume = current.MainLoudness;
        devices.Mixer.MusicVolume = current.MusicLoudness;
        devices.Mixer.EffectsVolume = current.EffectsLoudness;
        devices.Window.IsSilentInBackground = current.IsSilentInBackground == true;
        devices.Vibration.PlayerStrength = current.VibrationShare;

        if (devices.Window.IsFullScreen != current.IsFullScreen)
        {
            devices.Window.IsFullScreen = current.IsFullScreen;
        }
    }
}
```

- Step the page **or** the game in one `Update`, never both.
- Give the `SettingsKeeper` the page too. A choice that a later version of your game no longer has then becomes that of a new player.
- The `MenuStyle` for the page is the one for normal texts. The page makes it larger itself, also while it is open. When texts are larger, fewer lines fit, and the list scrolls.
- The `note` of a line shows while it is selected. A line that cannot be used now is in `unavailableColor`, and the page says why.
- **check** finds a line that the game cannot have, such as one for voices in a game without them, a choice that does not exist, or a line without a value in `settings.json`.
- In a script, use `press menu-down`, `press menu-right` and `press menu-select`. The state report has `selectedMenuItem` with the `setting` or `name` of the line, `question` and `message`. In a test, `SettingsMenu.Select("textSize")` goes to a line. Without a window no folder opens: `OpenedFolders` of the `HeadlessGame` lists what would have.
- There are no lines for the quality of the picture, the size of the window, a choice of screen or languages.

### The manual inside the game

A new game has a line **How to play** on its title screen and in its pause menu. It shows `docs/man/README.md`, the same file that GitHub shows and that becomes `docs/manual.html` in the download. You write it once, and an export puts it into the program. This is in `Shvlchck.Menus`, and the library `Shvlchck.Manuals` reads the text.

- Each main heading, a line with `##`, begins a page. What stands before the first one is the first page. Smaller headings stay inside their page, and a long page scrolls.
- When the manual has more `.md` files, their headings become pages too, in the order in which `README.md` leads to them.
- The page works with the keyboard, the mouse and its wheel, and a gamepad. It uses the actions of the menus: up and down go through the text and its links, left and right turn the pages, `menu-select` follows a link and `menu-back` goes back.
- The player's own keys and buttons are a table at the top of the page **Controls**. They come from [the page for keys](#let-players-choose-their-keys), so the text may name the keys that a new player has.
- [What a manual should have](New-Game-Prompt.md#a-manual-that-is-good-to-read-on-a-screen) to be good to read on a screen is on another page.

A game needs three things. `game.json` says that the manual belongs into the program:

<!-- from games/Starter/src/data/game.json -->
```json
  "showsManual": true
```

`data/manual-page.json` says where the page is and how it looks. Copy it from `games/Starter/src/data`. `"keysHeading"` names the heading that gets the table with the keys, when yours is not **Controls**. These are its places and colors:

<!-- from tests/Shvlchck.Samples.Tests/Guide/manual-game/manual-page.json -->
```json
  "heading": "How to play",
  "font": "fonts/plain.json",
  "left": 140,
  "top": 40,
  "width": 1000,
  "height": 580,
  "buttonsTop": 644,
  "buttonsHeight": 52,
  "title": { "lineHeight": 60, "color": "#ffffff" },
  "smallHeading": { "lineHeight": 38, "color": "#ffffff" },
  "text": { "lineHeight": 32, "color": "#c9d1e6" },
  "colors": {
    "bold": "#ffd257",
    "code": "#9fe0c0",
    "codeBack": "#ffffff14",
    "link": "#8fc4ff",
    "label": "#ffffff",
    "line": "#ffffff30"
  },
```

Then the game opens the page. This is a whole game with nothing else. It takes the sizes, the colors and the page for keys from [an example before](#let-players-choose-their-keys):

<!-- from tests/Shvlchck.Samples.Tests/Guide/ManualGame.cs -->
```csharp
/// <summary>Time passes, and the player can stop it to read the manual.</summary>
internal sealed class ManualGame : Game
{
    private readonly GameData data;
    private readonly KeysFile menus;
    private readonly ManualScreen screen;
    private readonly GameManual manual;
    private readonly SettingsKeeper settings;
    private readonly ControlsKeeper keys;
    private GameDevices? devices;
    private MenuPainter? painter;
    private ManualMenu? page;

    public ManualGame(GameStart start)
    {
        data = start.Data;
        menus = data.Read("keys.json", KeysFile.Format);
        screen = data.Read(ManualScreen.FileName, ManualScreen.Format);

        // This reads the whole manual, so a mistake in it stops the game here and not later.
        manual = GameManual.Open(data);

        SafePlayerFiles files = new(start.PlayerFiles);
        settings = new SettingsKeeper(files, data.Read(PlayerSettings.FileName, PlayerSettings.Format));
        keys = new ControlsKeeper(files, start.Controls, menus.Page);
    }

    public float Seconds { get; private set; }

    public bool IsReading { get; private set; }

    public ManualMenu Page => page!;

    protected override void Load(GameDevices gameDevices)
    {
        devices = gameDevices;
        painter = new MenuPainter(menus.Style, Font.Load(data, menus.Style.Font, devices.Graphics), devices.Graphics);
        Font font = Font.Load(data, screen.Font, devices.Graphics);
        page = new ManualMenu(manual, screen, menus.Style, font, devices.Graphics, settings, keys);
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (IsReading)
        {
            ManualMenuResponse response = page!.Step(time, input);

            // The page asked the player already.
            if (response.AddressToOpen is string address)
            {
                devices!.Window.ShowWebPage(address);
            }

            IsReading = !response.IsLeaving;
        }
        else if (input.WasPressed("pause"))
        {
            // With the name of a page, such as page.Open("#tips"), it begins there.
            page!.Open();
            IsReading = true;
        }
        else
        {
            Seconds += time.StepSeconds;
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.06f, 0.16f, 0.13f));

        if (IsReading)
        {
            painter!.Draw(frame, page!);
        }
        else
        {
            painter!.Write(frame, $"{Seconds:0} seconds", menus.Style.Note, menus.Style.DesignWidth / 2f, 60f);
        }
    }

    protected override void ReportState(GameState state)
    {
        state.Add("seconds", Seconds);

        if (IsReading)
        {
            page!.ReportState(state);
        }
    }
}
```

- Step the page **or** the game in one `Update`, never both. The game stands still behind the page, and goes on where it was.
- Bold words have a color, `bold` in `manual-page.json`, so one font is enough.
- A table that is too wide for the page becomes a small block of lines for each row, for example with the largest texts.
- Of an animation, the page shows the first picture. JPG pictures are shown too, but not progressive ones.
- **check** finds what the page could not show: a character that the font does not have, a missing picture, a link that leads nowhere, and Markdown that the engine does not know. An export stops at the same mistakes.
- In a script, use `press menu-down`, `press menu-right` and `press menu-select`. The state report has `manualPage`, `selectedLink` and `askedAddress`. Without a window no browser opens: `OpenedWebPages` of the `HeadlessGame` lists what would have.
- The page plays no animations and has no search.

### A list that scrolls

A menu always has the same lines. For lines that the game knows only while it runs, such as what somebody carries, use a `ScrollingList`. It only counts, and a `ScrollingListPainter` draws it. Keeping what somebody carries is an inventory, which [the engine does not have](Engine-Systems.md#systems-that-are-missing). For the mouse, `FindLine` says which line is at a place in the picture, and `Select` selects it. How it looks is a `ScrollingListStyle` in a data file. These are parts of `tests/Shvlchck.Samples.Tests/Guide/BagGame.cs`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/bag-game/bag.json -->
```json
  "list": {
    "visibleLines": 4,
    "rowHeight": 60,
    "rowMargin": 16,
    "text": { "lineHeight": 44, "color": "#c9d1e6" },
    "selectedColor": "#ffffff",
    "selectedRowColor": "#4a5f99",
    "barWidth": 12,
    "barColor": "#2a3248",
    "barThumbColor": "#ffd257"
  }
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/BagGame.cs -->
```csharp
list = new ScrollingList(style.VisibleLines, things.Count);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/BagGame.cs -->
```csharp
painter = new ScrollingListPainter(style, Font.Load(data, "fonts/plain.json", devices.Graphics), devices.Graphics);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/BagGame.cs -->
```csharp
if (menuInput.IsUpPressed || menuInput.IsDownPressed)
{
    list.MoveBy(menuInput.IsDownPressed ? 1 : -1);
}
else if (menuInput.IsSelectPressed && list.Count > 0)
{
    things.RemoveAt(list.Selected);
    list.SetCount(things.Count);
}
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/BagGame.cs -->
```csharp
// All sizes are for a picture of 1280 by 720, which fits itself into every window.
DesignFit fit = DesignFit.Create(designWidth: 1280f, designHeight: 720f, frame.ScreenSize);
painter!.Draw(frame, list, fit, place: new Vector2(340f, 200f), width: 600f, getName: line => things[line]);
```

- Call `SetCount` whenever a line is added or removed. Otherwise `getName` is asked for a line that is gone.
- Give `Draw` a `getValue` for a second text at the right end, such as how many there are.
- `DesignFit` is what menus use too: it fits a picture of a size that you choose into every window. Use it for every screen of your own. `ToScreen` gives the pixel of a place, `FromScreen` the place of a pixel, and `Scale` the size of one unit.
- The list has no panel behind it. For the mouse, `FindLine` says which line is below it, and `Select` selects that one.

## Buttons, sliders and text fields

For an editor or another program with many controls, use `Shvlchck.Panels`. For the title screen and settings of a game, [menus](#menus) are simpler and also work with a gamepad.

Name the library in the project file, as `editors/SFXEDTR` does:

<!-- from editors/SFXEDTR/src/SFXEDTR.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Panels/Shvlchck.Panels.csproj" />
```

Then copy `panels.json` and the folder `fonts` from `editors/SFXEDTR/src/data` into the program's `data` folder. `panels.json` has all colors, sizes and fonts. Sizes are in units: one unit is a pixel at 100 percent of Windows, and two at 200 percent. `game.json` needs `"windowGrowsWithDisplay": true`, so that the window grows in the same way. `input.json` needs an action `press` with `mouseLeft`.

These are parts of `tests/Shvlchck.Samples.Tests/Guide/NoteTool.cs`, a tool that writes a note:

<!-- from tests/Shvlchck.Samples.Tests/Guide/NoteTool.cs -->
```csharp
screen = new ToolScreen(data.Read(PanelStyle.FileName, PanelStyle.Format), data, devices.Graphics);
```

**Describe all controls anew in every step,** from the top to the bottom, in `Update` and never in `Draw`. There is nothing to keep: a button is a question, and the answer is whether it was pressed.

<!-- from tests/Shvlchck.Samples.Tests/Guide/NoteTool.cs -->
```csharp
protected override void Update(StepTime time, InputState input)
{
    ReadAnswers(input);
    screen.Begin(time, input);

    screen.BeginArea("note", AreaSide.Left, 380f, 200f);
    ShowNote();
    screen.EndArea();

    screen.BeginArea("view", AreaSide.Rest);
    screen.Heading(history.Current.Title);
    screen.Note(message);
    screen.EndArea();

    screen.End();
    window.Typing = screen.Typing;

    if (screen.CopiedText is string copied)
    {
        window.CopyText(copied);
    }
}
```

- `BeginArea` takes a part away from the room that is left: `Left`, `Right`, `Top` or `Bottom` with a size, and `Rest` for what remains. The border can be dragged. Areas can be inside each other, and one with more than fits gets a bar for scrolling.
- Set `window.Typing` in every step. Without it, nobody can type. While the cursor is in a field, the keys do no actions of `input.json`, apart from F1 to F12.
- `screen.Draw(frame)` in `Draw` shows what the last step described.

A control changes your value and says so:

<!-- from tests/Shvlchck.Samples.Tests/Guide/NoteTool.cs -->
```csharp
if (screen.TextField("Title", ref title))
{
    history.Change("Title", note with { Title = title });
}
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/NoteTool.cs -->
```csharp
if (screen.Slider("Size", ref size, 0.5f, 3f))
{
    history.Change("Size", note with { Size = size });
}

screen.Hint("How large the title is printed.");
```

| Call | What it is |
|---|---|
| `Heading`, `Text`, `Note`, `Separator` | Words and a line |
| `InfoButton` | A small circle with an i, to explain something when it is pressed |
| `Button`, `ToggleButton`, `CheckBox`, `Tabs` | Things to press |
| `Slider`, `NumberField` | Numbers. A slider has a field beside it for typing the number |
| `TextField`, `SearchField` | One line of text |
| `TextArea` | Several lines of text. Long lines break between words, Enter begins a new line, and it scrolls. With `mostLines` it grows with its text, and with `isNameBeside` its name stands as for other fields |
| `List`, `Choice` | One of several lines, always shown or after a click |
| `ColorField` | A color, with a square, sliders and a typed value |
| `Question` | Asks something above everything else. Call it in every step until it gives an answer |
| `Hint` | Explains the control before it when the mouse rests there |
| `SameLine`, `SetNextWidth`, `Indent`, `Space`, `BeginNames` | Where the next control goes. `MeasureHeading` and `MeasureText` say how wide words are, to put a line into the middle |
| `SetNextNameWidth` | Gives the name beside the next control a width, so that two fields of one line stand under those of other lines |
| `LeaveRoomRight` | Keeps room beside the next field for a button, which `SameLine` then puts there |
| `AlignsNamesRight` | Puts the names of fields against their fields, as in a form |
| `BeginDisabled` | Everything up to `EndDisabled` is faint and cannot be used |
| `AddOwnControl`, `AddNamedOwnControl`, `PaintBox`, `PaintText`, `PaintSprite` | A control of your own. The second has its name beside it |
| `MeasureCards`, `Card` | Cards with pictures, as many beside each other as fit. The program draws each picture, and only for a card that says `IsVisible` |
| `TopBar`, `ManualPage` | The bar at the top of our editors with tabs, the size of everything, the manual and the licenses, and the manual in the place of the page. Both need a `ProgramBar` |
| `ScrollTo` | Scrolls the area to a place in an own control, such as the line of something that was just chosen |

- The name of a control also tells it apart from the others in its area. Write `Delete##smoke` when the same word comes twice. Only what is before `##` is shown.
- Everything works with the keyboard alone: Tab goes on, the arrow keys move, Enter and the space bar press.
- Do not make new texts or lists in every step. Make them when something changes, and a screen that nobody touches makes no garbage.
- `games/Spaces/src/Menus/ButtonsForEditors` is a page with every kind of control, and the lines that put it into a game.

### The manual in an editor

An editor shows its manual with `ManualPanel`, as SFXEDTR does with F1. `game.json` needs `"showsManual": true`, and the program a line for `Shvlchck.Manuals` in its project file. Make a `ProgramBar` with the panel once in `Load`, and describe the manual in place of the other controls while it is open:

<!-- from editors/IMGEDTR/src/ImageEditor.cs -->
```csharp
if (parts.Screen.ManualPage(parts.Bar) is string address)
{
    parts.Window.ShowWebPage(address);
}
```

`TopBar` has the button for it, and `OpenOrCloseManual` is for the key F1. A tool without such a bar calls `ToolScreen.Manual`, whose response says when the person leaves, and which web page to open. `Open` takes the name of a page, such as `"Library.md"` or `"Keys.md#with-the-mouse"`, so F1 can lead to what is on the screen now.

### Undo a change

`ChangeHistory` keeps a value and the ones before it. Use a record that is never changed, only replaced by a new one:

<!-- from tests/Shvlchck.Samples.Tests/Guide/NoteTool.cs -->
```csharp
private readonly ChangeHistory<Note> history = new(new Note("New note", 1f));
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/NoteTool.cs -->
```csharp
if (!screen.IsChanging)
{
    history.Settle();
}

if (screen.WasShortcutPressed('z'))
{
    history.Undo();
}
```

`Change` keeps a new value under a name. Changes with the same name are one change until `Settle`, so dragging a slider can be undone at once. `HasUnsavedChanges` says whether something was not saved, and `MarkSaved` says that it is now. To ask before the window closes, set `window.AsksBeforeClosing` to it and look at `input.WasCloseRequested`, as `editors/SFXEDTR/src/EffectsEditor.cs` does.

### Open and save files

The windows of the system for files answer later. The program goes on in the meantime:

<!-- from tests/Shvlchck.Samples.Tests/Guide/NoteTool.cs -->
```csharp
private static readonly FileQuestion SaveQuestion =
    new("save", FileQuestionKind.SaveFile) { FilesName = "Notes", Endings = [".txt"] };
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/NoteTool.cs -->
```csharp
if (screen.Button("Save as"))
{
    window.AskForFile(SaveQuestion);
}
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/NoteTool.cs -->
```csharp
foreach (FileAnswer answer in input.FileAnswers)
{
    if (answer.Path is null)
    {
        continue;
    }

    try
    {
        answer.WriteBytes(Encoding.UTF8.GetBytes(history.Current.Title));
        history.MarkSaved();
        message = "Saved";
    }
    catch (ShvlchckException exception)
    {
        message = exception.Message;
    }
}
```

`Path` is null when the player chose nothing. `FileQuestionKind` also has `OpenFile` and `ChooseFolder`. With several questions, `answer.Question` has the name of the one that was asked.

### Type without a window

Scripts and tests can type, turn the wheel and answer questions. Each line with `type`, `paste`, `press key` or `turn wheel` takes one step. The others take none:

<!-- from tests/Shvlchck.Samples.Tests/Guide/NoteToolTests.cs -->
```csharp
tool.Play("""
    press key tab
    type "Für Zoë"
    press key tab
    press key end
    """);
```

| Instruction | What it does |
|---|---|
| `type "Für Zoë"`, `paste "two words"` | Types or pastes text into the field with the cursor |
| `press key enter`, `press key left with shift and control`, `press key z with control` | Presses a key or a shortcut. The names of the keys are `enter`, `escape`, `tab`, `backspace`, `delete`, `space`, `left`, `right`, `up`, `down`, `home`, `end`, `pageUp` and `pageDown` |
| `turn wheel down 3` | Turns the mouse wheel |
| `answer save with my-note.txt`, `cancel save` | Answers the question named "save", or closes its window |
| `ask to close` | The player closes the window |

Nothing is really written then. In a test, `WrittenFiles` of `HeadlessGame` has what the program wrote, `FileQuestions` what it asked and `CopiedText` what it copied. `run --display-scale 200` shows everything as at 200 percent of Windows.

### What the controls cannot do

- `TextField` and `SearchField` have one line. Use `TextArea` for several lines. There are no tables, trees of files, progress bars, pictures on buttons, or menus with a right click.
- A gamepad does not reach the controls. Nothing can be dragged from one list to another, but [your own things can](#drag-things-to-places).
- Letters go from left to right. The fonts have Latin, Greek and Cyrillic letters. Others are shown as an empty box, but are kept.

## 2D levels

Four parts help a game with levels that are larger than the window. Use only what you need:

| Part | What it does | Line for the `.csproj` file |
|---|---|---|
| `Shvlchck.TileMaps` | Reads levels made of tiles, and moves boxes through them | The first one below |
| `Shvlchck.Platforming` | A character that runs and jumps, seen from the side | [Run and jump](#run-and-jump) has it |
| `Shvlchck.Animation` | Plays animations from a picture with many frames | The second one |
| `LevelCamera` and `ScrollingBackground` in `Shvlchck.Graphics` | A view that follows a character, and pictures behind the level that scroll more slowly | None, every game has them |

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.TileMaps/Shvlchck.TileMaps.csproj" />
```

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Animation/Shvlchck.Animation.csproj" />
```

The next examples are parts of one small game, `tests/Shvlchck.Samples.Tests/Guide/LevelGame.cs`. A chick walks and jumps through a level that is seen from the side.

### A level from text

A map is a drawing in a data file. Each character is one tile, one unit wide and high, and the legend says what it is:

<!-- from tests/Shvlchck.Samples.Tests/Guide/level-game/level.json -->
```json
"legend": {
  ".": { "shape": "empty" },
  "#": { "shape": "solid" },
  "=": { "shape": "ledge" },
  "d": { "shape": "steepUpRight" },
  "b": { "shape": "steepUpLeft" },
  "S": { "shape": "empty", "mark": "start" }
},
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/level-game/level.json -->
```json
"...............===....#.........",
".........d##b.........#.........",
"...S....d####b........#.........",
"################################",
```

`TileMapEntry` is the type for it in your own record, and so is `LevelCameraSettings` for the camera:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LevelFile.cs -->
```csharp
[DataValue("The ground.")]
public required TileMapEntry Map { get; init; }

[DataValue("How the view follows the character.")]
public required LevelCameraSettings Camera { get; init; }
```

Load the map in the constructor of the game. `level.Map` is only the text, and `TileMap.Load` checks it. A mistake in the drawing names its line and column:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LevelGame.cs -->
```csharp
LevelFile level = start.Data.Read("level.json", LevelFile.Format);
map = TileMap.Load(start.Data, "level.json", level.Map);

TileMark startMark = map.Marks.First(mark => mark.Name == "start");
walker = new TileBox(map, width: 0.6f, height: 0.8f, startMark.BottomCenter);
```

- The shapes are `empty`, `solid`, `ledge` and six slopes. A ledge holds only from above. `steepUpRight` goes up by a whole tile and `gentleUpRightLow` and `gentleUpRightHigh` by half a tile each, and the same exists with `Left`.
- A `mark` is a name of your own, such as for the start, a coin or an enemy. `map.Marks` lists the tiles that have one. The engine does nothing else with it.
- Column 0 is at the left and **row 0 at the bottom**. The lower left corner of the map is at 0,0 in the world, so the tile in column 3 and row 2 has its middle at 3.5,2.5.
- Beside the map is a wall. Above and below it is nothing, so whoever falls into a pit goes on falling. Look at `BottomCenter.Y` and put them back with `PlaceAt`.
- `map.SetShape(column, row, TileShape.Empty)` changes a tile while the game runs, such as for digging or a door. `map.Copy()` keeps the level as it was, to start it again.

The map draws nothing. Draw a sprite for each tile in view, and use `GetShape`, which also works beside the map:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LevelGame.cs -->
```csharp
// Only the tiles in view, and one more on each side.
Vector2 middle = new(view.Target.X, view.Target.Y);
Vector2 halfView = view.GetViewSize(frame.ScreenSize) / 2f;
TileRange visible = TileRange.Find(middle - halfView, middle + halfView).Grow(1);

for (int column = visible.FirstColumn; column <= visible.LastColumn; column++)
{
    for (int row = visible.FirstRow; row <= visible.LastRow; row++)
    {
        TileShape shape = map.GetShape(column, row);

        if (shape != TileShape.Empty)
        {
            frame.Draw(new Sprite(tiles!)
            {
                Region = new PixelRegion((int)shape * TilePixels, 0, TilePixels, TilePixels),
                Position = new Vector3(column + 0.5f, row + 0.5f, 0f),
            });
        }
    }
}
```

### Ground that fits together

Water, roads and fields look best with edges that follow their shape. `GroundLayout` in `Shvlchck.TileMaps` finds them for any map, also one without a `TileMap`. The game says which ground lies on each tile:

<!-- from tests/Shvlchck.Samples.Tests/Guide/PondGround.cs -->
```csharp
// Null is the grass, which lies below everything and needs no edges.
public string? GetGround(int column, int row)
{
    return isWater[column, row] ? "water" : null;
}

public bool IsWall(int column, int row)
{
    return false;
}
```

Draw every tile in four quarters, one for each of `TileQuarter.All`. A picture of a ground needs only five tiles beside each other, in the order of `QuarterCase`: inside, an edge above and below, an edge at the sides, a tile alone, and one with only its corners cut out:

<!-- from tests/Shvlchck.Samples.Tests/Guide/PondGround.cs -->
```csharp
// The picture has the five cases beside each other. Each is a whole tile, so every quarter finds its own part in it.
int pattern = (int)layout.FindCaseOfGround("water", column, row, quarter);
int x = (pattern * 2 * QuarterPixels) + (quarter.IsRight ? QuarterPixels : 0);
int y = quarter.IsUpper ? 0 : QuarterPixels;
return new PixelRegion(x, y, QuarterPixels, QuarterPixels);
```

- It looks at the tiles anew each time, so ground that changes while the game runs has the right edges at once.
- A ground goes on below walls and past the edge of the map. `FindCaseOfWall` does the same for the upper side of walls.
- It draws nothing. `Shvlchck.MapViews` [draws a whole map](#draw-a-map-seen-from-above) with it, from a file. Use `GroundLayout` yourself only for a map that looks different.

### A character that walks on it

`TileBox` is a box that moves through the map. Say how far it goes in this step, and it stops at walls, walks up and down slopes and stands on ledges. **It has no speed and no gravity.** For a hero who runs and jumps, take [the character that has them](#run-and-jump). For something simpler, a few lines are enough:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LevelGame.cs -->
```csharp
walker.MoveSideways(direction * WalkSpeed * seconds, staysOnGround: walker.IsOnGround);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/LevelGame.cs -->
```csharp
upSpeed = walker.IsOnGround && wantsToJump ? JumpSpeed : MathF.Max(upSpeed - (Gravity * seconds), -FastestFall);
bool isFree = upSpeed > 0f ? walker.MoveUp(upSpeed * seconds) : walker.MoveDown(-upSpeed * seconds);

if (!isFree)
{
    upSpeed = 0f;
}
```

- `BottomCenter` is the place of its feet. The middle of the lower side stands on a slope, and the corners reach into it a little.
- A box can have any size. One that is wider than 1 tile rests on the highest ground below it, like a crate, so its corners never reach into a slope.
- `TryDropThroughLedge` falls through a ledge. `HasGroundAhead` tells an enemy when to turn around. `MoveUp` can slip past a corner that the head only just hits.
- `MovingLedge` is a platform. Give its boxes the list of them, and in each step move the platforms first, then call `RideMovingLedge` for a box that stands, and `LiftOntoMovingLedge` after the box has moved and did not rise.
- After `SetShape` a box can be inside new ground. Then `IsFree` is false and it cannot move. Use `TileBox.Fits` before you close a door.

Slopes and ledges are for the view from the side. For a map that is seen from above, there is a [`Walker`](#walk-in-every-direction).

### Run and jump

`Shvlchck.Platforming` has a character that is seen from the side, with speed, gravity and everything that makes jumps feel good. Use it instead of writing your own. It needs the tile maps too:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Platforming/Shvlchck.Platforming.csproj" />
```

Its feel is a file of your game. You say how high a jump goes and how long it takes, and gravity follows from that:

<!-- from tests/Shvlchck.Samples.Tests/Guide/ridge-game/feel.json -->
```json
{
  "$schema": "../../../../schemas/platformer.schema.json",
  "formatVersion": 2,
  "box": { "tilesWide": 0.6, "tilesHigh": 1.8 },
  "run": {
    "tilesPerSecond": 7,
    "onGround": { "secondsToFullSpeed": 0.12, "secondsToStop": 0.08, "secondsToTurn": 0.06 },
    "inAir": { "secondsToFullSpeed": 0.18, "secondsToStop": 0.2, "secondsToTurn": 0.1 }
  },
  "jump": {
    "tilesHigh": 3.2,
    "shortestTilesHigh": 1,
    "secondsToTop": 0.38,
    "secondsToFall": 0.32,
    "fastestFallTilesPerSecond": 20,
    "downToDrop": 0.6
  },
  "helps": {
    "secondsToJumpAfterEdge": 0.1,
    "secondsToJumpBeforeLanding": 0.12,
    "cornerNudgeTiles": 0.2
  }
}
```

Read it once, and make the character from it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RidgeGame.cs -->
```csharp
feel = PlatformerSettings.Load(start.Data, "feel.json", StepsPerSecond);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/RidgeGame.cs -->
```csharp
character = new PlatformerCharacter(map, feel, feet, StepsPerSecond);
```

In each step, give it what the player wants. Call `character.Step(wish)`, and draw it between `PreviousFeet` and `Feet`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RidgeGame.cs -->
```csharp
PlatformerInput wish = new(
    Direction: input.GetStrength("move-right") - input.GetStrength("move-left"),
    IsJumpPressed: input.WasPressed("jump"),
    IsJumpHeld: input.IsDown("jump"),
    Down: input.GetStrength("move-down"));
```

- **A jump is higher the longer the button is held,** from `shortestTilesHigh` to `tilesHigh`.
- **`helps` forgives the player:** a jump a moment after an edge or a moment before landing still counts, and a head that just hits a corner slips past it. 0 turns each of them off.
- **Down and jump** drop through a ledge.
- **For animations and sounds** it says `IsOnGround`, `HasJumped`, `HasLanded`, `FacesRight`, `Velocity` and `WalkedDistance`.
- **`Throw`** sends it up, such as from a spring. **`Glide`** moves it for one step in another way, such as for a push or a dash, and walls and the ground still stop it.
- **It cannot** climb ladders, swim or jump off walls. A game that needs that [stops and asks](Engine-Systems.md#the-rule).

[Fights seen from the side](#fights-seen-from-the-side) adds enemies and throwing. `games/Spaces/src/Moving/RunAndJump` uses it with plain blocks, and [`RidgePicture.cs`](#draw-heroes-enemies-and-hearts) draws such a level with pictures.

### An animation

One picture has all frames of a character, in cells of the same size. A file names the picture and lists the cells of each animation. Cell 0 is at the top left, and they count like words on a page:

<!-- from tests/Shvlchck.Samples.Tests/Guide/level-game/walker.json -->
```json
{
  "formatVersion": 1,
  "picture": "art/walker.png",
  "pixelsPerUnit": 16,
  "frame": { "width": 12, "height": 14, "originX": 6, "originY": 14 },
  "animations": {
    "stand": { "framesPerSecond": 1, "repeats": true, "moments": [], "cells": [0] },
    "walk": {
      "framesPerUnit": 2,
      "usualUnitsPerSecond": 6,
      "repeats": true,
      "moments": [{ "name": "step", "frame": 0 }],
      "cells": [1, 2]
    },
    "jump": { "framesPerSecond": 1, "repeats": true, "moments": [], "cells": [1] }
  }
}
```

Load it in the constructor, with the names of the animations that the code needs. The picture for the graphics card is made in `Load`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LevelGame.cs -->
```csharp
animations = AnimationSheet.Load(start.Data, "walker.json", "stand", "walk", "jump");
player = new AnimationPlayer(animations, "stand", stepsPerSecond);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/LevelGame.cs -->
```csharp
picture = new AnimationPicture(animations, devices.Graphics);
```

In `Update`, call `Play` only when something else should show, and `Step` once in every step:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LevelGame.cs -->
```csharp
float distance = walker.BottomCenter.X - previousFeet.X;
string name = !walker.IsOnGround ? "jump" : distance != 0f ? "walk" : "stand";

if (player.Animation.Name != name)
{
    player.Play(name);
}

player.Step(distance);
```

In `Draw`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LevelGame.cs -->
```csharp
Vector2 feet = Vector2.Lerp(previousFeet, walker.BottomCenter, frame.Blend);
frame.Draw(picture!.CreateSprite(player.GetCellBetweenSteps(frame.Blend), feet, isMirrored: facesLeft));
```

- `originX` and `originY` are the point between the feet, in pixels from the top left of a frame. `CreateSprite` puts this point at the place that you give it.
- `framesPerSecond` plays by time. `framesPerUnit` plays by the distance that you pass to `Step`, so that feet do not slide over the ground.
- `player.Moments` has the names of the moments that this step reached. Play the sound of a step there. `HasEnded` says that an animation without `repeats` is over, and `next` in the file names one that follows by itself.
- Seen from above, a character has the same movement from several sides, such as `walk-down` and `walk-right`. When it turns while it walks, call `player.ContinueAs("walk-right")` instead of `Play`. It then goes on in the same place of its step, and the feet do not slide. Both animations need the same timing and number of frames.
- `sheet.Picture` is the picture with all frames, for a game that needs a copy in another color. A white one shows the flash of a hit.
- To judge animations, a person needs to see each one slowly. `AnimationViewer` shows one after the other at any speed or frame by frame. The game reads the keys, calls its `Step` once in every step, and draws the cell of its `Player`. Keep such a screen for development only.
- The file can have `"$schema"` with the path to `schemas/animations.schema.json`, which explains every value. The **check** command then checks the file too.

### A camera for a level

`LevelCamera` waits while the character moves a little, looks ahead when it runs, and never shows what is beside the level:

<!-- from tests/Shvlchck.Samples.Tests/Guide/level-game/level.json -->
```json
"camera": {
  "waitingArea": { "width": 1, "up": 3, "down": 0.5 },
  "lookAhead": { "distance": 2, "secondsBehind": 0.4 },
  "heightAboveFeet": 1.5,
  "secondsBehind": 0.15,
  "secondsBehindInHeight": 0.3,
  "edgeSpace": 2
}
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/LevelGame.cs -->
```csharp
Camera view = new() { ViewHeight = 11.25f, MinimumViewWidth = 20f };
camera = new LevelCamera(level.Camera, view, new Vector2(map.Columns, map.Rows), walker.BottomCenter, stepsPerSecond);
```

`stepsPerSecond` is `start.Data.ReadGameFile().StepsPerSecond`. Call `Follow` once in `Update`, after everything has moved:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LevelGame.cs -->
```csharp
camera.Follow(walker.BottomCenter, input.ScreenSize, walker.IsOnGround);
```

A `ScrollingBackground` is made in `Load`, from pictures that repeat to both sides. `Speed` is 0 for something that never moves, such as clouds far away, and 1 for something that moves like the level:

<!-- from tests/Shvlchck.Samples.Tests/Guide/LevelGame.cs -->
```csharp
background = new ScrollingBackground([new BackgroundLayer(PaintHills(), Speed: 0.5f)], TilePixels, devices.Graphics);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/LevelGame.cs -->
```csharp
Camera view = camera.GetCamera(frame.Blend, frame.ScreenSize);
frame.UseCamera(view);
frame.Clear(background!.Air);
background.Draw(frame, view, layer: -1);
```

- `JumpTo` looks at another place right away, such as after a fall.
- Seen from above, leave `isOnGround` out. The view then follows up and down as it does to the sides. Looking ahead works only to the sides, so set its `distance` to 0.

### What the parts for levels cannot do

- Boxes do not notice each other. Compare their places yourself, such as for a coin that the player touches. [Fights](#fights-seen-from-the-side) do it for enemies.
- There are no walls between two tiles, no ceilings with a slope, and no tiles that turn or have another size.
- A map has one layer. Draw more of them from maps or marks of your own.
- All frames of an animation sheet have the same size and are in one picture.
- Backgrounds repeat only to the sides. Above them is the color that `frame.Clear` was given, so give it `Air`.

## Games seen from above

Six parts help a game in which somebody walks around, talks to people and goes from one area to the next, such as a role-playing game. Use only what you need:

| Part | What it does |
|---|---|
| `Shvlchck.TopDown` | Walks in every direction through a [tile map](#a-level-from-text), and finds the way around walls |
| `Shvlchck.Travel` | Goes from one area to another, while the picture fades out and in |
| `Shvlchck.Conversations` | Shows what people say, letter by letter, with answers to choose from |
| `Shvlchck.SavedGames` | Keeps saved games in slots |
| `Shvlchck.MapViews` | [Draws the map](#draw-a-map-seen-from-above) with fences that join, and everybody on it in the right order |
| `Shvlchck.StoryMaps` | Finds who can be talked to, and [checks the story of a map](#check-that-the-game-can-be-finished) |

Chests, doors, keys and quests have [a section of their own](#quests-doors-keys-and-chests).

Each needs a line in the `.csproj` file. Besides them, a tile map needs `Shvlchck.TileMaps`, and a menu needs `Shvlchck.Menus`:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Conversations/Shvlchck.Conversations.csproj" />
```

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.SavedGames/Shvlchck.SavedGames.csproj" />
<ProjectReference Include="../../../src/Shvlchck.TileMaps/Shvlchck.TileMaps.csproj" />
<ProjectReference Include="../../../src/Shvlchck.TopDown/Shvlchck.TopDown.csproj" />
<ProjectReference Include="../../../src/Shvlchck.Travel/Shvlchck.Travel.csproj" />
```

The next examples are parts of one small game. Its code is in the files that begin with `Village` in `tests/Shvlchck.Samples.Tests/Guide`, and its data in the folder `village-game` there. `games/Spaces` has each of these parts in a space of its own.

### Draw a map seen from above

`Shvlchck.MapViews` draws the ground, walls, things and people of a [tile map](#a-level-from-text). `ground.json` says which part of which picture each thing is. With [pictures from the library](#pictures-from-the-library), a name is enough. For a picture of your own, name it as `thingPicture` and write where each thing is on it. A mark in the map, such as `barrel`, is the name of a thing there:

<!-- from tests/Shvlchck.Samples.Tests/Guide/rat-game/ground.json -->
```json
"thingPicture": "pictures/barrel/barrel.png",
"things": {
  "barrel": { "part": { "x": 0, "y": 0, "width": 36, "height": 50 }, "below": 6, "isFlat": false }
},
```

`isFlat` is for what lies on the ground, so that everybody walks over it. Everything else stands: whoever is farther down on the map is drawn in front of it. `MapOrder` sorts that. The parts below draw the small village that `new --with pictures` gives a game:

<!-- from games/Blank/src/Play/Village.cs -->
```csharp
ground = MapGround.Load(tools.Data, VillageFile.GroundFileName, map, tools.Graphics);
```

<!-- from games/Blank/src/Play/Village.cs -->
```csharp
order.Clear();
ground.Draw(frame, TilesInView.Find(view, frame.ScreenSize), order);
order.AddFigure(number: 0, feet.Y);
order.Sort();

for (int index = 0; index < order.Count; index++)
{
    if (!ground.DrawStanding(frame, order[index]))
    {
        playerPicture.Draw(frame, feet, blend);
    }
}
```

- **Each figure gets a number** that your game chooses, and the height of its feet. `DrawStanding` draws a thing of the map and returns false for a figure, which you then draw. With several people, `order[index].Number` says who it is.
- **People who stand and turn to whoever talks to them** are `MapPeople`. Whoever walks is a `MapFigurePicture` with a `MapFigureMotion`, which chooses the animation and the side from which one sees them.
- **What changes while the game runs,** such as a chest that is opened, is drawn by your game with `DrawThing`, at its place in the order.

**Fences join by themselves.** A fence that goes up and down needs other pictures than one that goes left and right. Write only `fence` in the map. The engine looks at the four neighbors and takes the right piece, also at corners, ends and beside gates:

<!-- from tests/Shvlchck.Samples.Tests/Guide/farm-game/ground.json -->
```json
"fence": { "file": "pictures/wooden-fence/wooden-fence.json", "joins": ["gate"] },
```

`joins` names the other marks that a fence connects to, also one for which your game draws the gate itself. A fence of the library brings a piece for every case. For one of your own, write it under `fences`, where `pieces` names a picture for each of the 16 cases, from `alone` and `left` to `up-right-down-left`, always in the order up, right, down, left. A case that is not there is drawn with the plain `fence`. A fence that ends at a wall or at the edge of the map goes on up to it. A gate in a fence that goes up and down has a picture of its own in `fromSide`. Hedges, walls and pipes work the same way.

### Walk in every direction

Seen from above, nothing falls. Close the map on all sides, and use only the shapes `empty` and `solid` in it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageArea.cs -->
```csharp
// Seen from above, the map needs a wall on all four sides.
Map = TileMap.Load(data, fileName, File.Map);
Map.IsSolidAboveAndBelow = true;
```

How somebody walks is a `WalkSettings`, which can be a part of a data file of yours:

<!-- from tests/Shvlchck.Samples.Tests/Guide/village-game/village.json -->
```json
  "walk": {
    "box": { "tilesWide": 0.6, "tilesHigh": 0.4 },
    "tilesPerSecond": 5,
    "slowShare": 0.4,
    "secondsToFullSpeed": 0.1,
    "secondsToStop": 0.07,
    "secondsToTurn": 0.05,
    "cornerHelp": { "tilesAside": 0.35, "mostLean": 0.3 },
    "leanToTurn": 1.2
  },
```

A `Walker` speeds up, stops, slides along walls and gets around a corner that is only just in the way. Tell it in each step where the player steers:

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageGame.cs -->
```csharp
Vector2 steering = new(
    input.GetStrength("move-right") - input.GetStrength("move-left"),
    input.GetStrength("move-up") - input.GetStrength("move-down"));
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageVisit.cs -->
```csharp
Walker.Step(steering, isSlow);
```

- `Feet` is the middle of the lower side of the box. The box is only around the feet, so the head can cover the wall behind.
- For smooth drawing, use `Vector2.Lerp(walker.PreviousFeet, walker.Feet, frame.Blend)`. Draw everything in the order of its feet, the highest first, so that whoever is lower in the picture stands in front.
- `Step` is for a player, `StepTo` for somebody who goes to a place by themselves, `StepWithoutTurning` for somebody who is busy, and `Glide` for a jump or a push. Call exactly one of them in each step, and `Step(Vector2.Zero)` for somebody who stands.
- `Facing` is one of four sides, and `Velocity` has the exact direction. `WantedVelocity` says earlier whether somebody walks or stands.
- A walker belongs to one map. To put somebody somewhere else, create another one there. `IsFree` is false when that place is inside a wall.
- Walkers do not notice each other. Compare their places yourself, and call `MoveAside` for one that is too close.

### Find the way around walls

A `WayFinder` leads any number of walkers with the same box to one goal. This dog follows her:

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageVisit.cs -->
```csharp
// The goal is the middle of her box, because her feet can be on the edge between two tiles.
wayToHer.SetGoal(Walker.Feet + new Vector2(0f, boxHeight / 2f));
bool isNear = Vector2.Distance(Dog.Feet, Walker.Feet) < DogDistance;

if (!isNear && wayToHer.FindNextFeet(Dog.Feet) is Vector2 next)
{
    Dog.StepTo(next);
}
else
{
    // Without this step the dog would tremble in the picture, because its previous place would stay behind.
    Dog.Step(Vector2.Zero);
}
```

- `FindNextFeet` gives a place that can be reached in a straight line, or null when no way leads to the goal. `CountTilesLeft` says how far it is.
- Give it the goal in every step when the goal moves. That costs little while the goal stays in the same tile.
- After `SetShape` of the map, such as for a door that opens, call `UpdateAfterMapChange`.
- It knows only walls, so it does not lead around other walkers. The box must be smaller than a tile.

### Go from one area to another

Each area is a file with a tile map. An exit has the mark of its tiles. It says to which file it leads, and at which mark somebody arrives there:

<!-- from tests/Shvlchck.Samples.Tests/Guide/village-game/areas/village.json -->
```json
  "exits": {
    "road": { "leadsTo": "areas/meadow.json", "place": "from-village" }
  },
```

In the C# record of the file, this is an `IReadOnlyDictionary<string, AreaExit>`. An `ExitWatcher` notices when somebody goes into an exit. Make a new one with the mark of the tile where somebody arrives, and give it the mark of the tile below the feet in each step:

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageVisit.cs -->
```csharp
exits = new ExitWatcher(area.File.Exits, area.GetMark(feet));
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageVisit.cs -->
```csharp
return exits.Step(Area.GetMark(Walker.Feet));
```

When it returns an exit, begin an `AreaJourney`. It counts the steps while the picture is covered. Let nothing else move meanwhile:

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageGame.cs -->
```csharp
private void StepJourney(AreaJourney current)
{
    current.Step();

    if (current.IsTimeToChangeArea)
    {
        visit = Arrive(current.Exit.LeadsTo, current.Exit.Place);
    }

    if (current.IsOver)
    {
        journey = null;
    }
}
```

Your game draws the cover, with the color of the `FadeSettings`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageGame.cs -->
```csharp
frame.DrawOnScreen(new Sprite(square!)
{
    Position = new Vector3(size / 2f, 0f),
    Size = size,
    Tint = village.Fade.Color with { Alpha = journey.Cover },
});
```

Let the game look for exits that lead nowhere when it starts. The message has all of them with their lines:

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageGame.cs -->
```csharp
ExitCheck.ThrowIfWrong(data, areas.Values.Select(area => area.Links));
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageArea.cs -->
```csharp
public AreaLinks Links => new(FileName, File.Exits, [.. Map.Marks.Select(mark => mark.Name)]);
```

### Talk to people

What somebody can say is a file of its own. This is the baker's:

<!-- from tests/Shvlchck.Samples.Tests/Guide/village-game/conversations/baker.json -->
```json
{
  "$schema": "../../../../../schemas/conversation.schema.json",
  "formatVersion": 1,
  "beginnings": [
    { "needs": ["has-bread"], "goTo": "again" },
    { "goTo": "hello" }
  ],
  "parts": {
    "hello": {
      "lines": [
        { "who": "Baker", "says": "Good morning! The bread is still warm. Would you like some?" }
      ],
      "choices": [
        { "text": "Yes, please.", "goTo": "bread" },
        { "text": "Not today.", "goTo": "end" }
      ]
    },
    "bread": {
      "sets": ["has-bread"],
      "lines": [{ "who": "Baker", "says": "Here you are. Do not let the dog have it." }],
      "goTo": "end"
    },
    "again": {
      "lines": [{ "who": "Baker", "says": "How was the bread?" }],
      "goTo": "end"
    }
  }
}
```

- A **fact** is a name that is either set or not, such as `has-bread`. A part can set facts with `sets`. A beginning or a choice is only there when all facts in `needs` are set, and none in `unless`.
- The first beginning that is open counts. The last one has no `needs` and no `unless`, so there always is one.
- `goTo` names the next part, or `end`. A part has either `goTo` or up to three `choices`. The code must do everything else, such as putting the bread into a bag: look for the fact when the conversation is over.
- The `$schema` line lets an editor and **check** find mistakes. The game finds the rest when it starts.

Read all files at once. This finds answers that lead nowhere, conversations that never end, facts that nothing sets, and words that do not fit or that the font does not have. Facts that your code sets go into `otherFacts`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageGame.cs -->
```csharp
conversations = ConversationFile.LoadAll(data, [BakerFile], village.Talk);
```

A `Conversation` follows a file, and a `ConversationBox` shows it. The facts can be anywhere, such as in the memory of a [saved game](#save-the-game):

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageGame.cs -->
```csharp
Conversation conversation = new(conversations[BakerFile], memory.HasFact, memory.AddFact);
talk = new ConversationBox(conversation, village.Talk, measuringFont, stepsPerSecond);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageGame.cs -->
```csharp
private void StepTalk(ConversationBox box, InputState input)
{
    box.Step(new ConversationInput(input.WasPressed("use"), input.WasPressed("move-up"), input.WasPressed("move-down")));

    if (box.IsOver)
    {
        talk = null;
    }
}
```

Make the font and the painter in `Load`, and draw the box last:

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageGame.cs -->
```csharp
talkPainter = new ConversationPainter(
    village.Talk, Font.Load(data, village.Talk.Font, devices.Graphics), devices.Graphics);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageGame.cs -->
```csharp
talkPainter!.Draw(frame, talk);
```

- The box needs a font in the constructor of the game, to know where lines end. `Font.Load(data, style.Font, graphics: null)` gives one that can only measure.
- The look of the box is a `ConversationStyle` in a data file. Copy the one in `village-game/village.json`.
- For the mouse, give `ConversationInput` also `IsClickPressed`, `HasMouseMoved`, `Pointer` and `ScreenSize`. Then a click goes on, and moving and clicking choose an answer.
- `HasNewWords` is true in steps in which the speaker could be heard. `ReportState` adds what is said to the state report.

When facts decide how a talk goes on, and not the player, a part has `ways` instead of `goTo` or `choices`. The first one whose facts are right counts, and the last one asks for nothing:

<!-- from tests/Shvlchck.Samples.Tests/Guide/village-game/conversations/smith.json -->
```json
"ways": [
  { "needs": ["has-bread"], "goTo": "hungry" },
  { "goTo": "busy" }
]
```

With [a voice](#speak-with-a-voice), the words can appear when they are spoken. Give the box how far the voice is, or null for a line without one. Stop the voice when the player presses the button before it has finished:

<!-- from src/Shvlchck.Scenes/Reading/SceneReader.cs -->
```csharp
Box.Step(words, isSpoken ? settings.Speaker?.CharactersBegun : null);
```

A conversation can also begin in the middle, such as after loading a saved game. `Place` says which line it is at, and a second constructor takes such a place:

<!-- from src/Shvlchck.Scenes/Telling/StoryProgress.cs -->
```csharp
Conversation = new Conversation(Scene.Conversation, facts.Contains, AddFact, new ConversationPlace(visits[^1].Part, line));
```

- A newer version of your game may not have that line any more. Look into `Parts` of the file first, because the constructor throws an error then.
- `LinesBegun` tells a new line from the old one, and `Answer` is the choice that led to this part.
- When people also come in, leave or feel something, use [a scene](#a-scene). For anything else that each line needs, give your game a file format of its own, make a `ConversationFile` from it, and check it with `ConversationFile.ThrowIfWrong`, as `src/Shvlchck.Scenes/Telling/Story.cs` does.
- `style.SplitIntoLines(font, words)` gives the lines that a text has in the box. With more than `VisibleLines` it scrolls.
- `Draw` of the painter takes a color for the name, so that each person can have their own.

### Save the game

A `GameMemory` holds what a game must not forget: facts, whole numbers, and the tiles where something changed. `SaveSlots` writes it to the player's files, with the place where the player stood:

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageGame.cs -->
```csharp
slots = new SaveSlots(start.PlayerFiles, count: 1);
SavedGame? saved = slots.GetGame(0);
memory = saved is null ? new GameMemory() : new GameMemory(saved);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/VillageGame.cs -->
```csharp
Vector2 feet = visit.Walker.Feet;
SavedPlace place = new(
    visit.Area.File.Name, visit.Area.FileName, feet.X, feet.Y, Direction: visit.Walker.Facing.ToString());
slots.Save(0, memory, place);
```

- The first slot is 0. `Newest` is the one that was saved last, and `FirstEmpty` one without a file. `GetState` says whether a slot is empty, used or unreadable.
- `memory.SetNumber("coins", 12)` keeps a number, and `memory.SetTiles(areaFile, "dug", tiles)` keeps the tiles where something was dug. Only what is in the memory is saved.
- `memory.SetThings("bag", things)` keeps what lies in the squares of a bag or a chest, as a list of `SavedThing` with `Square`, `Thing` and `Count`. `GetThings("bag")` gives it back, or null when the saved game is from before there was a bag. It only remembers. The rules of a bag are [not in the engine yet](Engine-Systems.md#systems-that-are-missing).
- A damaged file or a full disk never stops the game. `Problem` says what went wrong, and `MenuPainter.DrawProblem` shows it.
- The next version of your game reads old saved games too, but an area can be gone or have a wall somewhere else. Look whether `Walker.IsFree` is true, and let the player begin at a safe place otherwise.
- **For a single saved game without slots,** take `SingleSave`. It has the memory and the place, `Save` and `Restart`. When something stays for the next try, such as a village, put it into a new `GameMemory` first and give that to `Restart`. The file is then replaced once, and never holds a game without it.
- To show the slots in a menu, make its lines in code with `menus.Title with { Items = [...] }`.

### What the parts for games seen from above cannot do

- Walkers have a box, and no other shape. There is no jumping over a gap, no floor above another one, and no ground that slows somebody down.
- A way finder has one goal, and every tile takes equally long. It does not avoid water, enemies or other walkers.
- `AreaJourney` and `ExitWatcher` only count and compare. Your game loads the area, puts somebody into it and draws the cover.
- Conversations have no pictures of faces, which [large figures](#a-person-with-two-feelings) have, no words in another color and no numbers in a text. They speak only when your game [lets a voice speak](#speak-with-a-voice). The box is at the lower edge.
- A saved game has no picture, no date and no texts of yours. A slot can be saved again, but not emptied.
- What somebody carries is only [a list of names and numbers](#quests-doors-keys-and-chests), and is no inventory. A game that needs one [stops and asks](Engine-Systems.md#the-rule).

## Quests, doors, keys and chests

Two libraries, and a page in the menus. `Shvlchck.Finds` has things that somebody carries, chests, doors and keys, and it checks that a game can be finished. `Shvlchck.Quests` has quests with steps. Both draw nothing. They work with facts, the same ones as in [conversations](#talk-to-people) and in a [saved game](#save-the-game), so that everything is kept when the facts are kept.

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Finds/Shvlchck.Finds.csproj" />
```

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Quests/Shvlchck.Quests.csproj" />
```

The examples come from a cellar with a key in a chest, a door and a lamp behind it. Its code is in `CellarStory.cs` in `tests/Shvlchck.Samples.Tests/Guide`. **`finds.json`** says what there is:

<!-- from tests/Shvlchck.Samples.Tests/Guide/cellar-game/finds.json -->
```json
"things": {
  "cellar-key": { "name": "Cellar key", "about": "Cold and rusty." },
  "lamp": { "name": "Lamp", "about": "It still has oil." }
},
"chests": {
  "key-chest": { "holds": { "cellar-key": 1 } },
  "lamp-chest": { "holds": { "lamp": 1 } }
},
"doors": {
  "cellar-door": { "needsThing": "cellar-key", "lockedSays": "The door is locked." }
}
```

- A chest holds things, sets facts, or both, and stays open. A door needs a thing, facts, both or nothing.
- A key is kept, unless `"usesItUp": true` says that it is used up. A thing that there can be several of, such as a small key, needs `"canBeSeveral": true`.
- The name of a chest or a door is its **mark on the map**: each tile with that mark is part of it.

<!-- from tests/Shvlchck.Samples.Tests/Guide/cellar-game/cellar.json -->
```json
"rows": [
  "########",
  "#K..#.L#",
  "#.S.D..#",
  "########"
]
```

**`quests.json`** says what there is to do. A step is done when its facts are set. A chest sets `found-<thing>` for what was in it and `opened-<name>` for itself:

<!-- from tests/Shvlchck.Samples.Tests/Guide/cellar-game/quests.json -->
```json
{
  "id": "lamp",
  "name": "A light for the night",
  "steps": [
    { "doneWith": ["found-cellar-key"], "says": "Look into the chest." },
    { "doneWith": ["opened-cellar-door"], "says": "Open the door with the key." },
    { "doneWith": ["found-lamp"], "says": "Fetch the lamp behind the door." }
  ],
  "finished": "You have the lamp."
}
```

- `beginsWith` says which facts begin a quest. Without it, the quest is open from the start.
- `doneWithOneOf` finishes a step with any one of several facts, such as two ways to get past a guard. `failsWith` with `failed` ends a quest badly.
- A step that is done before the player reaches it is skipped, because players do things in another order.
- When a quest ends, it sets `finished-<id>` or `failed-<id>`, which conversations and doors can need.

In the code, give the rules the saved game's memory, and the map that the player walks on:

<!-- from tests/Shvlchck.Samples.Tests/Guide/CellarStory.cs -->
```csharp
Carried = new CarriedThings(finds, memory);
Places = new ChestsAndDoors(Carried, Map);
Quests = new QuestLog(quests, memory);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/CellarStory.cs -->
```csharp
if (Places.FindNear(feet, withinTiles: 0.8f) is not ChestOrDoor near)
{
    return null;
}

Opening opening = Places.Open(near.Name);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/CellarStory.cs -->
```csharp
_ = Carried.FollowFacts();
return Quests.Step();
```

- `ChestsAndDoors` makes chests and closed doors walls of the map, and an opened door empty. When somebody finds a way with a `WayFinder`, call `UpdateAfterMapChange` after a door opens.
- `opening.Outcome` says whether it opened, was locked or was open already, and `MissingThing` and `MissingFact` say why it is locked. `LockedSays` is the game's sentence for it.
- `Carried.List()` gives what she carries. It is **no inventory**: there are no squares, no weight and nothing to put on. What a thing does when it is used is the game's own rule, and `Carried.Take` takes it away.
- `QuestLog.Step` tells what is new, so that the game can show a line or play a tune. `Quests` has every quest with its `Status` and the sentence to show.

People give and take things with facts of a conversation. A part of a conversation sets `baker-gave-a-cake`, and `finds.json` says what that fact gives:

<!-- from tests/Shvlchck.Samples.Tests/Guide/gift-story/finds.json -->
```json
"gifts": { "baker-gave-a-cake": "honey-cake" },
"takes": { "shared-the-cake": "honey-cake" }
```

`CarriedThings.FollowFacts` gives and takes each only once, also after loading a saved game.

### Check that the game can be finished

`FindsCheck.Walk` walks through the game in thought. It starts with the facts of a new game, and walks, opens, takes and talks until nothing new can be reached. What is left is a mistake with its file, line and column: a key behind its own door, a thing that no chest and nobody gives, a fact that nothing sets, a step or a quest that can never happen, or keys that are used up so that a player who opens the wrong door first is stuck.

<!-- from tests/Shvlchck.Samples.Tests/Guide/CellarStory.cs -->
```csharp
FindsWorld world = new([new WalkArea(FileName, map)], new MarkInArea(FileName, "start"))
{
    Sources = [.. quests.ListFactRules().Select(rule => new FactSource(rule))],
    Goals = [.. quests.Quests.Select(quest => QuestsFile.GetFinishedFact(quest.Id))],
};
FindsCheckResult result = FindsCheck.Walk(finds, world);
result.ThrowIfWrong();
quests.ThrowIfWrong(result.Facts);
```

- Give it the map **before** anything was opened, such as `Map.Copy()` from before `ChestsAndDoors`. For several areas, give each one with its exits.
- What people say sets facts too: `ConversationFile.ListFactRules` gives them, with the mark where each one stands. `StoryCheck` in `Shvlchck.StoryMaps` puts all of it together for one map with people, chests, doors and quests:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GiftStory.cs -->
```csharp
// Something that only the code of the game does, by the mark where it happens.
KeyValuePair<string, string>[] factsOfPlaces = [new("well", WellFact)];
StoryCheck.ThrowIfWrong(
    new WalkArea(GardenFile.FileName, Map.Copy()), "start", finds, quests, People, factsOfPlaces, FindSentenceMistake);
```

- A conversation can ask for a fact that a chest, a door or your code sets, such as `opened-chest`. Give `ConversationFile.LoadAll` all of them, or it says that nobody sets the fact:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GiftStory.cs -->
```csharp
IReadOnlyDictionary<string, ConversationFile> conversations =
    ConversationFile.LoadAll(data, file.People.Values, file.Talk, [.. finds.ListFacts(), WellFact]);
```

- `StoryPerson` is somebody on the map with a conversation, and `StoryPerson.FindNear` finds who is near enough to talk to.
- `ThingWords.Write` in `Shvlchck.Finds` writes what somebody got or carries, such as "2 x Honey cake, Garden key".
- What only your code does, such as a boss that is driven off, is a `FactSource` with the mark where it happens. `Hints` of the result are things that nothing needs.
- Run it when the game loads, and in a test.

### Show what is to do

`QuestsMenu` in `Shvlchck.Menus` is a page with what is open and what is done, with mouse, keys and gamepad. It takes plain lines, so the menus do not need the quest library. A data file of your game says where its parts are:

<!-- from tests/Shvlchck.Samples.Tests/Guide/gift-story/garden.json -->
```json
"questsPage": {
  "heading": "What is to do",
  "headingTop": 90,
  "listTop": 220,
  "visibleLines": 7,
  "rowHeight": 52,
  "rowWidth": 1100,
  "buttonTop": 600,
  "doneColor": "#9fd68a",
  "texts": { "open": "To do", "done": "Done", "empty": "Nobody has asked for anything yet.", "back": "Back" }
},
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/GiftStory.cs -->
```csharp
IEnumerable<QuestLine> lines = Quests.Quests
    .Where(quest => quest.Status != QuestStatus.NotBegun)
    .Select(quest => new QuestLine(quest.Name, quest.Says, quest.Status == QuestStatus.Finished));
return new QuestsMenu(file.QuestsPage, style, font, [.. lines], textSize);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/GiftStory.cs -->
```csharp
return QuestsMenu.FindMistake(file.QuestsPage, style, font, sentence);
```

Give `FindMistake` to `quests.ThrowIfWrong`, so that a sentence that does not fit is found when the game loads. `GiftStory.cs` in `tests/Shvlchck.Samples.Tests/Guide` uses all of it, with its data in `gift-story` there: a quest, a chest, a gate and two people who give and take.

## Things in a bag and a chest

`Shvlchck.Inventory` keeps things in grids of squares, such as a bag, a chest, a shelf or what somebody wears. It moves, stacks, halves and sorts them, and never loses one. `Shvlchck.InventoryViews` is a page for it, for the mouse, the keyboard and a gamepad. The first works without the second.

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Inventory/Shvlchck.Inventory.csproj" />
<ProjectReference Include="../../../src/Shvlchck.InventoryViews/Shvlchck.InventoryViews.csproj" />
```

This is a bag with cheese and boots, and a chest. The things and the grids are in a file:

<!-- from tests/Shvlchck.Samples.Tests/Guide/chest-game/inventory.json -->
```json
"things": {
  "cheese": { "name": "Cheese", "about": "It is old, and very good.", "kind": "food", "picture": "cheese.png", "mostInSquare": 5 },
  "boots": { "name": "Boots", "about": "They keep the rain out.", "kind": "clothes", "picture": "boots.png" }
},
"grids": [
  { "name": "bag", "squares": 4, "begins": { "cheese": 7, "boots": 1 } },
  { "name": "chest", "squares": 6 }
]
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/ChestGame.cs -->
```csharp
things = InventoryFile.Load(data, "inventory.json");
grids = things.CreateGrids();
look = InventoryLookFile.Load(data, "bag-page.json", grids.Grids);
bag = things.GetGridNumber("bag");
chest = things.GetGridNumber("chest");
ground = new GroundThings(grids, bag, reach: 0.6f);
```

- **What is in a square** says `grids[place]`: a `ThingStack` with the name and how many. `Count`, `Find` and `GetSquares` look at a whole grid.
- **`Add`, `Move`, `Send`, `Halve`, `Sort`, `Take` and `Remove` give a `MoveAnswer`.** Everything but `Done` says why nothing happened, and then nothing has changed. Look at the answer before you take a price: a full bag gives `NoRoom`.
- **`Send` moves everything or nothing.** Only `Move` fills up a square with the same things and leaves the others where they were.
- **What somebody wears is a grid with `places` instead of `squares`.** Each place says which kinds it `accepts`, and `isNeeded` keeps the last lamp in the hand, so `Remove` cannot take it either. [The bag of Common Ground](../../games/Spaces/src/data/quests-and-things/bag-and-things-to-wear/placeholder_things.json) has one for a hat and boots.
- **What lies on the ground is in `GroundThings`.** Tell its `Step` where the player is. It puts everything within reach into the bag, and `Taken` has what came in this step. What the player put down stays until they went away once, and `WasRefused` says that the bag is full.
- **Save it** with `List()`, and give that to `Load` later. `Load` gives back what found no place: things that a new version of the game does not know any more, and things from a grid that is gone or smaller when all open grids are full. Decide what happens to them, or they are lost. Nothing is put on by itself, also when the place for it is free.
- **`Variant`** of a stack is a word of your own, for things of the same kind that are not equal, such as a hat with a feather. They never share a square.

### The page with the bag

The engine moves the things. Only your game knows what they are good for, whether the chest is near, and where something falls. It says so with `IInventoryGame`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/ChestGame.cs -->
```csharp
/// <summary>Where a thing goes with a single key.</summary>
public int FindGoal(SquarePlace place)
{
    return place.Grid == bag ? chest : bag;
}

/// <summary>Only the game knows what its things are good for.</summary>
public InventoryReply Use(SquarePlace place)
{
    if (grids[place].Thing != "cheese")
    {
        return InventoryReply.Refuse("Nobody can eat this.");
    }

    grids.Remove(place.Grid, "cheese", count: 1);
    eatenCheese++;
    return new InventoryReply(InventoryDeed.Used, "That was good.");
}
```

Make a new `InventoryPage` when the player opens the bag. Step it instead of the game, and close it when `Step` says so:

<!-- from tests/Shvlchck.Samples.Tests/Guide/ChestGame.cs -->
```csharp
if (page.Step(InventoryInput.Read(input)))
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/ChestGame.cs -->
```csharp
Font font = Font.Load(data, "fonts/plain.json", devices.Graphics);
painter = new InventoryPainter(devices.Graphics, look, font, InventoryPainter.LoadPictures(data, devices.Graphics, things));
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/ChestGame.cs -->
```csharp
InventoryHint? hint = page.Told is SquarePlace place ? hints[grids[place].Thing] : null;
painter!.Draw(frame, page, hint);
```

- **The controls have fixed names** in `input.json`: `bag`, `bag-use`, `bag-use-at-mouse`, `bag-send`, `bag-halve`, `bag-sort` and `bag-put-down`, and those of the menus. All of them must be there. Copy them from `tests/Shvlchck.Samples.Tests/Guide/chest-game/input.json`.
- **Where everything is, its colors and its texts** are in a file such as `chest-game/bag-page.json`. With two `layouts`, the page takes the one that fits a wide or a narrow window.
- **`Deed` says what happened in a step**, for a sound: `Moved`, `Used` or `Refused`.
- **The box at the bottom** shows an `InventoryHint` for the square in `Told`: a name, a sentence, and lines with a sign for better and worse. Make each only once, not in every frame.
- To show the player's keys on the buttons, write `{bag-use}` into their texts and give the painter `nameKeys`, such as [`ScreenText.NameControls`](#lines-above-and-below-the-game).
- It has no shop, no weights, and no things that need more than one square.

### Numbers that things and upgrades change

Boots make somebody faster, and a head lamp lights more. `Shvlchck.Numbers` counts all of that in a fixed order, so that it never matters what was put on first. It also chooses upgrades to offer:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Numbers/Shvlchck.Numbers.csproj" />
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/LampNumbers.cs -->
```csharp
private static readonly Dictionary<string, NumberSettings> Numbers = new()
{
    ["light"] = new NumberSettings { Start = 4f, Least = 1f, Most = 12f },
    ["oil"] = new NumberSettings { Start = 60f, Least = 10f, Most = 300f },
};

private static readonly Dictionary<string, UpgradeSettings> Upgrades = new()
{
    ["wider wick"] = new UpgradeSettings { Most = 2, Changes = [new NumberChange { Number = "light", Times = 1.5f }] },
    ["larger tank"] = new UpgradeSettings { Most = 3, Changes = [new NumberChange { Number = "oil", Add = 30f }] },
};

public static UpgradeOffers Offers { get; } = UpgradeOffers.Create(Numbers, Upgrades);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/LampNumbers.cs -->
```csharp
// What is worn has an earlier group than the upgrades, so an upgrade also makes the head lamp better.
NumberSource headLamp = new("head lamp", Group: 0, Count: 1, [new NumberChange { Number = "light", Add = 2f }]);
return Offers.CountNumbers(owned, wearsHeadLamp ? [headLamp] : [])["light"];
```

- Within a group, everything is added first, and then multiplied. `Least` and `Most` come last.
- **`Reasons` of a result** has each source with the number before and after it, for a page that explains it.
- **`Offers.Choose(owned, count, seed)`** gives different upgrades that would really change something now. The same seed offers the same. `FindSteps` says what one of them would change, for its card.
- Without upgrades, `NumberCounter.Count(numbers, sources)` is enough.
- In a game, these records come from a data file, as in `games/Spaces/src/QuestsAndThings/Upgrades`. Then `UpgradesCheck.ThrowIfWrong` finds names that are wrong, with their line.

## Fights and enemies

**Find your kind of game first.** Take the parts of its row, and begin with its place, which [`add`](#take-places-from-common-ground) copies into your game. The last column is what the engine does not have. A game that needs that [stops and asks](Engine-Systems.md#the-rule).

`FightViews` and `MapViews` [draw all of them](#draw-heroes-enemies-and-hearts).

| Your game | Parts | Place to add | Not there |
|---|---|---|---|
| **Run, jump and shoot,** as in Mega Man | `TileMaps`, `Platforming`, `Fights`, `Enemies` · [Run and jump](#run-and-jump), [Fights seen from the side](#fights-seen-from-the-side), [A boss](#waves-and-a-boss) | `fights/from-the-side` | Ladders, enemies that follow through a level, new weapons with other numbers |
| **Run and jump without fights** | `TileMaps`, `Platforming` · [Run and jump](#run-and-jump) | `moving/run-and-jump` | Ladders, swimming, ropes |
| **Stay alive in a crowd,** as in Vampire Survivors | `TileMaps`, `TopDown`, `Fights`, `Enemies` · [Weapons that fire by themselves](#weapons-that-fire-by-themselves), [Waves](#waves-and-a-boss), [Things to pick up](#things-to-pick-up-and-enemies-that-split) | `the-crowd` | Experience and levels |
| **Rounds against waves and a boss,** seen from above | The same, with [moves of the hero](#describe-moves-and-enemies) | `fights/from-above` | |
| **An adventure with fights,** as in Zelda | The same, and `Travel`, `Conversations`, `Finds`, `Quests`, `SavedGames` · [Areas](#go-from-one-area-to-another), [Quests and chests](#quests-doors-keys-and-chests), [A bag](#things-in-a-bag-and-a-chest) | `fights/from-above`, `quests-and-things/quests-keys-and-chests` | Shops |
| **A dungeon that is different each time,** as in Hades | `TileMaps`, `TopDown`, `Fights`, `Enemies`, `LevelPlans`, `MapRooms`, `JointedFigures`, `Inventory`, `Numbers`, `Traps` · [Rooms in 3D](#rooms-in-3d), [Upgrades](#numbers-that-things-and-upgrades-change) | `fights/in-a-3d-room`, `levels/levels-that-change` | Shops, experience |
| **Talk and explore, without fights** | `TileMaps`, `TopDown`, `Conversations`, `Finds`, `Quests`, `SavedGames` · [Talk to people](#talk-to-people), [Quests and chests](#quests-doors-keys-and-chests), [A bag](#things-in-a-bag-and-a-chest) | `story/talking`, `quests-and-things/quests-keys-and-chests` | Shops |
| **Battles in turns on a map,** as in Fire Emblem | `Battles`, `BattleViews` · [Battles in turns](#battles-in-turns) | `fights/on-a-grid` | Hit chances, cover, levels of a character |
| **A role-playing game with a party in a row,** as in the first Final Fantasy | | | Battles without a map, a party, experience, shops |
| **Beat up one after the other in a street,** as in Streets of Rage | | | Walking into the depth of a street seen from the side |
| **Two players who fight each other** | | | A gamepad for each player |

- **Best results, music and a manual** go with every row: [a list of the best results](#a-list-of-the-best-results), [music that follows the game](#music-that-follows-the-game) and [the manual inside the game](#the-manual-inside-the-game).
- **When two rows fit,** add the places of both, and begin with the one that has the harder part. [Put them together](#take-places-from-common-ground) as step 5 says.
- **A game that is in no row** may still work. Look for each of its systems in [the list](Engine-Systems.md#systems-that-the-engine-has).

**How much code is it?** The small games of this guide are whole games with drawing, which the tests build and play. They show what a game needs for itself when the engine does the rest:

| Small game | What is in it | Lines of C# |
|---|---|---|
| `MeadowGame.cs`, `MeadowFile.cs` | From above: a swing, and enemies with a mind | 234 |
| `RoundGame.cs` | From above: a weapon that fires by itself, waves, a boss, things to pick up | 220 |
| `RatGame.cs`, `RatFile.cs`, `RatPicture.cs` | From above with pictures of the library: a smith who swings, rats, a toad that spits, a boss with a bar, and hearts | 278 |
| `RidgeGame.cs`, `RidgeFile.cs` | From the side: running, jumping, throwing, and a beetle | 217 |
| `BarnGame.cs`, `BarnFile.cs` | A battle in turns with pictures and sounds, which plays by itself | 116 |
| `GateGame.cs` | A battle in turns against the computer | 200 |
| `ChestGame.cs` | A bag and a chest with a page | 108 |
| `RobotGame.cs` | A room in 3D, and somebody with joints who walks in it | 112 |
| `CellarStory.cs` | A chest, a key, a door and a quest, without pictures | 90 |
| `GiftStory.cs` | Two people who give and take, a chest, a gate and the page with the quests, without pictures | 106 |
| `BearGame.cs` | Music that follows the game, and a list of the best results | 120 |

They are in `tests/Shvlchck.Samples.Tests/Guide`. A whole game also has a title screen, settings, pictures, sounds and texts. Three that AI models made in this way, [one with a fight, one with cards and one with a truck](../dev/systems/New-Games.md#the-trial), have 1,200 to 1,500 lines each, without empty ones and comments. What draws a map, everybody on it, hearts and the bar of a boss is in the engine. When your own code gets much longer than that, look for a part of the engine that you missed.

### The three parts

These are for every game in which somebody is hit:

| Part | What it does |
|---|---|
| `Shvlchck.Fights` | Health, sides, swings, rolls and other moves from a file, areas that hit, warnings, shots, clouds, pushes, a short freeze after a hit, and [weapons that fire by themselves](#weapons-that-fire-by-themselves). It works from above and from the side |
| `Shvlchck.Enemies` | Enemies from a file. Seen from above, they go around walls and make room for each other. Some always come, up to several hundred at once. Others notice somebody, warn, attack and give up. [Seen from the side](#fights-seen-from-the-side), they walk to and fro, hop, fly or stand and shoot. It also has [waves, bosses with stages](#waves-and-a-boss) and [things to pick up](#things-to-pick-up-and-enemies-that-split) |
| `Shvlchck.FightViews` | Draws warnings on the ground, and [the boxes of a fight](#see-the-boxes-of-a-fight) while you make the game |

Each needs a line in the `.csproj` file. Enemies also need `Shvlchck.TileMaps` and `Shvlchck.TopDown`:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Enemies/Shvlchck.Enemies.csproj" />
```

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Fights/Shvlchck.Fights.csproj" />
```

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.FightViews/Shvlchck.FightViews.csproj" />
```

The next examples are parts of a small game, in which somebody fights rats and a boar on a meadow. Its code is in `MeadowGame.cs` and `MeadowFile.cs` in `tests/Shvlchck.Samples.Tests/Guide`, and its data in the folder `meadow-game` there.

### Describe moves and enemies

To follow one arrow from the key to the hit, open [the moves of the fight seen from above](../../games/Spaces/src/data/fights/from-above/placeholder_moves.json). Press K in that fight. In `moves`, the move `arrow` winds up, shoots and rests. The middle step names the shot. Look it up under `shots`, where `tilesPerSecond` is its speed and `tiles` is how far it can go. In your own copy, change the speed from 18 to 9 and try again. Leave `tiles` at 12 to keep the same reach.

**A move is a row of parts, one after the other.** Everything that somebody does in a fight is a move, such as a swing or a roll. This is `moves.json`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/meadow-game/moves.json -->
```json
{
  "$schema": "../../../../schemas/moves.schema.json",
  "formatVersion": 1,
  "moves": {
    "swing": [
      { "kind": "windUp", "seconds": 0.05, "speedShare": 0.35 },
      {
        "kind": "strike", "seconds": 0.15, "speedShare": 0.35, "damage": 1, "freezeSeconds": 0.05,
        "area": { "shape": "slice", "tiles": 1.5, "degrees": 180 },
        "push": { "tiles": 1.4, "seconds": 0.2 }
      },
      { "kind": "rest", "seconds": 0.1, "speedShare": 0.35 }
    ],
    "charge": [
      { "kind": "warn", "seconds": 0.8, "stopsAimingBefore": 0.25 },
      {
        "kind": "dash", "seconds": 0.9, "tiles": 6, "damage": 1, "atWall": "stunned",
        "push": { "tiles": 2, "seconds": 0.25 }
      },
      { "kind": "rest", "seconds": 0.7 }
    ],
    "stunned": [{ "kind": "rest", "seconds": 1.6 }]
  }
}
```

| `kind` | What happens |
|---|---|
| `windUp` | Getting ready. Nothing hits yet |
| `warn` | The same for an enemy, but the player can see [what it will hit](#show-the-warnings). It turns toward its target until `stopsAimingBefore` seconds before its end. That is the time to step aside |
| `strike` | The `area` hits everybody of the other side in it, each once. `push` throws them back, and `freezeSeconds` lets everybody stand still for a moment, which makes a hit feel strong |
| `dash` | Goes `tiles` far in the direction that the fighter aims. With `damage` it hurts whoever is in the way, and during `safeSeconds` nothing can hit the one who dashes, as in a roll. `atWall` names the move that follows when it runs into a wall |
| `shoot` | Lets a `shot` fly, or several: `count` of them, spread over `degrees`. 360 is a ring |
| `leave` | Leaves a `cloud` on the ground |
| `rest` | Standing or walking until the next move can begin. `next` names a move that follows when the player presses again in time, for several blows in a row. `isOpen` makes a moment in which an enemy with `onlyHitWhenOpen` can be hit |

The parts `call` and `own` are [for bosses](#waves-and-a-boss), and `jump` is for a view [from the side](#fights-seen-from-the-side).

- **Areas** are a `circle` around the fighter, a `slice` ahead with `degrees`, a `strip` ahead, a `box` ahead for a view from the side, or the `body`.
- **`speedShare`** is how fast the fighter can walk during a part. 0 is standing still.
- **`stopsFor`** lists the moves that can cut a part short, such as `"stopsFor": ["roll"]`.

**Shots and clouds** have lists of their own in `moves.json`. This is a toad that spits:

<!-- from tests/Shvlchck.Samples.Tests/Guide/rat-game/moves.json -->
```json
"spit": { "tilesPerSecond": 5.5, "tiles": 8, "size": 0.35, "damage": 1, "push": { "tiles": 0.8, "seconds": 0.15 }, "canBeSweptAway": true }
```

- **A shot** under `shots` ends at walls, after its `tiles`, or when it hits. With `canBeSweptAway`, a `strike` of the other side removes it. `turnsDegreesPerSecond` lets it follow somebody, and `leaves` names a cloud that it leaves where it ends.
- **A cloud** under `clouds` grows for `secondsToGrow` and hurts nobody meanwhile. Then it hurts for `seconds`, again and again after `secondsBetweenHits`. When there are more than `mostAtOnce`, the oldest goes away.

`enemies.json` has every kind of enemy:

<!-- from tests/Shvlchck.Samples.Tests/Guide/meadow-game/enemies.json -->
```json
{
  "$schema": "../../../../schemas/enemies.schema.json",
  "formatVersion": 1,
  "makesRoom": { "tilesApart": 0.1, "tilesPerSecond": 2.5 },
  "enemies": {
    "rat": {
      "health": 2,
      "box": { "tilesWide": 0.6, "tilesHigh": 0.4 },
      "goes": { "kind": "walk", "tilesPerSecond": 3, "varies": 0.1, "secondsToFullSpeed": 0.1 },
      "whenHit": { "dazedSeconds": 0.4, "stopsMove": true },
      "beatenSeconds": 0.4
    },
    "boar": {
      "health": 4,
      "box": { "tilesWide": 0.9, "tilesHigh": 0.6 },
      "goes": { "kind": "walk", "tilesPerSecond": 2.4, "secondsToFullSpeed": 0.25 },
      "before": { "kind": "stroll", "tiles": 1, "secondsOfRest": { "least": 1, "most": 3 } },
      "notices": { "withinTiles": 5, "givesUpBeyondTiles": 9 },
      "waitsAtTiles": 3.5,
      "attacks": [{ "move": "charge", "withinTiles": 4.4 }],
      "secondsBetweenAttacks": { "least": 0.6, "most": 1.6 },
      "whenHit": { "dazedSeconds": 0.25, "stopsMove": false, "pushShare": 0.4 },
      "beatenSeconds": 0.4
    }
  }
}
```

The rat always comes and does nothing else. The boar has a mind:

| Entry | What it decides |
|---|---|
| `before` | What it does at home until it notices somebody: `stroll` or `stand` |
| `notices` | How far it sees, and never through walls. Beyond `givesUpBeyondTiles` it goes home. Without `notices`, it always follows and never gives up. A hit wakes it from any distance |
| `waitsAtTiles` | At which distance it waits until it is its turn |
| `attacks` | Its moves, and from which distance each can begin. Make it a little less than the move reaches |
| `secondsBetweenAttacks` | How long it waits between two attacks. It is different each time |
| `mostAttackersAtOnce` | How many of its kind attack at the same time. The same entry of the whole file counts for all kinds together |

Every entry can be left out, so an enemy can also notice somebody without attacking, or attack without ever giving up.

- **`varies`** makes some a little faster than others, so that a crowd does not look like one block.
- **`makesRoom`** is how far apart they stand, and how fast they make room.
- **`whenHit`** says how long somebody is `dazedSeconds`, whether a hit `stopsMove`, and optionally how much of a push counts, in `pushShare`, and how long nothing else can hit, in `safeSeconds`. Give a hero `safeSeconds`, because a crowd would hit without a pause otherwise.

The player's fighter has the same numbers, as a `FighterSettings` in a file of your game. `rememberSeconds` is how long a press counts that came a little too early.

### Let them fight

Read the files once:

<!-- from tests/Shvlchck.Samples.Tests/Guide/MeadowGame.cs -->
```csharp
moves = MovesFile.Load(start.Data, "moves.json");
kinds = EnemiesFile.Load(start.Data, "enemies.json", moves);
```

Then make the fight from them. When the hero was beaten, make it again:

<!-- from tests/Shvlchck.Samples.Tests/Guide/MeadowGame.cs -->
```csharp
// The fight asks the map, so that nobody hits through a wall.
fight = new Fight(StepsPerSecond, map.IsLineFree);
enemies = new EnemyGroup(fight, kinds, map, random, StepsPerSecond);

Vector2 feet = map.Marks.Single(mark => mark.Name == "hero").BottomCenter;
Vector2 body = new(file.Walk.Box.TilesWide, file.Walk.Box.TilesHigh);
walker = new Walker(map, file.Walk, feet, StepsPerSecond);
hero = fight.Add(FightSide.Players, file.Hero, moves, body, feet, "hero");

// The other marks have the names of the enemies in enemies.json.
foreach (TileMark mark in map.Marks.Where(mark => mark.Name != "hero"))
{
    enemies.Add(mark.Name, mark.BottomCenter);
}
```

A hero who comes from another room with fewer hearts gets them with `health`: `fight.Add(..., "hero", health: 3)`.

**The home of an enemy** is where you bring it in.

Every step has the same order: say what everybody wishes, begin the step, move everybody, and end the step:

<!-- from tests/Shvlchck.Samples.Tests/Guide/MeadowGame.cs -->
```csharp
// Wishes come first. The fight keeps them for a moment, also while everybody stands still after a hit.
if (way != Vector2.Zero)
{
    hero.TurnTo(way);
}

if (input.WasPressed("swing"))
{
    hero.Wish("swing");
}

if (!fight.BeginStep())
{
    return;
}

if (hero.IsGone)
{
    BeginFight();
    return;
}

MoveHero(way);
enemies.Step(hero);
fight.EndStep();
CountBeatenRats();
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/MeadowGame.cs -->
```csharp
private void MoveHero(Vector2 way)
{
    if (hero.IsCarried)
    {
        // A push or a dash carries the hero. The walker still stops at walls.
        walker.Glide(hero.Velocity);
    }
    else
    {
        walker.StepWithoutTurning(way, hero.SpeedShare);
    }

    hero.MoveTo(walker.Feet);
}
```

- **`BeginStep` is false while everybody stands still after a hit.** Leave out the rest of the step then, but go on taking the player's wishes.
- **`EndStep` finds out who was hit.** `fight.Events` then has what happened in this step: moves and parts that began, hits, and who was beaten. Use it for sounds, effects and points:

<!-- from tests/Shvlchck.Samples.Tests/Guide/MeadowGame.cs -->
```csharp
foreach (FightEvent happened in fight.Events)
{
    if (happened.Kind == FightEventKind.Beaten && happened.Fighter.Name == "rat")
    {
        beatenRats++;
    }
}
```

- **Which enemy** it was says `FightEvent.Fighter.Name`. `Enemy.HasJustNoticed` and `HasJustGivenUp` are true for one step, such as for a sound. `EnemyGroup.IsAnyoneFollowing` says whether anybody is after the hero, such as for the music.
- **How somebody looks** follows from the fighter: `Move`, `Part`, `PartProgress`, `Aim`, `IsDazed`, `IsSafe` and `BeatenProgress`. Draw them between `PreviousFeet` and `Feet` with `frame.Blend`.
- **After `Gone`, do not keep a `Fighter`.** The fight uses the object again for the next one. When something of yours belongs to a fighter, remember its `Number`.
- **Without a map,** leave out `map.IsLineFree` and give `null` to `EnemyGroup`. Everybody goes straight then.
- **When a wall comes or goes,** call `enemies.UpdateAfterMapChange()`.
- **To put an enemy somewhere else at once,** such as one that digs itself in and comes up elsewhere, or one that a moving wall pushes, call `enemies.TryMoveTo(enemy, feet)`. It gives false when a wall is there, and the enemy stays. Do it while a part with `isHidden` goes on, or everybody sees the jump.
- **The fight freezes, and not the effects.** If your game also uses `EffectFeel` for [strong hits](#make-a-hit-feel-strong), set its `CanFreeze` to false, and let it do only the shaking and the vibration.
- **How many:** 300 rats take about 0.4 milliseconds of a step on a fast computer, and 2,400 about 5. Enemies without a mind do not pay for those who have one.

### Waves and a boss

A round is a row of waves, often with a boss at the end. The next examples are parts of another small game in the same meadow: rats come through the corners, and then an old boar. Its code is in `RoundGame.cs` in `tests/Shvlchck.Samples.Tests/Guide`, and its data in the folder `round-game` there.

This is `waves.json`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/round-game/waves.json -->
```json
{
  "$schema": "../../../../schemas/waves.schema.json",
  "formatVersion": 1,
  "tilesFromHero": 5,
  "difficulties": {
    "easy": { "howMany": 0.6, "howFast": 0.8, "tempo": 0.85 },
    "normal": { "howMany": 1, "howFast": 1, "tempo": 1 }
  },
  "waves": [
    {
      "begins": { "kind": "afterSeconds", "seconds": 1 },
      "comes": [{ "enemy": "rat", "count": 5, "overSeconds": 4, "from": { "kind": "marks", "mark": "gate" } }]
    },
    {
      "begins": { "kind": "whenBeaten", "seconds": 2 },
      "comes": [{ "enemy": "old-boar", "count": 1, "from": { "kind": "marks", "mark": "den" } }]
    }
  ]
}
```

| Entry | What it decides |
|---|---|
| `begins` | `afterSeconds` counts from the beginning of the wave before, even when some of it are left. `whenBeaten` waits until nobody is left |
| `comes` | Who comes, how many, and over how many seconds. `afterSeconds` lets some of them come later |
| `from` | `marks` are places in the map. `edges` are just outside of what the camera shows |
| `tilesFromHero` | Nobody appears closer to the hero than this, and never in a wall |
| `difficulties` | How many come, how fast they come, and how fast everybody moves and attacks. The names are yours. Somebody who comes alone, such as a boss, always comes alone |

Read the file after the enemies, and make the waves together with the fight:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RoundGame.cs -->
```csharp
waveFile = WavesFile.Load(start.Data, "waves.json", kinds, map);
weapons = WeaponsFile.Load(start.Data, "weapons.json", moves);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/RoundGame.cs -->
```csharp
waves = new EnemyWaves(enemies, waveFile, random, StepsPerSecond, "normal");
```

In a step, the waves come right before the enemies:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RoundGame.cs -->
```csharp
MoveHero(way);
waves.Step(hero);
enemies.Step(hero);
PickUpHearts();
fight.EndStep();
```

- **`Number`, `Count` and `RemainingCount`** are for a line such as "Wave 2 of 6". `HasJustBegun` is true for one step, such as for a sound, and `AreOver` when everybody of the last wave is beaten.
- **With `edges`,** call `waves.SetView` whenever the camera moves.
- **Every wave ends.** Whoever finds no way to the hero for a while is taken away and comes again somewhere else. Those whom a boss called, and those into which somebody split, belong to the wave too.

**A boss is an enemy with `stages`** instead of `health` and `attacks`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/round-game/enemies.json -->
```json
"old-boar": {
  "box": { "tilesWide": 1.4, "tilesHigh": 0.9 },
  "goes": { "kind": "walk", "tilesPerSecond": 2, "secondsToFullSpeed": 0.25 },
  "waitsAtTiles": 4,
  "onlyHitWhenOpen": true,
  "whenHit": { "dazedSeconds": 0, "stopsMove": false },
  "beatenSeconds": 1,
  "stages": [
    { "health": 6, "moves": ["charge"], "secondsBetweenMoves": 1.2 },
    { "health": 8, "beginsWith": "snort", "moves": ["call-rats", "charge", "charge"], "secondsBetweenMoves": 0.8, "tempo": 1.25 }
  ]
}
```

- **`moves`** come one after the other and then from the beginning, so the player can learn them. With `picksByChance`, chance chooses.
- **`onlyHitWhenOpen`** lets blows bounce off until a `rest` with `isOpen`. Here that is the move `stunned`, which follows when the charge ends at a wall. Every stage needs such a moment, or the file is refused.
- **`tempo`** makes warnings, dashes and pauses faster. No warning gets shorter than 0.4 seconds, and no open rest gets shorter at all. `enemies.Tempo` does the same for everybody.
- **`beginsWith`** is a move with which a stage begins, such as a roar.
- **For a bar of health,** use `Fighter.Stage`, `StageCount`, `Health` and `MostHealth`. The last two are those of the stage.
- **A box wider than 0.95 tiles** goes straight to the hero and finds no way around walls, so give it open ground.

Two parts of a move are made for bosses. This one calls three rats, but only while there are fewer than six:

<!-- from tests/Shvlchck.Samples.Tests/Guide/round-game/moves.json -->
```json
"call-rats": [
  { "kind": "warn", "seconds": 0.8 },
  { "kind": "call", "seconds": 0.4, "enemy": "rat", "count": 3, "mostAlive": 6 },
  { "kind": "rest", "seconds": 1 }
]
```

- **`own`** is for something that only your game knows, such as walls that close in: `{ "kind": "own", "name": "push-walls", "seconds": 2 }`. While `fighter.Part` is an `OwnPart` with that name, your game does it, and `PartProgress` says how much of it is over.
- **`fighter.Interrupt("stuck")`** begins a move from outside, such as when a boss dashes into a hole. List such moves in `gameBegins` of the enemy.

### Things to pick up, and enemies that split

A beaten enemy can leave something. The file says what lies there and how it flies to the hero, and your game says what it does. These are the entry `things` of `enemies.json`, and one of the rat:

<!-- from tests/Shvlchck.Samples.Tests/Guide/round-game/enemies.json -->
```json
"things": { "heart": { "fliesWithinTiles": 1.5, "tilesPerSecond": 8, "seconds": 15 } },
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/round-game/enemies.json -->
```json
"leaves": { "thing": "heart", "chance": 0.2 }
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/RoundGame.cs -->
```csharp
foreach (DroppedThing thing in enemies.PickedUp)
{
    // The engine knows only the name. What a heart does is a rule of the game.
    if (thing.Name == "heart")
    {
        hero.Heal(1);
    }
}
```

- **`enemies.Things`** has everything that lies there, for drawing. `TimeLeft` lets something blink before it goes away.
- **`enemies.Drop("heart", place)`** puts something there from your code, such as out of a crate.
- **`"splitsInto": { "enemy": "clod", "count": 3 }`** in the entry of an enemy lets it become three others when it is beaten.
- **Things cannot be kept.** That would be an inventory, which [is missing](Engine-Systems.md#systems-that-are-missing).

### Weapons that fire by themselves

A weapon runs a move beside whatever the fighter does, again and again. This is `weapons.json`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/round-game/weapons.json -->
```json
{
  "$schema": "../../../../schemas/weapons.schema.json",
  "formatVersion": 1,
  "weapons": {
    "sling": { "move": "fling", "secondsBetweenAttacks": 1.2, "aims": "nearest" }
  }
}
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/RoundGame.cs -->
```csharp
// The sling fires by itself, whatever the hero does meanwhile.
fight.AddWeapon(hero, weapons, "sling");
```

- **`aims`** is `nearest`, which waits while nobody is there, `ahead`, or `nowhere` for a circle around the fighter.
- **One fighter can have several weapons,** and `RemoveWeapon` takes one away. `fight.Weapons` has them all, for drawing.
- **The move** can have every part except `dash`, `jump`, `call` and `own`.
- **Its numbers do not change while the game runs.** For a better weapon, put a second one into the file, such as `sling-2`, and exchange them.
- **Somebody can change in the middle of a fight,** such as a hero who puts on heavy boots: `fight.Change(hero, settings, moves)` gives other settings and other moves. A move that goes on ends as it began. New health is empty until something heals it. A boss with stages cannot change.
- **A single shot or cloud without a move** is `fight.SendShot(hero, moves, "stone", place, direction)` or `fight.LeaveCloud(hero, moves, "fire", place)`. Both take their settings from the `moves.json` that is given, and work only between `BeginStep` and `EndStep`. Use them for what happens beside a move, such as fire that a roll leaves behind. Nothing warns of them, so do not send them at the player.

### Fights seen from the side

Moves, hits, warnings and `EnemyGroup` work the same way from the side. This is what differs. The examples are parts of a small game with a hero who runs, jumps and throws stones at a beetle. Its code is in `RidgeGame.cs` and `RidgeFile.cs` in `tests/Shvlchck.Samples.Tests/Guide`, and its data in the folder `ridge-game` there. `RidgePicture.cs` draws the same game with [pictures of the library](#draw-heroes-enemies-and-hearts).

**Say that the fight is seen from the side.** Everything else follows from that. An `enemies.json` for the other view is refused:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RidgeGame.cs -->
```csharp
fight = new Fight(StepsPerSecond, map.IsLineFree, isSeenFromTheSide: true);
enemies = new EnemyGroup(fight, kinds, map, random, StepsPerSecond);
```

The hero is a [`PlatformerCharacter`](#run-and-jump). **Always say whether they stand on the ground:**

<!-- from tests/Shvlchck.Samples.Tests/Guide/RidgeGame.cs -->
```csharp
private void MoveHero(PlatformerInput wish)
{
    if (hero.IsCarried)
    {
        // A push or a dash carries the hero. Walls and the ground still stop them.
        character.Glide(hero.Velocity);
    }
    else
    {
        // Without control the hero still falls, and comes to a stop.
        character.Step(hero.IsDazed || hero.IsBeaten ? default : wish, hero.SpeedShare);
    }

    hero.MoveTo(character.Feet, character.IsOnGround);
}
```

After `EndStep`, let the hero bounce who jumped on somebody:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RidgeGame.cs -->
```csharp
if (hero.BounceTilesHigh > 0f)
{
    // The hero jumped on somebody in this step, and goes up again.
    character.Throw(hero.BounceTilesHigh, character.Velocity.X);
}
```

An enemy goes in one of four ways. This one walks to and fro:

<!-- from tests/Shvlchck.Samples.Tests/Guide/ridge-game/enemies.json -->
```json
"beetle": {
  "health": 2,
  "box": { "tilesWide": 0.8, "tilesHigh": 0.6 },
  "goes": { "kind": "patrol", "tilesPerSecond": 1.5, "secondsToTurn": 0.3 },
  "touch": { "damage": 1, "push": { "tiles": 1.5, "seconds": 0.3 } },
  "canBeJumpedOn": true,
  "whenHit": { "dazedSeconds": 0.3, "stopsMove": true },
  "beatenSeconds": 0.4
}
```

| `goes` | What it does |
|---|---|
| `patrol` | Walks to and fro, and turns at walls and edges |
| `hop` | Sits, crouches and hops, `hopsOneWay` times to each side. It never hops into a wall or a pit |
| `fly` | Flies around its home in waves. The level must leave room for the whole way |
| `stand` | Stays where it is. With `notices` and `attacks` it can shoot |

- **`touch`** hurts whoever touches the body. Without it, a touch never hurts. It works from above too.
- **`canBeJumpedOn`** lets a hero with `jumpsOn` jump on it, such as `"jumpsOn": { "damage": 1, "bounceTilesHigh": 1.4 }`. It counts only while falling and from above.
- **`notices`, `attacks`, `mostAttackersAtOnce` and giving up** work as from above. Between two attacks an enemy goes on as `goes` says. Nobody follows the hero through the level, so `before`, `waitsAtTiles` and `makesRoom` are mistakes here.
- **Which picture** fits says `Enemy.Posture`, with `Enemy.FacesRight`.

Two things are new in `moves.json`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/ridge-game/moves.json -->
```json
"throw": [
  { "kind": "shoot", "seconds": 0.05, "shot": "stone", "tilesUp": 0.5, "speedShare": 1 },
  { "kind": "rest", "seconds": 0.2, "speedShare": 1 }
]
```

- **`tilesUp`** is how high above the feet a shot begins. Without it, it is the middle of the body, and the shot of a tall hero flies over a low beetle.
- **The part `jump`** leaves the ground, `tilesHigh` and `tiles` far, such as for the leap of an enemy. With `damage` it hurts whoever is in the way. The next part begins on landing. With `landsAtTarget` instead of `tiles`, it lands where the target stood.
- **A move goes on in the air and when somebody lands.** Only `jump` ends there. In the air, `speedShare` slows nobody down, so a jump gets as far as without the throw.
- **A push** goes to the side and throws somebody up as well, a third of its `tiles` or as high as its `tilesHigh` says.

**Spikes, pits and places to begin again.** Something that only hurts, such as spikes or a saw, is an enemy that stands, hurts by `touch` and is never beaten:

<!-- from tests/Shvlchck.Samples.Tests/Guide/ridge-game/enemies.json -->
```json
"spikes": {
  "health": 1000000,
  "box": { "tilesWide": 0.9, "tilesHigh": 0.5 },
  "goes": { "kind": "stand" },
  "touch": { "damage": 1, "push": { "tiles": 0.3, "seconds": 0.15 } },
  "whenHit": { "dazedSeconds": 0, "stopsMove": false, "pushShare": 0 },
  "beatenSeconds": 0.4
}
```

- **Make a gap with spikes shallow,** so that the hero can jump out again.
- **A `PlatformerCharacter` cannot be put somewhere else.** To begin again at a place after a fall or a lost fight, make a new one there, and a new fight for it. Where that place is, and when it counts, is a rule of your game.
- **Only hits take health.** The game cannot take a heart away by its own word, such as for a fall into a pit.

### Draw heroes, enemies and hearts

`Shvlchck.FightViews` draws a fight from the pictures that your game names, and `Shvlchck.MapViews` the ground below it:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.FightViews/Shvlchck.FightViews.csproj" />
```

<!-- from games/Blank/src/Blank.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.MapViews/Shvlchck.MapViews.csproj" />
```

The next examples are parts of a small fight with pictures of the library: a smith with a hammer, rats, a toad and a boar. Its code is in `RatGame.cs`, `RatFile.cs` and `RatPicture.cs` in `tests/Shvlchck.Samples.Tests/Guide`, and its data in the folder `rat-game` there. These are the fields of its picture:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RatPicture.cs -->
```csharp
private readonly MapGround ground;
private readonly HeroPicture smith;
private readonly EnemyPictures enemies;
private readonly FightPicture standing;
private readonly AttackPicture attacks;
private readonly HeartsPicture hearts;
private readonly BossBar bossBar;
```

Each gets its part of a data file, here `look.json`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RatPicture.cs -->
```csharp
RatLook look = data.Read(RatLook.FileName, RatLook.Format);
ground = MapGround.Load(data, "ground.json", game.Map, graphics);
smith = new HeroPicture(data, look.Smith, game.Moves, graphics, stepsPerSecond, RatGame.Swing);
enemies = new EnemyPictures(data, look.Enemies, RatLook.FileName, look.SecondsOfWhite, graphics, stepsPerSecond);
standing = new FightPicture(ground, smith, enemies);
attacks = new AttackPicture(look.Attacks, RatLook.FileName);
hearts = HeartsPicture.Load(data, "hearts.json", graphics);
bossBar = BossBar.Load(data, "boss-bar.json", graphics);
```

In each step, tell them what happened:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RatPicture.cs -->
```csharp
smith.Step(game.Smith);

foreach (Enemy enemy in game.Enemies.All)
{
    enemies.Step(enemy);
}
```

In `Draw`, the order of the lines is the order in the picture:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RatPicture.cs -->
```csharp
standing.Draw(frame, view, game.Smith, game.Enemies.All, blend);
attacks.Draw(frame, game.Fight, blend);
hearts.DrawOnGround(frame, game.Enemies.Things, blend);

// What is not on the map comes last.
hearts.Draw(frame, game.Smith.Health, game.Smith.MostHealth);
bossBar.Draw(frame, game.Enemies);
```

| Part | What it draws |
|---|---|
| `HeroPicture`, `EnemyPictures` | Everybody seen from above: walking, each move, white for a moment after a hit, and fading when beaten |
| `FightPicture` | The ground, things and everybody, sorted by who stands farther down |
| `SideHeroPicture`, `SideEnemyPictures` | The same from the side. `SideGround` of `Shvlchck.MapViews` draws the level, and `FarPicture.LoadAll` what is behind it |
| `AttackPicture` | Warnings, swings, shots and clouds, from both views |
| `HeartsPicture` | The hearts of the hero, from `hearts.json`, and hearts that lie on the ground. In a 3D world, `ToWorld` says where a place of the map is |
| `BossBar` | The health of the boss who is after the hero, from `boss-bar.json` |
| `FightSounds` | The sounds of a fight: swings, warnings, hits, and somebody who was beaten |

`RidgePicture.cs` beside it draws a fight seen from the side. `look.json` in `rat-game` and in `ridge-pictures` says what everybody looks like. Every name of an animation that a file asks for and the pictures do not have is a mistake with its file, found when the game loads.

**When a picture calls its movements something else,** nothing has to be drawn again. Write a file with animations of your own beside `look.json`. It names the same picture and the same cells, with the names that the fight asks for. `smith-fight.json` in `rat-game` does that for the smith of the library: `stand`, `walk`, `run`, `swing`, `hurt` and `beaten`, each with `-down`, `-right`, `-up` and `-left`.

**`FightPicture` sorts only the hero, the enemies and the things on the map.** For a fight with other people in it, sort everybody yourself with [`MapOrder`](#draw-a-map-seen-from-above), and draw each with `HeroPicture`, `EnemyPictures` or `WalkingPicture`.

### A crowd, and enemies with a home

Not every fight comes in [waves](#waves-and-a-boss). `EnemyCrowd` keeps as many enemies on the map as the player wants, and `EnemyHomes` lets some live at a place and come back after a while. Both need marks in the map:

<!-- from games/Spaces/src/data/the-crowd/placeholder_crowd.json -->
```json
"crowd": { "enemy": "small-red-block", "sizes": [300, 600, 1000], "arrivesAt": "new", "tilesFromHero": 8, "arriveInSecond": 60 },
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/rat-game/rats.json -->
```json
"homes": { "kinds": ["rat", "toad", "old-boar"], "secondsUntilNew": 12, "tilesFromHero": 5 },
```

<!-- from games/Spaces/src/Fights/FromAbove/FightFromAboveSpace.cs -->
```csharp
homes.Step(Enemies, Player.Feet);
```

<!-- from games/Spaces/src/TheCrowd/CrowdSpace.cs -->
```csharp
crowd.Step(Fight, Enemies, Player.Feet, WantedCount);
```

- **`FillAll` and `FillAtOnce`** put everybody on the map when a fight begins.
- **Nobody appears close to the hero.** `tilesFromHero` says how far away. When no such place is free, nobody comes in that step.
- **The marks of a home are the names of the enemies** in `kinds`.

### Change a fight while it goes on

A larger game changes more in its fights than numbers in a file. The dungeon game `games/prototypes/ActionRoguelite` needed these, and every game can use them:

| What the game wants | What does it |
|---|---|
| A hero with fewer hearts than `health` says, such as one who comes from the room before | `fight.Add(…, health: 3)` |
| Other numbers for a hero or a weapon in the middle of a game, such as after an upgrade | `fight.Change` |
| A shot, or a cloud on the ground, that nobody's move describes | `fight.SendShot`, `fight.LeaveCloud` |
| Somebody moved by the game and not by a move, such as by a wall that pushes | `enemies.TryMoveTo`. It says whether there was room |
| What a part of a move is, for a tool or a page | `KindName` of a `MovePart`, such as `warn` |
| Hearts, numbers and bars above somebody in 3D | `ToWorld` of `HeartsPicture`, such as `RoomShapes.ToWorld` |
| Warnings on the ground in 3D | [`AttackSigns`](#warnings-on-the-ground-in-3d) |

`fight.Change` keeps the health that somebody has, up to the new most. [`Shvlchck.Numbers`](#numbers-that-things-and-upgrades-change) can count the new numbers.

### Show the warnings

**Every attack of an enemy needs a `warn`,** or the player cannot avoid it. The file counts one without it as a mistake, unless the attack says `"comesWithoutWarning": true`. `FindWarnedAreas` gives exactly the areas that will hit, up to the next wall, and `HitAreaPainting` turns them into something to draw:

<!-- from tests/Shvlchck.Samples.Tests/Guide/MeadowGame.cs -->
```csharp
private void DrawWarning(Frame frame, Fighter fighter)
{
    // The list is empty when the fighter does not warn.
    fight.FindWarnedAreas(fighter, warnedAreas);

    foreach (HitArea area in warnedAreas)
    {
        // The area fills until the attack begins.
        Color orange = new(1f, 0.35f, 0.1f);
        frame.Draw(HitAreaPainting.Create(area) with { Color = orange, HotColor = orange, Heat = 1f, Detail = fighter.PartProgress });
    }
}
```

- **Draw them below everybody,** so that they lie on the ground. In a 3D world, lay a `Ribbon`, a `Painting` or a `MeshInstance` a hair above the ground and set `IsBelowOthers = true`. It then covers the ground and is covered by everybody, whatever is nearer to the camera.
- **A shot that follows somebody** is shown as if it flew straight.
- **A leap from the side** gives many small pieces of its way and then the place where it lands. The pieces have `IsWayOfJump` and cover each other, so draw a dot for each and only the last area as a whole. `AttackPicture` [does it for you](#draw-heroes-enemies-and-hearts).
- **What hits right now** says `Fight.FindHitArea`, and `fight.Shots` and `fight.Clouds` have the rest. Draw a shot between `PreviousPlace` and `Place`.

### See the boxes of a fight

While you make a game, look at what the rules see. `FightView` draws it above the picture of any game with a fight, and needs two lines. The first is where the game begins, the second at the end of `Draw`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/MeadowGame.cs -->
```csharp
boxes = start.ShowsBoxes ? new FightView() : null;
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/MeadowGame.cs -->
```csharp
boxes?.Draw(frame, fight);
```

Start the game with `--show-boxes`, or give that to [the run command](Command-Line.md#run) to see it in screenshots:

```sh
dotnet run --project games/Spaces/src -- fights/from-above --show-boxes
```

| Color | What it is |
|---|---|
| Yellow | The player |
| Purple | An enemy |
| Light blue | Somebody whom nothing can hit now |
| Orange | What a warning will hit. It fills until the attack begins |
| Red | What hits right now, and the body of somebody whose touch hurts |
| Green | Something to pick up, and from how far away it flies to the player |

Dots above somebody show which stage they are in. For things and waves, add two more lines. The second draws the circle of dots in which nobody appears:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RoundGame.cs -->
```csharp
boxes?.Draw(frame, enemies);
boxes?.Draw(frame, waves, hero);
```

It uses no key, so it takes none from your player, and a recording plays the same with and without it.

**Without a picture,** `fight.ReportState(state.AddGroup("fight"))` in `ReportState` adds everybody, all shots and all clouds to [the state of the game](Reading-a-Run.md), with what each of them does, and all weapons. `EnemyGroup` and `EnemyWaves` have a `ReportState` too.

## Rooms in 3D

These parts show a game that is [seen from above](#games-seen-from-above) in 3D: walls with a height, somebody with joints, and light. The rules stay flat, on the same maps. `RoomShapes.ToWorld(place)` says where a place of the map is in the world.

| Library | What it does | Where |
|---|---|---|
| `Shvlchck.MapRooms` | Walls and ground from a tile map, and things along the walls | [A room from a map](#a-room-from-a-map) |
| `Shvlchck.JointedFigures` | People and animals that are made of parts with joints | [Somebody with joints](#somebody-with-joints) |
| `Shvlchck.LevelPlans` | Which room follows which, new each time | [Rooms that are different each time](#rooms-that-are-different-each-time) |
| `Shvlchck.Traps`, `Shvlchck.TrapViews` | Holes, soft walls, a bell, and walls that close in, and their pictures | [Holes, soft walls and other traps](#holes-soft-walls-and-other-traps) |

Each works without the others. Common Ground has a space for each of the first three: `levels/rooms-in-3d`, `figures/with-joints` and `levels/levels-that-change`.

### A room from a map

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.MapRooms/Shvlchck.MapRooms.csproj" />
```

Solid tiles become walls. A tile with a mark can be something else, such as a pillar or a pit:

<!-- from tests/Shvlchck.Samples.Tests/Guide/robot-game/robot.json -->
```json
"look": {
  "wallHeight": 1.5,
  "frontWallHeight": 0.3,
  "pictures": { "ground": "room/ground.png", "sides": "room/wall.png", "top": "room/wall-top.png" },
  "tilesPerPicture": 2,
  "corners": { "darkness": 0.45, "reach": 0.6, "darknessOutside": 0.8 },
  "edges": { "width": 0.06, "darknessInside": 0.3 },
  "kinds": { "pillar": { "height": 1.8 }, "pit": { "hole": { "depth": 2 } } }
},
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/RobotGame.cs -->
```csharp
PictureShelf pictures = new(data, devices.Graphics);
pictures.Prepare(file.Look.ListPictures());
room = new RoomMeshes(RoomShapes.Build(map, file.Look), pictures, devices.Graphics);
```

Draw it with a camera that follows, a weak light, and a lamp:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RobotGame.cs -->
```csharp
Camera view = camera.GetCamera(frame.Blend);
Vector3 feet = RoomShapes.ToWorld(Vector2.Lerp(walker.PreviousFeet, walker.Feet, frame.Blend));
frame.Clear(Color.Black);
frame.UseCamera(view);
frame.UseLight(new Light { Direction = new Vector3(0.3f, -1f, -0.4f), Strength = 0.2f, AmbientStrength = 0.3f, HasShadows = false });
frame.Draw(new Lamp(5f) { Position = feet + (Vector3.UnitY * RobotTilesHigh), Color = new Color(1f, 0.85f, 0.6f), Strength = 1.5f });

room!.Draw(frame);
shadow!.Draw(frame, feet, size: new Vector2(0.9f, 0.5f), darkness: 0.5f, away: camera.UpOnScreen);
robot!.Draw(frame, frame.Blend, feet, view);
```

- **`frontWallHeight`** keeps the walls low that stand between the viewer and the room.
- **Make the `RoomMeshes` anew when the room changes,** and dispose the old ones. The pictures stay in the `PictureShelf`.
- **`WallThings.Place`** chooses models for the back wall, the top of walls and pillars, by chance but the same for the same number. `ModelsFile` and `ModelShelf` make such models from boxes and flat pictures in a file. `levels/rooms-in-3d` has such models.
- **`SoftSpot`** is a soft dark spot below somebody, for a light that throws no shadows. [A standing sprite](#sprites-that-stand-in-a-3d-world) shows what lies on the ground.
- All walls of a room have the same height, except tiles with a mark, and the ground is level.

### Somebody with joints

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.JointedFigures/Shvlchck.JointedFigures.csproj" />
```

A figure is a few pictures for each of eight directions, such as a head, a body and two feet, which hang on joints. The engine turns and moves them, so a movement needs no pictures of its own, and changes softly into the next one. **You need no drawings to begin.** The command [`figures`](Command-Line.md#figures) makes a figure from blocks in `src/figures`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/robot-blocks/robot.json -->
```json
"build": {
  "joints": {
    "right-foot": { "at": [0, 0, 3] },
    "left-foot": { "at": [0, 0, -3] },
    "body": { "at": [0, 3, 0] },
    "antenna": { "at": [0, 16, 0], "on": "body", "swings": { "end": [0, 20, 0], "swingsPerSecond": 3, "calm": 0.2, "mostDegrees": 50 } }
  },
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/robot-blocks/robot.json -->
```json
"pictures": {
  "foot": { "blocks": [{ "at": [1, 1.5, 3], "size": [5, 3, 3], "color": "#7a8290" }] },
```

The first number of a place goes forward, the second up, and the third to the right of the figure. A joint `on` another one goes with it, and one that `swings` follows late, such as an antenna or a braid.

The movements are in a file of their own:

<!-- from tests/Shvlchck.Samples.Tests/Guide/robot-game/figures/robot-movements.json -->
```json
"walk": {
  "roundLength": 16, "repeats": true, "flowSeconds": 0.1,
  "leftFollows": ["right-foot"],
  "moments": { "right-foot-down": 0, "left-foot-down": 0.5 },
  "poses": [
    { "at": 0, "joints": { "right-foot": { "move": [4, 0, 0] }, "body": { "turn": [0, 6, 0] } } },
    { "at": 0.45, "joints": { "right-foot": { "move": [-4, 0, 0] } } },
    { "at": 0.5, "joints": { "body": { "turn": [0, -6, 0] } } },
    { "at": 0.7, "joints": { "right-foot": { "move": [0, 3, 0] } } }
  ]
}
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/RobotGame.cs -->
```csharp
JointedFigure figure = JointedFigure.Load(data, "figures/robot.json", "figures/robot-movements.json", devices.Graphics);
robot = new JointedActor(figure, "stand", RoomShapes.ToWorld(walker.Feet), Vector2.UnitY, RobotTilesHigh);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/RobotGame.cs -->
```csharp
robot.Player.Play(walker.Velocity.Length() > 0.3f ? "walk" : "stand");
robot.Step(feet, RoomShapes.ToGround(walker.Facing.GetDirection()), time.StepSeconds);
footsteps += robot.Player.HasReached("right-foot-down") || robot.Player.HasReached("left-foot-down") ? 1 : 0;
```

- **`roundLength` instead of `seconds`** ties a walk to the way, so that feet never slide.
- **`leftFollows`** lets the left side do the same half a round later. You write only the right one.
- **`Play` changes the movement, and `PlayOver` plays another one over it once,** such as picking something up while walking.
- **`moments`** are for sounds and effects. `HasReached` is true in the one step in which a moment comes.
- **`Chosen`** has the names of parts that are shown now, such as a hat that is worn.
- **`FindJoint`** says where a joint is in the world, for a lamp in a hand or a spark at a tip.
- To change the figure for a drawn one later, a program of your own writes the same two files. The code of the game stays as it is.
- A figure can have up to 8 MB of pictures, and all figures of a game 64 MB. A mistake says which joint or picture is wrong and where it is.
- Feet do not find uneven ground, and a hand does not reach for something by itself.

### Rooms that are different each time

`Shvlchck.LevelPlans` decides which rooms come and which ways lead on. It knows nothing about maps or pictures:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.LevelPlans/Shvlchck.LevelPlans.csproj" />
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/CavePlan.cs -->
```csharp
private static readonly LevelPlanRules Rules = new()
{
    Kinds = new Dictionary<string, LevelPlanKind> { ["bats"] = new() { MayRepeat = true }, ["pond"] = new(), ["treasure"] = new() },
    Ways = new LevelPlanWays { Least = 1, Most = 2 },
    Levels =
    [
        new LevelPlanLevel
        {
            Rows =
            [
                new LevelPlanRow { Places = 1, Kinds = new Dictionary<string, float> { ["bats"] = 1f } },
                new LevelPlanRow { Places = 2, Kinds = new Dictionary<string, float> { ["bats"] = 1f, ["pond"] = 2f } },
                new LevelPlanRow { Places = 1, Kinds = new Dictionary<string, float> { ["treasure"] = 1f } },
            ],
        },
    ],
};

// The last number says how many ways can lead out of the room.
private static readonly LevelPlanRoom[] Rooms =
[
    new("low-cave", "bats", Levels: null, ExitCount: 2),
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/CavePlan.cs -->
```csharp
return new LevelPlanMaker(Rules, Rooms).Make(number);
```

- **The same number always gives the same plan,** on every computer, as long as the rules and the rooms stay the same. Write it into the saved game and you need nothing else, and tell it to a player who found a mistake. Another number nearly always gives another plan. After 4,194,304 numbers they repeat.
- **The very first row has one place,** because the plan begins there. A later level can begin with several.
- **A place has a `Kind`, a `Room` and `LeadsTo`,** the numbers of the places after it. Every way reaches the end.
- **`IsMirrored`** says that the room is the other way around. `TileMap.Mirror()` does that.
- **`plan.GetSeed(place)`** is a number for what lies in that room, so that it stays the same when the player comes back.
- **`LevelPlanRulesCheck.ThrowIfWrong`** finds rules that cannot work before anybody plays, such as too few rooms of a kind, with the line in the file. `LevelPlanCheck` tests a finished plan.
- `LevelPlanMap` says where each place is on a picture of the plan.
- It puts whole rooms together that a person made. It does not invent rooms.

### Warnings on the ground in 3D

`AttackSigns` in `Shvlchck.FightViews` shows what [an attack](#show-the-warnings) will hit, as a flat shape on the ground that fills until it happens. It ends at walls. Say once how a place of the fight becomes one in the world:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SignsGame.cs -->
```csharp
// Places in the fight are flat. The second part says where such a place is in the world of the game.
private readonly AttackSigns signs = new(Look, RoomShapes.ToWorld);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/SignsGame.cs -->
```csharp
enemies.Step(hero);
fight.EndStep();
signs.Step(fight, enemies.All, map.IsLineFree);
```

Call `signs.Draw(frame)` after the room and before everybody. The colors and the width of the line are an `AttackSignLook`, which can be a part of your data file.

### Holes, soft walls and other traps

`Shvlchck.Traps` has four things that help against enemies besides blows. Your fight needs none of them:

| Class | What it does |
|---|---|
| `DugHoles` | The hero digs a hole, and an enemy who runs into it is held for a moment |
| `SoftWalls` | Tiles with a mark break after enough blows, and the way is free |
| `PushingWalls` | The left and the right wall warn, come in and go back. Whoever is in the way is pushed |
| `StruckBell` | A blow on the bell dazes somebody who is near, such as a boss |

They need to be told what happens in each step:

<!-- from tests/Shvlchck.Samples.Tests/Guide/MineTraps.cs -->
```csharp
holes = new DugHoles(hole, map, stepsPerSecond);
softWalls = new SoftWalls(map, mark: "soft", healthOfEach: 3);
pushingWalls = new PushingWalls(pushing, map, stepsPerSecond);
bell = new StruckBell(map.FindMarks("bell").First().Center, ringing, stepsPerSecond);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/MineTraps.cs -->
```csharp
/// <summary>Call it after <see cref="Fight.BeginStep"/>.</summary>
public void Step(ReadOnlySpan<Enemy> enemies)
{
    holes.Step(enemies);
    softWalls.BeginStep();
    bell.Step();
    pushingWalls.Step();
}

/// <summary>A blow of the hero reaches walls and the bell too.</summary>
public void Strike(in HitArea area, int damage, Fighter? boss)
{
    softWalls.Strike(area, damage);
    bell.Strike(area, boss);
    HasBellDazed |= bell.HasDazed;
}
```

- **Holes and the bell begin a move,** the one in `Begins`, such as a long `rest` with `isOpen`. Only enemies with that move in their `gameBegins` can be caught.
- **`SoftWalls` changes the map.** Take a new map for each fight, and call `UpdateAfterMapChange` of a `WayFinder`.
- **After `PushingWalls.Step`, move everybody by `FindPush`,** and then call `Settle`. It lets a wall wait when somebody has no room left.
- `Shvlchck.TrapViews` draws all four in 3D: `DugHolesPicture`, `SoftWallsPicture`, `PushingWallsPicture` and `StruckBellPicture`.

### What the parts for rooms in 3D cannot do

- Stairs, slopes, bridges, and several floors above each other.
- Walls that stop the light of a lamp. Rooms that look best have one lamp or a few.
- Figures as one mesh with a skin. The parts of a jointed figure are flat pictures, so look down by 60 degrees at most.
- Rooms that are made up by a computer. Each room is drawn by a person as rows of text.

## Card games

Eight parts help a game with cards. The first and the one for faces work without the others. For a whole match, begin with [the finished table](#a-whole-table-for-a-match):

| Part | What it does |
|---|---|
| `Shvlchck.Cards` | A deck from a file, shuffling, and a table on which each card is in exactly one place. It says what one side may see |
| `Shvlchck.CardMatches` | [A match between two sides](#a-match-with-rules), as in a trading card game: turns, costs, fights, reactions, keywords and tokens, from data files |
| `Shvlchck.CardOpponents` | [A computer opponent](#an-opponent-for-a-match) for any match with these rules, with what it likes in a data file |
| `Shvlchck.CardCollections` | [Looking for cards and building decks](#look-for-cards-and-build-a-deck): filters, a deck with undo, filling it with good cards, and the saved decks of the player |
| `Shvlchck.CardViews` | Where cards lie in a hand, a row, a pile or a grid that scrolls, and how they are dealt, move and turn over, flat or in 3D |
| `Shvlchck.CardFaces` | [What a card looks like](#draw-the-face-of-a-card): frames, pictures, texts that fit, signs and numbers, from a data file |
| `Shvlchck.CardMatchViews` | [A match that one can follow](#show-a-match-with-effects): what happened is shown one after the other, with movements and effects from a data file |
| `Shvlchck.CardTables` | [A whole table](#a-whole-table-for-a-match) for a match, which a player uses with the mouse, keys or a gamepad. It puts all the others but `CardCollections` together |

Each needs a line in the `.csproj` file, and so does [dragging](#drag-things-to-places):

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Cards/Shvlchck.Cards.csproj" />
<ProjectReference Include="../../../src/Shvlchck.CardViews/Shvlchck.CardViews.csproj" />
```

The examples are one small game on a table in 3D, in the files that begin with `Card` in `tests/Shvlchck.Samples.Tests/Guide`. [Common Ground](../../games/Spaces/src/Cards/README.md) has flat cards, and a game of 21.

### A deck and a table

The deck is a data file, whose schema is `schemas/cards.schema.json`. A series makes a card for each group and number, such as `red-1` to `green-5`. Single cards have a name of their own:

<!-- from tests/Shvlchck.Samples.Tests/Guide/card-game/cards.json -->
```json
"series": [{ "groups": ["red", "blue", "green"], "lowestNumber": 1, "highestNumber": 5, "copies": 1 }],
"singles": [{ "name": "crown", "copies": 2 }]
```

A card is a number from 0, and `Deck[card]` has its `Name`, `Group` and `Number`. The table gets a list of places. All cards begin in the first one. Each place says who sees its cards:

<!-- from tests/Shvlchck.Samples.Tests/Guide/CardRules.cs -->
```csharp
Table = new CardTable(
    deck,
    [
        new CardPlace("deck", CardSight.Nobody),
        new CardPlace("hand", CardSight.Owner, Owner: 0),
        new CardPlace("other hand", CardSight.Owner, Owner: 1),
        new CardPlace("pile", CardSight.Everybody),
    ]);
```

Then the rules of your game move cards:

<!-- from tests/Shvlchck.Samples.Tests/Guide/CardRules.cs -->
```csharp
Table.Gather(Deck);
Table.Shuffle(Deck, random);

for (int round = 0; round < 4; round++)
{
    Table.Draw(Deck, Hand);
    Table.Draw(Deck, OtherHand);
}
```

- `Move` puts a card anywhere, `Draw` takes the top card of a pile and gives null when it is empty, and `GetCards`, `Count` and `GetTop` say what is where. The last card of a list is the top one.
- No card can get lost or be there twice, because a card only ever moves.
- `Gather` puts all cards back in the order of the deck. So the same seed always deals the same cards.
- **One card can have another sight than its place,** such as the card of a dealer that lies with its back up. Give it to `Move` or `Draw`, or change it later with `SetSight`.
- What a card counts, which card fits and who wins are rules of your game. So is an ace that counts 1 or 11, as in [CountingRound.cs](../../games/Spaces/src/Cards/CountingCards/CountingRound.cs).

### What one side may see

A `CardView` is the table as one side sees it. A card that it may not see is null, so no secret can get into a picture or a computer player by mistake. Call `Look` after the rules have changed something:

<!-- from tests/Shvlchck.Samples.Tests/Guide/CardGame.cs -->
```csharp
rules = new CardRules(CardDeck.Load(start.Data, "cards.json"), start.Random);
view = new CardView(rules.Table, side: 0);
```

- **Draw, count and report only from the view,** never from the table. Side null is somebody who only watches.
- A computer player gets a view of its own side. `CardTable.FillWithGuess(view, random)` makes a table that could be the real one: what the side sees is the same, and chance fills in the rest. Use it for [the guesses of the planner](#guess-what-is-hidden), with random numbers of another seed.
- `CopyFrom` copies a table without making garbage, so a planner can try many turns.

### Show the cards

A `CardSpread` says how the cards of one place lie, and a `CardMovementSettings` how all cards move. They are parts of your own data file:

<!-- from tests/Shvlchck.Samples.Tests/Guide/card-game/table.json -->
```json
"deck": { "x": -3, "y": 0, "z": 0, "scale": 1, "spacing": 0, "fan": 0, "tilt": 0 },
"hand": { "x": 0, "y": 0.6, "z": 3, "scale": 1, "spacing": 1.1, "mostWidth": 7, "fan": 4, "tilt": 30 },
```

The table lies flat: `x` goes right, `y` comes up, and `z` comes toward the player. A `spacing` of 0 makes a pile, `fan` turns the cards as in a hand, `tilt` leans them toward the eye, and `mostWidth` moves many cards closer together.

Give `CardMovement` one spread for each place, in the same order:

<!-- from tests/Shvlchck.Samples.Tests/Guide/CardGame.cs -->
```csharp
cards = new CardMovement(view, [file.Deck, file.Hand, file.OtherHand, file.Pile], file.Size, file.Motion, start.Data.ReadGameFile().StepsPerSecond);
```

Call its `Step(view)` once in each step, and draw each card where it is:

<!-- from tests/Shvlchck.Samples.Tests/Guide/CardGame.cs -->
```csharp
foreach (ShownCard card in cards.FromBelow)
{
    DrawCard(frame, card.GetPose(frame.Blend), card.Card);
}
```

- **The movement only follows.** The rules move all cards at once, and the picture deals them one after the other. Nothing in your rules waits for it.
- When the player does something, call `Finish(view)` before the rules go on. Everything is then in its place, and nobody has to wait.
- Show the result of a round only when `IsMoving` is false. Otherwise it is there before the last card.
- `card.Card` is null for a hidden card, so draw a back. A card that is turned over shows its front only from the middle of the turn.
- **For flat cards,** turn each pose into a `FlatCard` with `FlatCard.From(pose)`. It has the middle, the turn and the size of the picture, which gets narrow while the card turns over, and `IsFrontUp`. [PlainCards.cs](../../src/Shvlchck.Placeholders/PlainCards.cs) does this. Draw in the order of `FromBelow`.
- `Events` says what can be heard: a card set off, arrived or was turned over. Play the sounds, then call `ClearEvents`.
- `CountLying(place)` is how many cards a pile shows. That is not always what the rules count.
- `IsCalm` is for players who want less movement. Cards then move faster and straight.
- Painted pictures on the cards can [move a little by themselves](#a-picture-that-lives). [Load them when they are needed](#many-large-pictures) when there are many.

### Draw the face of a card

`Shvlchck.CardFaces` draws cards with a frame of metal or stone, a picture, texts that fit by themselves, signs and numbers. What a card looks like is in a data file, so you can change it without code. It needs a line in the `.csproj` file like the other parts. Here is one card that turns toward the mouse. `Load` reads the file and puts the face together:

<!-- from tests/Shvlchck.Samples.Tests/Guide/CardFaceGame.cs -->
```csharp
painter = CardPainter.Load(start.Data, "card-faces.json", devices.Graphics);
face = painter.Create("large", new CardFaceContent("Keeper of the Tide")
{
    Group = "sea",
    Grade = "rare",
    Rules = "When it is played, draw a card. Your other creatures of the sea have +1 life.",
    Cost = 4,
});
```

`Draw` says how the card is at this moment:

<!-- from tests/Shvlchck.Samples.Tests/Guide/CardFaceGame.cs -->
```csharp
Pose upright = CardPainter.StandUp(Vector3.Zero);
Quaternion lean = Quaternion.CreateFromYawPitchRoll(mouse.X * GreatestLean, -mouse.Y * GreatestLean, 0f);

painter!.Draw(frame, face!, new CardFaceNow(upright with { Rotation = lean * upright.Rotation }, Width: 4f)
{
    Picture = pictures!.Find("cave.jpg") is Texture texture ? living!.Create("cave", texture, Vector2.One, look: "sea", shine: "golden") : null,
    Cost = new CardNumber(3, CardNumberState.Better),
    LightPlace = new Vector3(mouse * 4f, 5f),
    Seconds = seconds,
});
```

The file has a list of parts for each kind of face, such as a large and a small one. The first part lies at the bottom. Places and sizes are parts of a card that is 100 wide here:

<!-- from tests/Shvlchck.Samples.Tests/Guide/card-faces/card-faces.json -->
```json
{ "x": 7, "y": 88, "width": 86, "height": 44, "relief": { "look": "page", "color": "parchment" } },
{ "x": 11, "y": 91, "width": 78, "height": 38, "text": { "blocks": [{ "source": "rules", "color": "ink" }], "size": 7.5, "leastSize": 4.5 } },
```

The parts name colors, looks and signs. A group, such as a faction, and a grade, such as a rarity, give these names another meaning. So one list of parts is enough for all cards:

<!-- from tests/Shvlchck.Samples.Tests/Guide/card-faces/card-faces.json -->
```json
"groups": {
  "sea": { "colors": { "stone": "#2a5a74", "crack": "#5ad0ff", "gem": "#3c9cff" }, "signs": { "crest": "drop" } }
},
"grades": {
  "rare": { "colors": { "metal": "#f0b848" }, "looks": { "rim": "goldRim" } }
},
```

- **A name is looked up in the grade first,** then in the group, then in the whole file.
- **Create a face once** and keep it. It measures its texts. `TooLongTexts` says which ones do not fit even with the smallest letters, so a test of your game can go through all cards.
- **What changes during a game** is in `CardFaceNow`: the numbers, signs and marks. A mark is a list of parts below or above the card, such as a green light around a card that can be played.
- **A changed number** gets the color and the sign of its state. Give each state a sign too, because not everybody sees the colors.
- **A card that lies on a table** has the `Pose` of its `ShownCard`. `CardPainter.StandUp` is for one that faces the viewer. The `Draw` with two faces turns to the back by itself, and `DrawShadow` draws the shadow on the table.
- **`needs`** leaves a part out when the card has nothing for it, and `kinds` and `grades` keep a part for some cards.
- A mistake in the file is `SHV44001`. The schema is `schemas/card-faces.schema.json`, where each value is explained.

### Drag a card

[Dragging](#drag-things-to-places) asks your game what is below the mouse, and the cards know it. A `CardCamera` connects them with your camera. `CreateFlat` is for flat cards, and `CreateInSpace` for a table in 3D:

<!-- from tests/Shvlchck.Samples.Tests/Guide/CardGame.cs -->
```csharp
public int? FindThing(Vector2 mouse, ScreenSize screen)
{
    return cards.FindCard(mouse, screen, cardCamera, CardRules.Hand) is int index ? view.GetCards(CardRules.Hand)[index] : null;
}

public int? FindPlace(Vector2 mouse, ScreenSize screen)
{
    return cards.FindPlace(mouse, screen, cardCamera, margin: 0.3f) is CardRules.Pile ? CardRules.Pile : null;
}
```

Say in each step what is carried, before `Step`. Without it, the card goes back:

<!-- from tests/Shvlchck.Samples.Tests/Guide/CardGame.cs -->
```csharp
cards.Pointed = drag.Pointed;

if (drag.Carried is int carried && drag.FollowsMouse && input.MousePosition is Vector2 mouse)
{
    cards.CarryWithMouse(carried, mouse, input.ScreenSize, cardCamera);
}
else if (drag.Carried is int chosen)
{
    cards.CarryAbove(chosen, drag.IsAccepted ? drag.Place : null);
}

cards.Step(view);
```

- Only what was `Dropped` changes the rules. First call `Finish`, then move the card on the table, then call `Look`.
- `CarryAbove` is for clicks, keys and a gamepad. The card then waits above the place where it would go.
- A card below another one can be found only where it can be seen, and a place is as wide as the cards in it.

### A match with rules

`Shvlchck.CardMatches` has the rules that trading card games share. Two sides play cards, attack and block until one has won. Everything that makes one game itself is in data files, and it needs a line in the `.csproj` file like the other parts. The first file has the rules. Its schema is `schemas/card-rules.schema.json`, where each value is explained:

<!-- from tests/Shvlchck.Samples.Tests/Guide/card-match/card-rules.json -->
```json
"life": 10,
"deck": { "cards": 35, "mostCopies": 5, "whenEmpty": "loses" },
"hand": { "atStart": 4, "timesPutBack": 1, "most": 8 },
"turns": { "cardsDrawn": 1, "firstPlayerDraws": false, "healsAtEnd": true },
"shards": { "inEachTurn": 1, "most": 6, "costForEachOfGroup": 2 },
"kinds": {
  "creature": { "staysOnTable": true, "fights": true, "most": 5 },
  "banner": { "staysOnTable": true, "most": 1, "whenFull": "oldestLeaves" },
  "trick": { "staysOnTable": false }
},
"keywords": { "Swift": "attacksAtOnce", "Winged": "flies", "Sturdy": "armored" },
"mostTokens": 6
```

- **Shards pay for cards.** A player puts a card from the hand down as a shard. Each one pays for 1 in every turn. Leave `shards` out, and cards cost nothing.
- **The kinds are yours.** A kind stays on the table or is used up, fights or does not, and can be a reaction that only the attacked side plays. Without a kind that fights, the game has no fights.
- **`most` says how many of a kind one side can have on the table.** With `whenFull` as `oldestLeaves`, the oldest one goes away when one more is played or taken over. With `cannotBeCopied`, no ability copies cards of this kind.
- **A keyword is your name for something that the engine can do.** There are 13 of them, in `CardKeyword`.

The cards are in files of their own, with the schema `schemas/card-set.schema.json`. A game can have several:

<!-- from tests/Shvlchck.Samples.Tests/Guide/card-match/garden-cards.json -->
```json
"ant": { "title": "Busy Ant", "kind": "creature", "group": "garden", "cost": 1, "attack": 1, "health": 2 },
"bee": { "title": "Angry Bee", "kind": "creature", "group": "garden", "cost": 2, "attack": 2, "health": 1, "keywords": ["Swift", "Winged"] },
```

What a card can do beyond fighting is in its `abilities`. You put each one together from building blocks, and write no code for it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/card-match/garden-cards.json -->
```json
"abilities": [
  { "kind": "used", "shards": 1, "exhausts": true, "effects": [{ "do": "makeTokens", "token": "larva" }] },
  {
    "kind": "moment",
    "when": "turnBegins",
    "if": { "count": "allies", "atLeast": 3 },
    "effects": [{ "do": "draw", "amount": 1 }]
  }
]
```

- **There are three kinds.** `moment` begins when something happens, such as `played`, `dies` or `turnBegins`. `used` is for the player, and costs shards, exhausts the card or works once in each turn. `always` holds as long as the card is on the table, such as more health for all others.
- **An effect says what it does and to whom.** There are 22, from `damage` and `draw` to `takeOver`, and three that always hold. The schema lists all of them, with their values. So an editor that knows schemas offers them while you write.
- **A target that begins with `chosen` is chosen by the player** for a card that is played and an ability that is used. In all other cases the match chooses the best one. `worth` in the rules says what it finds valuable.
- `if` is checked when the turn of the ability comes, and not when it begins. Several abilities at once take place one after the other, and all that are destroyed go away in between.
- **Loading finds what cannot work,** such as an ability that could be used without end, a token that is not there, or a spell with `always`. When two cards pay for each other, the match stops it: after 100 cards and abilities in one turn, everything more gets the refusal `DidEnoughThisTurn`.

**The engine writes the text of each card,** so a card never says something else than it does. The words are yours, in a file with the schema `schemas/card-words.schema.json`. Each effect, moment, target and condition has its own. These are some of them:

<!-- from tests/Shvlchck.Samples.Tests/Guide/card-match/card-words.json -->
```json
"price": {
  "text": "{price}: {Effects}",
  "shards": { "one": "pay {amount}" },
  "exhausts": "exhaust it"
},
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/card-match/card-words.json -->
```json
"makeTokens": { "one": "make {token}", "many": "make {amount} {token}" },
"draw": { "one": "draw a card", "many": "draw {amount} cards" }
```

The Ant Queen above then says "Pay 1, exhaust it: Make a Larva." and "When your turn begins, if you have 3 or more creatures, draw a card."

- **Write only the words that your cards need.** When one is missing, loading says which one, and which card needs it.
- `many` is the text for every amount but 1, or for a target with `isMany`, such as "your creatures". Leave it out when both are the same.
- **Write everything with small letters.** The first letter of an ability becomes a big one. A name such as `{Effects}` does the same in the middle.
- A card that is used up when it is played says only what it does, without the words for `played`.
- `again` is for a target that the same ability chose before, such as "that creature".

**Ready-made decks** are in a file with the schema `schemas/card-decks.schema.json`. Loading finds a deck with which nobody could play:

<!-- from tests/Shvlchck.Samples.Tests/Guide/card-match/card-decks.json -->
```json
"busy-garden": {
  "title": "Busy Garden",
  "about": "Fill the table before the other side does.",
  "group": "garden",
  "cards": { "ant": 5, "bee": 5, "snail": 5, "scarecrow": 5, "wasp": 5, "queen": 5, "rain": 5 }
}
```

Load all four, and begin a match with two decks. A deck is a list of names. `CheckDeck` says what is wrong with one, such as while a player builds it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GardenDuel.cs -->
```csharp
CardRulesFile rules = CardRulesFile.Load(data, "card-rules.json");
CardCatalog catalog = CardCatalog.Load(data, rules, "garden-cards.json");
words = CardWords.Load(data, catalog, "card-words.json");
IReadOnlyList<string> deck = CardDecksFile.Load(data, catalog, "card-decks.json").Decks["busy-garden"].ListCards();
match = new CardMatch(catalog, new MatchStart { Deck = deck, OtherDeck = deck, Seed = seed });
View = match.CreateView(side: 0);
```

`Describe` gives the whole text of a card: its keywords in the first line, and each ability in a line of its own. `DescribeAbilities` gives only the abilities, such as for a button that uses one. `Explain` says what a keyword means:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GardenDuel.cs -->
```csharp
return View.GetCard(card)?.Printed is PrintedCard printed ? $"{printed.Title}\n{words.Describe(printed)}" : null;
```

The command `check` reads these files together, and finds the same mistakes without starting the game. Keep them in one folder, or the cards, words, decks and [opponents](#an-opponent-for-a-match) in folders below the rules. Put each set of rules in its own folder so [check](Command-Line.md#check) can match the files.

Everything that somebody does is a `MatchChoice`. Ask the view first, and then let the match do it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GardenDuel.cs -->
```csharp
MatchRefusal refusal = View.Check(choice);

if (refusal != MatchRefusal.None)
{
    return Explain(refusal);
}

match.Do(choice);
```

A card that asks for a target is refused with `NeedsTarget` until the choice has one. Ask for those that are possible, such as to light them up, and give the one that the player takes to `MatchChoice.Play` or `MatchChoice.UseAbility`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GardenDuel.cs -->
```csharp
List<MatchTarget> targets = [];
View.ListTargets(MatchChoice.Play(card), targets);
```

- **The match waits for one side at a time.** `Phase` says for what: the first hand, the turn, a reaction or the blocks. `Chooser` says for whom. It waits for a reaction or a block only when one is possible. So a pause tells the attacker that the other side can react.
- `ListChoices` lists what is possible, for buttons or a computer player. There are too many ways to attack and block with several cards, so it has each card alone and all attackers together. `Check` allows all others.
- **Draw, count and report only from a `MatchView`.** It is always as the match is now. `GetCard` has a card with its changed numbers, and gives null for a hidden one. `Cards` is the `CardView` for [showing the cards](#show-the-cards), with one spread for each of `Places.All`.
- **The first place is outside of the match.** Tokens wait there until they are needed. Put its spread where a token should come from, and do not draw cards that lie there.
- Everybody sees the group of a shard, but only its owner sees which card it is. `GetShard` knows both.

What happened is a list of events in their order, for pictures, sounds and a text. Each view hides what its side must not know:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GardenDuel.cs -->
```csharp
MatchEvent happened = View.GetEvent(number);
string who = happened.Side == View.Side ? "You" : "The computer";
string card = happened.Printed?.Title ?? "a card";
```

- **The same start and the same choices always give the same match.** `Save` gives both for a saved game, and `CardMatch.Continue` plays them again. It refuses a match that does not fit the rules and cards any more.
- For a first match that teaches the game, set `AreDecksInOrder` and `FirstSide` in `MatchStart`. To decide all chance yourself, give the match an `IMatchChance`.
- The whole example is a small game against the computer, in `GardenDuel.cs` in `tests/Shvlchck.Samples.Tests/Guide`.

### An opponent for a match

`Shvlchck.CardOpponents` has a computer player for every game with [these rules](#a-match-with-rules). It needs no list of your cards, because it reads what they do from their building blocks:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GardenDuel.cs -->
```csharp
opponent = new CardOpponent(catalog, CardOpponentFile.Load(data, catalog, "card-opponent.json"));
computerView = match.CreateView(Computer);
```

Ask it for one choice at a time, until the match waits for the player. `Choose` always gives a choice that the match allows:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GardenDuel.cs -->
```csharp
while (computerView.IsChoosing)
{
    match.Do(opponent.Choose(computerView));
}
```

What it likes is in a file with the schema `schemas/card-opponent.schema.json`, where each value is explained. All of it has usual values, so write only what your game wants to change, or leave out the file:

<!-- from tests/Shvlchck.Samples.Tests/Guide/card-match/card-opponent.json -->
```json
"firstHand": { "cheapCost": 2 },
"shards": {
  "alwaysBelow": 4,
  "mostlyBelow": 6,
  "cards": { "kinds": { "banner": -1 } }
},
"plays": { "above": 2 },
"fights": { "caution": 0.5 }
```

- **It cannot peek.** It gets only the `MatchView` of its side, which hides the same as from a player.
- **Ask for one choice at a time.** Use the same catalog for the opponent and the match. Call `Choose` only while its view says `IsChoosing`. During its turn it tries a shard first, then a play, then an attack. If none of them gives a choice, it ends the turn.
- **It gives points to each choice and takes the best one.** It does not think ahead, so a choice takes far less than 1 ms, and the same situation always leads to the same choice. To let the player watch, wait a moment before each `Do`.
- **What a card on the table is worth** is in `worth` in the rules, because the match needs it too. Change it there when the opponent fights for the wrong cards.
- `labels` in `shards` keeps cards in the hand for a reason that only your game knows, such as how rare they are. Give `CardOpponent` a function as `getLabel` that says which label a card has.
- One `CardOpponent` can play any number of matches, and both sides of one. For several characters, load a file for each.
- **To write an opponent of your own,** start with `view.ListChoices()`. `view.Judge` says what cards and targets are worth. `view.CreateGuess` makes a match in which everything hidden lies at random, and `FillWithGuess` deals it anew. Try a choice there and look at what comes of it. That is slower, but looks ahead.

### Look for cards and build a deck

`Shvlchck.CardCollections` has what a page for building decks needs: looking for cards, changing a deck with undo, filling it, and keeping the decks of the player. It draws nothing. The places of the cards come from `CardGrid` of `Shvlchck.CardViews`, and how a card looks is up to your game.

Say by what a player can look for cards. A `CardTrait` is one group of buttons, such as the kind, the cost or the keywords. Your game can add traits of its own with `new CardTrait`, such as a rarity. The last value gives the text in which words are looked for, besides the title:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GardenDecks.cs -->
```csharp
search = new CardSearch(
    catalog.Cards.Where(card => !card.IsToken),
    [CardTrait.ForKind(), CardTrait.ForCost(3), CardTrait.ForKeywords(rules)],
    new CardOrder("cost", CardOrder.ByCost),
    words.Describe);
```

A button calls `Toggle`, and a text field calls `LookFor`. `Found` has the cards that fit all of them, in order. `Count` says how many a button would find, so that the page can darken those that find nothing. `Clear` takes everything back:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GardenDecks.cs -->
```csharp
search.Toggle("kind", kind);
search.LookFor(words);
grid.GoToStart();
```

- Within a trait, one of the chosen values has to fit. Of keywords, a card needs all that are chosen, because it can have several. `needsAll` in `CardTrait` decides that.
- Words can be parts of words, in any order, and without accents or capital letters.

The grid fills its area with as many columns as fit, and scrolls softly by whole rows. Call this in each step, with the turn of the wheel:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GardenDecks.cs -->
```csharp
grid.Arrange(Vector3.Zero, width: 4.4f, height: 3f, search.Found.Count);
grid.Scroll(-wheelTurn.Y);
grid.Step();
```

- Draw the `ShownCount` cards from `FirstShown` on, each at `GetPose(index, blend)`. The other ones cannot be seen, so a thousand cards cost no more than a page.
- `Find` gives the card below a place, such as that of the mouse. `TurnPage` and `Show` are for keys and a gamepad.
- **Give keys and a gamepad `GetRestingPose`,** such as in `GetCenter` of an [`IDragMap`](#drag-things-to-places). While the grid still scrolls, `GetPose` is where a card passes by, and a quick press to the side could go to a button above the grid.
- With `mostColumns` 1, it is a list, such as for the lines of a deck.

The decks are on a `DeckShelf`: those of the player from files, and the ready-made ones of your game after them, which never change. A new deck is open in a `DeckDraft`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GardenDecks.cs -->
```csharp
ShelfDeck? deck = shelf.Add(new DeckEntry { Title = shelf.FindFreeTitle(title), Cards = new Dictionary<string, int>() });
openDeck = deck?.Name;
draft = deck is null ? null : new DeckDraft(catalog, deck.Deck);
```

Save after each change. Then nothing is lost, and nobody needs a button for it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GardenDecks.cs -->
```csharp
if (grid.Find(place) is int index && Draft.Add(search.Found[index]))
{
    shelf.Save(openDeck!, Draft.Deck);
}
```

- `FindObstacle` says why a card cannot be added, such as because there are enough copies. `Mistakes` is what `CheckDeck` says about the whole deck. Both are values and not texts, because the words belong to your game.
- `Undo` and `Redo` take back and repeat whole changes. `Lines`, `CountCosts` and `CountKind` are for the list and its numbers.
- **An unfinished deck can be saved.** Ask `IsReady` of the `ShelfDeck` before a match begins.
- `Choose` and `GetChoice` remember the last deck for a purpose, such as for the player and for the enemy. If `GetChoice` gives `null`, let the player choose again. This happens when the old deck was deleted, even if another deck has taken its place.
- A damaged file is left as it is, and `UnreadableFiles` names it. A card that your game no longer has stays in its deck as a line without a `Card`, until the player takes it out.
- A title can have any signs, and two decks can have the same one. The files are called `deck-1.json` and so on, in the folder `decks` of the player.

`DeckFiller` puts good cards into the rest of a deck. It keeps what is there:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GardenDecks.cs -->
```csharp
Draft.Change(filler.Fill(Draft.Deck, random));
shelf.Save(openDeck!, Draft.Deck);
```

What makes a good deck is in a file with the schema `schemas/deck-filling.schema.json`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/card-match/deck-filling.json -->
```json
"costs": [0, 3, 4, 2],
"kinds": { "creature": 5, "banner": 1, "trick": 1 },
"forCost": 2,
"forKind": 2,
"forWorth": 1,
"forCommon": 0.5,
"chance": 0.2
```

- `costs` and `kinds` are the deck that you would like, as shares: here 3 cards for 1, 4 for 2 and 2 for 3. Each card that is added makes the next one of its cost and kind less wanted.
- `forCommon` is for what a card shares with those in the deck, such as a keyword. Which traits count is the last value of `DeckFiller`.
- `chance` makes two filled decks differ. With 0 and the same deck, the same cards always come.
- In a game with groups, such as factions, the deck gets cards of the one that it has most of, and some without a group. For an empty deck, `Fill` takes a group, or chooses one.
- To see whether filled decks are any good, let [the opponent](#an-opponent-for-a-match) play a few hundred matches with them.

The whole example is in `GardenDecks.cs` in `tests/Shvlchck.Samples.Tests/Guide`.

### Show a match with effects

A match changes at once, also when one choice sets off ten things. `Shvlchck.CardMatchViews` shows them one after the other. A creature rushes at its target, the number pops up, and then the card burns away. Until its moment comes, a card keeps its place, its numbers and its life. It needs the four parts for matches, showing cards, `Shvlchck.Effects` and `Shvlchck.Particles` in the `.csproj` file.

This game lets two computer players play the match from above. `Load` puts everything together:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GardenShow.cs -->
```csharp
MatchEffects effects = MatchEffects.Load(start.Data, match.Catalog.Rules, "garden-effects.json");
ShownMatch shown = match.CreateShownMatch(side: 0);
movement = new CardMovement(shown.View.Cards, CreateSpreads(), table.Size, table.Motion, stepsPerSecond);
MatchSounds sounds = MatchSounds.Load(start.Data, effects, devices.Mixer);
show = new MatchShow(shown, movement, table.Size, effects, table: this, devices.Graphics, faces.Font, stepsPerSecond, sounds);
```

`ShownMatch` is the match as one side saw it a moment ago. Make the `CardMovement` with its cards, and draw everything from `show.View`. When the picture ends before the match, call `show.Dispose()` and `shown.Dispose()`. Keep both objects until then. Disposing the show alone leaves `ShownMatch` remembering every event. The rules never wait for the picture, so `Update` may choose at any time. `show.Step` also steps the movement:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GardenShow.cs -->
```csharp
if (input.WasPressed("menu-select"))
{
    show!.Finish();
}

// The computer players could go on at once. They wait only so that one can follow them.
if (!show!.IsShowing && !match.IsOver)
{
    MatchView chooser = views[match.Chooser];
    match.Do(player.Choose(chooser));
}

show.Step();
```

`Finish` shows the rest at once. Call it when the player does something, so that nobody has to wait. While a card burns or appears, the show draws it. `Arrange` says where a card is while it attacks, blocks or lands:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GardenShow.cs -->
```csharp
else if (!show.IsHidden(number))
{
    DrawCard(frame, card, show.Arrange(number, pose, frame.Blend));
}
```

After the table, `show.Draw` draws the effects. Your game tells it through `IMatchTable` where the players, shards and piles are, and draws a card when the show asks for it.

**Which effect belongs to what** is in a data file with the schema `schemas/match-effects.schema.json`. First come the effects, with names of your own. Their files are [usual effects](#play-an-effect-from-the-library):

<!-- from tests/Shvlchck.Samples.Tests/Guide/card-show/garden-effects.json -->
```json
"effects": {
  "ring": { "file": "effects/garden-ring.json", "groups": { "garden": { "changes": { "numbers": { "ring.seconds": 0.6 } } } } },
  "number": { "file": "effects/garden-number.json" },
  "gone": { "file": "effects/garden-gone.json" }
},
```

Then comes what is shown for each kind of event, and how long the next one waits:

<!-- from tests/Shvlchck.Samples.Tests/Guide/card-show/garden-effects.json -->
```json
"destroyed": { "seconds": 0.5, "secondsToSame": 0.1, "shows": [{ "effect": "gone", "at": "card", "actsOnCard": true }] }
```

- **One effect looks different for each group of cards,** such as a faction. `colors` says which color of the group in the file with [the faces](#draw-the-face-of-a-card) replaces a color of the effect, such as `"light": "glow"`. `changes` gives a group other values, and `file` another effect.
- **`at` and `to` say where it is,** such as at the card, the other card, the player or a pile. With `flySeconds`, the effect flies there. Without, it reaches there, as a beam does.
- **`actsOnCard` lets the whole card burn, break or appear.** Such an effect needs a part of the kind `look`. Together with `to` and `flySeconds`, the card flies away.
- **Conditions** keep a use for some events: `side`, `kinds`, `grades`, `tokens`, `least`, `most` and `calm`. So a rare card can come with more, and a hard hit can look harder. All uses that fit are shown.
- **`keywords` has what is shown when a keyword does something,** by its name in your rules. A keyword that only holds never does.
- **Words** of an effect say what `says` asks for: how much was lost or won, how attack and health changed, or the name of the keyword.
- **When much happens, everything gets faster,** from `hurryFrom` events on and up to `mostSpeed`. What happens at the same time, such as both hits of a fight, is shown at the same time.
- **Connect `IsCalm` with the setting for calm pictures.** Then nothing shakes or flashes, and ways are short. Everything still has its sign.
- **For a log in your game,** read `Events` after each step and call `ClearEvents`. They come when they are shown, and not when they happened.
- **The first picture of a match takes longer.** The show uses it to get the graphics card ready for all effects.
- **For a table seen from above in a flat picture,** stand it up with `Pose.StandUp` and `IsTableUpright` of the `CardPainter`. Then sparks fall down in the picture and not into the table.
- A mistake is `SHV45001`. `check` finds them without starting the game, also effects, groups, colors and keywords that are not there.

### A whole table for a match

`Shvlchck.CardTables` is the table itself: two sides with hands, rows, decks and graveyards, the buttons, and everything that a player does with the mouse, with keys or with a gamepad. It puts the other parts for card games together, so a new card game needs its data, its pictures and a few lines of code. The place `cards/cards-with-powers` in [Common Ground](../../games/Spaces/src/Cards/README.md) is such a game, and all examples here are from it. This copies it into your game:

```sh
dotnet run --project tools/Shvlchck.Cli -- add cards/cards-with-powers games/StarCatch
```

For a first change, open your copy of [the cards](../../games/Spaces/src/data/cards/cards-with-powers/placeholder_cards.json) and change the attack of Pebble. Keep its key `pebble` so the deck still finds it. The example gives both sides the same deck, so both get the change. The coins on this table are the shards of the rules.

First come [the rules, the cards and a deck](#a-match-with-rules), and [the opponent](#an-opponent-for-a-match):

<!-- from games/Spaces/src/Cards/CardsWithPowers/CardMatchSpace.cs -->
```csharp
CardRulesFile rules = CardRulesFile.Load(data, "cards/cards-with-powers/placeholder_card-rules.json");
catalog = CardCatalog.Load(data, rules, "cards/cards-with-powers/placeholder_cards.json");
deck = CardDecksFile.Load(data, catalog, "cards/cards-with-powers/placeholder_card-decks.json").Decks[file.Deck].ListCards();
opponent = new CardOpponent(catalog, CardOpponentFile.Load(data, catalog, "cards/cards-with-powers/placeholder_card-opponent.json"));
```

`MatchCardLooks` connects the cards with [their faces](#draw-the-face-of-a-card). `Describe` says what the rules do not know, such as the line with the kind and the rarity. With `FindPicture`, each card gets its picture. Give the face a `picture` part as well, so it has somewhere to draw it. Common Ground uses signs instead, so it leaves out `FindPicture`:

<!-- from games/Spaces/src/Cards/CardsWithPowers/CardMatchSpace.cs -->
```csharp
CardWords words = CardWords.Load(data, catalog, "cards/cards-with-powers/placeholder_card-words.json");
looks = new MatchCardLooks(data, catalog, words, "cards/cards-with-powers/placeholder_card-faces.json", tools.Graphics)
{
    UsualGroup = file.UsualGroup,
    Describe = card => new MatchCardPrint { KindLine = file.Kinds[card.Kind] },
};
MatchEffects effects = MatchEffects.Load(data, rules, "cards/cards-with-powers/placeholder_match-effects.json");
MatchSounds sounds = MatchSounds.Load(data, effects, tools.Mixer);
```

Then the table takes all of it:

<!-- from games/Spaces/src/Cards/CardsWithPowers/CardMatchSpace.cs -->
```csharp
CardTableFile table = CardTableFile.Load(data, catalog, "cards/cards-with-powers/placeholder_card-table.json");
Table = new CardMatchTable(table, looks, words, effects, sounds, tools.Graphics, tools.StepsPerSecond);
```

A match begins with `Begin`. The player is always side 0, at the bottom. The function chooses for the other side, and gets only what that side may see:

<!-- from games/Spaces/src/Cards/CardsWithPowers/CardMatchSpace.cs -->
```csharp
CardMatch match = new(catalog, new MatchStart { Deck = deck, OtherDeck = deck, Seed = tools.Random.NextInteger(0, int.MaxValue - 1) });
Table.Begin(match, opponent.Choose, file.OwnName, file.OtherName);
```

In each step, give the table what the player does. `Step` says when the player wants something that only your game can do, which is another match or leaving:

<!-- from games/Spaces/src/Cards/CardsWithPowers/CardMatchSpace.cs -->
```csharp
if (Table.Step(ReadInput(input)) == TableWish.PlayAgain)
{
    BeginMatch();
}
```

`TableInput.Read(input)` fills in the input when your game has actions with the names `press`, `use`, `main-button`, `go-back`, `next-page`, `previous-page`, `move-left`, `move-right`, `move-up` and `move-down`. With other names, fill a `TableInput` yourself, as this place does. Then `Table.Draw(frame, blend)` draws everything.

**Everything else is in the data file of the table,** with the schema `schemas/card-table.schema.json`: where the hands, rows, decks and buttons are, the plates and stones with their looks and colors, and each text. It also has the reason for each refusal:

<!-- from games/Spaces/src/data/cards/cards-with-powers/placeholder_card-table.json -->
```json
"tooFewShards": "You need more coins. Turn a card into one.",
```

- **The faces of the cards need some names,** because the table uses them. The marks are `chosen`, `pointed`, `playable`, `attacking`, `blocking`, `shielded`, `tired`, `frozen`, `fresh` and `target`. The signs are `heart`, `deck`, `grave`, `hand` and each keyword in small letters. The faces are `small`, `large` and `back`. The table names what is missing when it is made.
- **Give each mark a shape,** and not only a color, so that nobody has to tell colors apart.
- **The table plays nothing for its buttons.** `Sounds` says after each step what the player did, such as moving on or a refusal, and your game plays a sound.
- **`Interrupt`** puts a carried card back. Call it when your game pauses.
- **Music follows the match** when your game calls `LeadMusic` in each step. It sets the moods `over`, `lastStand`, `lowLife`, `fight` and `tense`, and plays the tunes `won` and `lost` of [your music](#music-that-follows-the-game). `music` in the file of the table says from which life on they begin.
- **`IsCalm`** belongs to the setting for calm pictures. Then no card tilts, and ways are short.
- **`IsQuiet`** is true when everything was shown. Wait for it in tests, and use `FindOnScreen` to find the place of a card for the mouse. `Message` has what the player reads.
- **Test whole matches with `CardTablePlayer`.** A function chooses, such as that of the opponent, and the test says how something is pressed. `CardsWithPowersTests.cs` of this place does it with the mouse and with keys, and `add` copies it too.
- **For pages of your own in the same look,** such as one for choosing a deck, use `TablePage`, `TableList`, `TablePointer`, `TableWriter` and `TableButtonPainter`. They can be used with the mouse, keys and a gamepad, too.
- A mistake in the file is `SHV47001`. `check` finds it without starting the game.

**Sounds are in the same file.** Each one is heard when its event is seen. Give the `MatchSounds` to the show, as above. Without them, the match is silent, and so is an event without `plays`. First come the sounds, with names of your own:

<!-- from tests/Shvlchck.Samples.Tests/Guide/card-show/garden-effects.json -->
```json
"sounds": {
  "most": 6,
  "secondsToSame": 0.1,
  "panPerUnit": 0.08,
  "named": {
    "land": { "files": ["sounds/wood-knock.wav"], "volume": 0.7, "pitchRange": 0.05 },
    "hit": { "files": ["sounds/heavy-hit.wav"], "volume": 0.8, "importance": 2 }
  }
},
```

An event or a keyword then plays them. The card lands after 0.28 seconds, and that is when its effect and its sound begin:

<!-- from tests/Shvlchck.Samples.Tests/Guide/card-show/garden-effects.json -->
```json
"cardEntered": {
  "seconds": 0.3,
  "shows": [{ "effect": "ring", "at": "card", "wait": 0.28 }],
  "plays": [{ "sound": "land", "at": "card", "wait": 0.28 }]
}
```

- **`plays` has the same conditions as `shows`.** So a mythic card, a hard hit or the other player can sound different. With `groups`, a sound has other files for each group of cards.
- **A full table does not become noise.** No more than `most` sounds are heard at once, and one with a higher `importance` takes the place of a lesser one. The same sound is not heard again within `secondsToSame`.
- **It does not tire so soon** with several `files`, of which the same one never comes twice in a row, and with `pitchRange`.
- **`at` says where it is heard,** farther left or right by `panPerUnit`.
- **After `Finish`, only sounds with `evenWhenSkipped` are heard,** such as the one for the end of the match.
- Load the `MatchSounds` once, and give them to every match. `check` finds sounds that are not there.

### What the parts for card games cannot do

- **An ability can do only what there is a block for,** and a game cannot add one in code. A player chooses one target for each card or ability, and never between two effects. An ability never asks the player something in the middle.
- The text of a card is plain, without colors, bold words or pictures. It says what is printed on the card, and not how its numbers changed in a match. Parts are put together in one order, which fits English and may not fit every language.
- Each side can play cards and use abilities a total of 100 times per turn. Reactions count too. Both counts start again at the next turn. This stops a player from using an ability forever when another gives its price back.
- Without an end, abilities that set each other off are cut off after 5,000. An event says so. Loading finds only the simple ones.
- A match has two sides, and shards are the only way to pay. Each side attacks once in a turn. A reaction is possible only against an attack.
- [The opponent](#an-opponent-for-a-match) does not plan a turn ahead, never puts two blockers on one attacker, and does not foresee a shield or a card that survives once. It has no levels of strength. [The planner](#a-computer-opponent) can look ahead in any game with turns, when your game tells it the moves.
- Only [the match that is shown](#show-a-match-with-effects) plays sounds. Dealing and dragging cards of any other game is silent, and says what can be heard. [The faces of the cards](#draw-the-face-of-a-card) come from your data.
- [The finished table](#a-whole-table-for-a-match) is for one player at the bottom against one other side, on one screen. It lies flat, and the picture of each side has one place for each kind of card. A page for choosing or building decks is up to your game.
- [A match is shown](#show-a-match-with-effects) on a flat table seen from above. On a table in 3D, effects would lie in the wrong plane. A number that an ability changes only for as long as it lasts can be wrong until everything was shown.
- A deck for `CardTable` has at most 1,000 cards. A match has at most 1,000 too, with both decks and the tokens.
- [The parts for building decks](#look-for-cards-and-build-a-deck) draw no page, and know nothing of cards that a player owns or buys. Filling a deck looks at numbers and shared keywords, and does not know which cards work well together.
- A place lies still. Tables that turn and hands that scroll are not there.
- A table cannot be saved as it is. Keep the seed and what the players did, and play it again. A match does that for you.
- A guess does not remember. When a card went back to a hand where everybody saw it, the guess can still have another one there.

## Games with turns on a grid

Three parts help a game in which everybody stands on tiles or takes turns, such as a strategy game or a board game. A fourth one is a tool for you and is not in the game. Use only what you need:

| Part | What it does |
|---|---|
| `Shvlchck.Grids` | Finds every tile within reach and what can be seen, lets the player point at a tile, and moves the view over a map |
| `Shvlchck.TurnPlanning` | A computer opponent for any game with turns, also one without a grid |
| `Shvlchck.Battles` | [Battles in turns](#battles-in-turns) between two sides: blows, throws, pushes, conditions and an opponent, from files. It uses the first two |
| `tools/Shvlchck.Measuring` | Plays a game many times on several cores, and says how sure the result is |

The first three each need a line in the `.csproj` file of the game:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Grids/Shvlchck.Grids.csproj" />
```

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.TurnPlanning/Shvlchck.TurnPlanning.csproj" />
```

A tile is a `GridPlace` with a column and a row. Row 0 is the lowest one. The library has no map: yours can be a [tile map](#a-level-from-text), an array or a drawing made of text. The examples about tiles are parts of one small game, in the files that begin with `Steps` in `tests/Shvlchck.Samples.Tests/Guide`.

### Find everything within reach

Your game says what each tile costs. Write it as a `readonly struct`, which is faster:

<!-- from tests/Shvlchck.Samples.Tests/Guide/StepsMap.cs -->
```csharp
internal readonly struct StepsGround(StepsMap map) : IGridGround
{
    public int GetSteps(GridPlace tile)
    {
        return map[tile] switch
        {
            '#' => GridWays.Closed,
            'm' => 2,
            _ => 1,
        };
    }

    public bool EndsWay(GridPlace tile)
    {
        return false;
    }
}
```

`GridWays` then finds every tile that somebody can reach with their steps. Make it once and use it again:

<!-- from tests/Shvlchck.Samples.Tests/Guide/StepsGame.cs -->
```csharp
ways.Find(new StepsGround(map), walker, file.StepsInTurn);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/StepsGame.cs -->
```csharp
if (pointer.Tile is GridPlace tile && ways.IsReached(tile))
{
    ways.CopyWay(tile, way);
}
```

- `Reached` has all tiles within reach, `GetSteps` says what the way to one of them costs, and `CopyWay` gives the tiles of that way, from the start to the goal. `FindFirstStep` says where to go first to the nearest tile that somebody wants, such as a treasure.
- Ways go left, right, up and down, and never slanting.
- `EndsWay` is true for a tile that somebody can enter but not leave in the same turn, such as one beside an enemy.
- Somebody who stands on several tiles is a `GridArea`, a square. `Find` takes one too, and gives the tiles that its lower left corner can reach.
- A tile where a friend stands can be passed but not chosen: let `GetSteps` give its steps, and check it yourself before the player may go there.

**`GridWays` or `WayFinder`?** Use `GridWays` when somebody goes from tile to tile, tiles take a different number of steps, or you need everything within reach. Use the [`WayFinder`](#find-the-way-around-walls) when somebody walks freely through a tile map and only needs to know where to put their feet next, above all when many of them have the same goal.

### See from a tile

What hides is a struct of your game as well:

<!-- from tests/Shvlchck.Samples.Tests/Guide/StepsMap.cs -->
```csharp
internal readonly struct StepsCover(StepsMap map) : IGridCover
{
    public bool Contains(GridPlace tile)
    {
        return map.Contains(tile);
    }

    public bool Hides(GridPlace tile)
    {
        return map[tile] == '#';
    }
}
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/StepsGame.cs -->
```csharp
Array.Clear(seen);
GridSight.MarkSeen(new StepsCover(map), new GridArea(walker, 1), file.Sight, map.Columns, seen);
```

- `seen` is a `bool[]` with one place for each tile: the row times the number of columns, plus the column.
- `MarkSeen` only adds. Call it once for each member of a side to get what the whole side sees.
- A tile that hides is seen itself, but nothing behind it. `GridSight.MostDistance` is the farthest that anybody can see.
- `GridLine.IsClear` says whether a straight line between two tiles is free, such as for a throw.

### Remember what each side has seen

In many games nobody sees the whole map. A `SideView` is the game as one side knows it: for each tile whether the side sees it now, has seen it before or never, what the tile was like then, and whom it knows about. The picture and the computer player get only this, so they cannot give a secret away.

Your game answers a few questions with a struct, and it may tell the whole truth:

<!-- from tests/Shvlchck.Samples.Tests/Guide/StepsSight.cs -->
```csharp
public char GetTile(GridPlace tile)
{
    return map[tile];
}

public SightPiece GetPiece(int piece)
{
    return new SightPiece(people[piece].Side, new GridArea(people[piece].Place, 1), sight);
}

public StepsPiece Describe(int piece, int side)
{
    return new StepsPiece(people[piece].Side == side ? people[piece].Coins : null);
}
```

`Describe` says what a side may know about somebody whom it sees. Here, only their own side knows how many coins they carry. Make a view for each side, and let it look after every change, also after each step of somebody who walks:

<!-- from tests/Shvlchck.Samples.Tests/Guide/StepsSight.cs -->
```csharp
foreach (SideView<char, StepsPiece> view in Views)
{
    view.Look(new StepsWorld(map, People, sight));
}
```

- `GetTile` has the `Sight`, which is `Hidden`, `Remembered` or `Seen`, and the `Tile`. A remembered tile stays as it was when it was last seen, so a door can be open there in the meantime. A hidden tile always has the default value.
- `Pieces`, `FindPieceAt` and `FindPiece` have only those whom the side knows about now: its own people, and others whom it sees.
- **Draw, count, report and plan only from the view.** A sound or a pause can give a secret away too: play none for something that the player does not see.
- `Look` returns true when a new tile came into sight. A game can stop somebody there who walks into the unknown.
- For [the planner](#a-computer-opponent), a view is copied with `CopyFrom` and compared with `IsSameAs`. Neither makes garbage.
- `Remember` gives back what a saved game knows, or what somebody finds on a map. `SeesEverything` turns hiding off.
- To test your game, change only something hidden and check that `IsSameAs` is still true.

[Common Ground](../../games/Spaces/src/TheComputersTurn/README.md) has a board game in which both sides look for blocks, and a key shows what the computer knows.

### Point at a tile, and move the view

A `GridPointer` is the tile that the player chooses with the mouse, the keys or a gamepad. A `MapCamera` is the view of a map that is larger than the window. Their settings can be parts of a data file:

<!-- from tests/Shvlchck.Samples.Tests/Guide/steps-game/steps.json -->
```json
  "pointing": { "secondsBeforeRepeat": 0.3, "secondsBetweenRepeats": 0.1 },
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/StepsGame.cs -->
```csharp
pointer = new GridPointer(file.Pointing, map.Columns, map.Rows, walker);
camera = new MapCamera(file.Camera, map.Columns, map.Rows, GetMiddle(walker));
```

Move both in each step, the pointer first:

<!-- from tests/Shvlchck.Samples.Tests/Guide/StepsGame.cs -->
```csharp
pointer.Step(
    new GridPointerInput
    {
        StepsRight = (input.IsDown("move-right") ? 1 : 0) - (input.IsDown("move-left") ? 1 : 0),
        StepsUp = (input.IsDown("move-up") ? 1 : 0) - (input.IsDown("move-down") ? 1 : 0),
        MousePlace = input.MousePosition is Vector2 mouse ? camera.FindPlace(mouse, input.ScreenSize) : null,
        IsMouseUsed = input.HasMouseMoved || input.WasPressed("menu-click"),
    },
    time.StepSeconds);
camera.Step(
    new MapCameraInput
    {
        Steering = new Vector2(
            input.GetStrength("view-right") - input.GetStrength("view-left"),
            input.GetStrength("view-up") - input.GetStrength("view-down")),
        Mouse = pointer.IsLedByMouse ? input.MousePosition : null,
        TileToShow = pointer.IsLedByMouse ? null : pointer.Tile,
        ScreenSize = input.ScreenSize,
    },
    time.StepSeconds);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/StepsGame.cs -->
```csharp
frame.UseCamera(camera.GetCamera(frame.Blend, frame.ScreenSize));
```

- `Tile` is null while the mouse is outside the map. `IsLedByMouse` says whether the player used the mouse last. Show the way back to them in that form, such as "Click" or "Press Enter".
- The view goes with the keys, and with a mouse at the edge of the window. `TileToShow` is a tile that it goes to by itself, such as the chosen one, or an enemy who does something.
- It never shows more than `spaceAroundMap` beyond the map. A map that is smaller than the window is in the middle.

### A computer opponent

A `TurnPlanner` plays any game with two sides that take turns. It puts whole turns together, imagines the best answer of the other side to the most promising ones, and chooses the turn that is best after that answer. Your game tells it about itself through `ITurnGame`. This is a whole game, in which two people take coins from the ends of a row. The class `RowSituation` in the same file holds what changes:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RowGame.cs -->
```csharp
public void Copy(RowSituation from, RowSituation to)
{
    (to.First, to.Last, to.Turn, to.TakenInTurn) = (from.First, from.Last, from.Turn, from.TakenInTurn);
    from.Points.CopyTo(to.Points, 0);
}

public int GetTurn(RowSituation situation)
{
    return situation.Turn;
}

public int GetSide(RowSituation situation)
{
    return situation.Turn % 2;
}

// It stays empty when no coin is left, so the planner knows that the game is over.
public void ListMoves(RowSituation situation, bool isAnswer, List<RowEnd> moves)
{
    if (situation.First <= situation.Last)
    {
        moves.Add(RowEnd.Left);
        moves.Add(RowEnd.Right);
    }
}

public bool TryMove(RowSituation situation, RowEnd move)
{
    int coin = move == RowEnd.Left ? coins[situation.First++] : coins[situation.Last--];
    situation.Points[GetSide(situation)] += coin;
    situation.TakenInTurn++;

    if (situation.TakenInTurn == coinsInTurn || situation.First > situation.Last)
    {
        situation.TakenInTurn = 0;
        situation.Turn++;
    }

    return true;
}

public int Judge(RowSituation situation, int side)
{
    return situation.Points[side] - situation.Points[1 - side];
}
```

`GetKey` gives equal situations the same number, so that the planner looks at each only once. Let it think a little in each step, so that the picture never stops:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RowOpponent.cs -->
```csharp
private readonly TurnPlanner<RowSituation, RowEnd> planner = new(game);

public void BeginTurn(RowSituation situation)
{
    planner.Begin(situation, settings, random);
}

/// <summary>Thinks for one step of the game.</summary>
/// <returns>The moves of the turn, or null while it still thinks.</returns>
public IReadOnlyList<RowEnd>? Step()
{
    planner.Step(situationsPerStep);
    return planner.IsDone ? planner.ChosenPlan.Moves : null;
}
```

- **It counts situations and not time.** So the same game and the same random numbers give the same turn on every computer. With a larger `situationsPerStep` it is done sooner, but each step takes longer.
- `TurnPlannerSettings` make it better or worse, and can be a part of a data file. `PlansAnswered` of 0 is a player who never thinks about the answer. With a larger `AlmostEqual` it chooses by chance among turns that are nearly as good, so that it is not always the same.
- Its strength is in `Judge`. Count what matters in your game, such as who is hurt, who stands safely and how near the goal is, with whole numbers.
- `ListMoves` can leave out moves that are never useful, above all when `isAnswer` is true. Fewer moves mean that it sees more.
- `Plans` has the turns that it compared, with a score and the answer that it expects. Show them with a development key when you do not understand what it does.
- **It must not cheat.** When something is hidden, give `Begin` a situation that holds only what its side knows. When it matters what the hidden things could be, let it [guess](#guess-what-is-hidden).

### Guess what is hidden

In a [card game](#card-games), much depends on what the other side could hold. Then give the planner several situations that could all be true, with `BeginWithGuesses`. It tries each of its best turns in every one of them, imagines the best answer there, and chooses the turn that is best on average. In this small game, both sides hold keys that the other one does not see. The game makes a guess only from what its side knows, and chance fills in the rest:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BoxGame.cs -->
```csharp
public BoxSituation Guess(bool[] ownKeys, int otherKeyCount, RandomNumbers random)
{
    BoxSituation guess = CreateSituation();
    ownKeys.CopyTo(guess.Keys[0], 0);
    int[] boxes = [.. Enumerable.Range(0, coins.Length)];
    random.Shuffle(boxes);

    foreach (int box in boxes.Take(otherKeyCount))
    {
        guess.Keys[1][box] = true;
    }

    return guess;
}
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/BoxOpponent.cs -->
```csharp
public int ChooseBox(bool[] ownKeys, int otherKeyCount)
{
    List<BoxSituation> guesses = [];

    for (int count = 0; count < guessCount; count++)
    {
        guesses.Add(game.Guess(ownKeys, otherKeyCount, random));
    }

    planner.BeginWithGuesses(guesses, settings, random);
    planner.Step(int.MaxValue);
    return planner.ChosenPlan.Moves[0];
}
```

- **Everything that the side knows must be the same in every guess,** such as its own cards, the table and how many cards the other one holds.
- Ten guesses are a good start. They share the limit in `MostSituations`, so it has to be about ten times as high. Without answers, only the first guess counts, and one is enough.
- When something hidden comes to light in the middle of a turn, such as a new card on the table, forget the rest of the plan and begin again with new guesses.
- **Take the random numbers for the guesses from another seed than the one that shuffled the cards.** Otherwise a guess can be the real thing.
- `Outcomes` of a plan has the answer and the score in each guess. `Answer` and `Situation` are those of the first one, and `Score` is the average.
- Test that it cannot cheat: change only what is hidden, and check that it still makes the same plan.
- With the cards of the engine, [`FillWithGuess`](#what-one-side-may-see) makes such a guess.

### Measure whether a game is fair

A few games by hand do not show whether the first player has an advantage, or whether a new number helps. Let the computer play against itself. Make a small console program beside the game that refers to `tools/Shvlchck.Measuring`. `RowMeasuring.cs` in `tests/Shvlchck.Samples.Tests/Guide` is a small one. The game itself never refers to it.

The program needs one method that plays a whole game without a window. It gets what is compared and the number of the game, and everything in it must follow from the two, so that any game can be played again:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RowMeasuring.cs -->
```csharp
private static int Play(RowContest contest, int number)
{
    RandomNumbers random = new(number);
```

A question has a goal, and a way to find the answer in the games:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RowMeasuring.cs -->
```csharp
RowContest equal = new("equal", Careful, Careful);
RowContest careful = new("careful", Careful, Greedy);
Question<RowContest, int>[] questions =
[
    new("equal", "Two equal players win equally often", "45 to 55", new Goal(45, 55), [equal], games => MeasureWins(games[equal])),
    new(
        "careful",
        "Whoever thinks about the answer wins",
        "more than 50",
        new Goal(50, null) { IsMoreThanLeast = true },
        [careful],
        games => MeasureWins(games[careful])),
];

Measurement<RowContest, int> measurement = new([equal, careful], gamesOfEach, Play, cores);
MeasuredGames<RowContest, int> played = measurement.Finish();

StringBuilder report = new();
ReportText.AddQuestions(report, "Contest", questions, played);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/RowMeasuring.cs -->
```csharp
private static MeasuredShare MeasureWins(IReadOnlyList<int> leads)
{
    int[] decided = [.. leads.Where(lead => lead != 0)];
    return MeasuredShare.OfYesAndNo(decided.Count(lead => lead > 0), decided.Length);
}
```

The report is a table in Markdown. It says for each question what came out, between which values the true one very likely is, and whether the goal was reached.

- **"Close" means that more games are needed** before you can trust the answer, whether it says yes or no. Four times as many games make the range half as wide.
- `MeasuredShare.OfYesAndNo` is for something that happens or not, `OfRatio` for two sums, such as how many blows were hits, and `OfAverage` for the average of a number, times 100, such as by how much one player does better than another in the same games.
- `Begin()` plays a few games first and says how long all of them will take.
- The number of cores never changes the result.
- Change one number of the game at a time, and measure with the same game numbers before and after.

### Battles in turns

`Shvlchck.Battles` has the rules of a battle between two sides on tiles: who can go where, blows, throws, charges, pushes, conditions such as dazed, who comes later, and when it is over. It says beforehand exactly what an action will do, and the computer can play the other side. There is no chance in it, so what was foreseen always happens.

**This, or rules of your own?**

| Take | When |
|---|---|
| `Shvlchck.Battles` | A few people on each side go some tiles and do one thing in a turn, as in most tactics games |
| `Shvlchck.Grids` with rules of your own | A board game, a puzzle, or anything in which the ground changes, pieces are put down, or a turn is something else. The computer opponent above works there too |
| `Shvlchck.Fights` | Everybody moves at the same time. See [Fights and enemies](#fights-and-enemies) |

Add it to the `.csproj` file of the game:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Battles/Shvlchck.Battles.csproj" />
```

The next examples are one small game, in which a guard and an archer hold a gate against wolves. Its code is in `GateGame.cs` in `tests/Shvlchck.Samples.Tests/Guide`. **`fighters.json`** says who there is and what they can do. Several battles can share it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/gate-game/fighters.json -->
```json
  "fighters": {
    "guard": { "health": 6, "steps": 4, "actions": ["spear", "shield"] },
    "archer": { "health": 4, "steps": 4, "actions": ["bow", "bandage"] },
    "wolf": { "health": 3, "steps": 5, "actions": ["bite"] }
  },
  "actions": {
    "spear": { "way": "beside", "damage": 2, "pushTiles": 1, "damageWhenPushedAgainst": 1 },
    "shield": { "way": "self", "condition": "shielded" },
    "bow": { "way": "throw", "reach": 5, "damage": 1 },
    "bandage": { "way": "beside", "for": "friends", "heals": 2, "uses": 1 },
    "bite": { "way": "beside", "damage": 1 }
  },
  "conditions": {
    "shielded": { "turns": 1, "moreDamageTaken": -1 }
  }
```

- **`way`** is `beside` for the next tile, `throw` over a clear line, `charge` for a run straight ahead that ends at the target, or `self`.
- **`for`: `friends`** makes an action for the own side. Without it, it is for the others.
- A condition lasts for `turns` of whoever has it. It can change the steps and the damage, forbid going, or let somebody miss a turn.
- With `runSteps`, somebody goes farther when they do nothing else in that turn. With `"size": 2`, somebody stands on two by two tiles.

**`battle.json`** has the map, the aim, and who comes later:

<!-- from tests/Shvlchck.Samples.Tests/Guide/gate-game/battle.json -->
```json
  "aim": { "kind": "holdOut", "lastRound": 6 },
  "legend": {
    ".": {},
    "#": { "isClosed": true, "stopsThrows": true },
    "~": { "steps": 2 },
    "x": { "mark": "forest" },
    "G": { "fighter": "guard" },
    "A": { "fighter": "archer" },
    "w": { "fighter": "wolf", "side": "enemies" }
  },
  "rows": [
    "####......xx",
    "#..#..~~..w.",
    "#A..G.~~....",
    "#..#......w.",
    "####........"
  ],
  "arrivals": [
    { "round": 3, "mark": "forest", "fighter": "wolf", "levels": ["normal", "hard"] }
  ]
```

- **`kind`** of the aim is `driveOff`, `holdOut` or `keepSafe`, which also names a `fighter`. Every battle ends after `lastRound` at the latest.
- Each character of the drawing is a tile, a mark, or a fighter who stands there at the beginning. Without `side`, a fighter is one of the `heroes`.
- When all marks of an arrival are taken, whoever should come waits for the next round.

The game makes the battle, somebody who chooses for the player, and an opponent:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GateGame.cs -->
```csharp
FightersFile fighters = FightersFile.Load(start.Data, "fighters.json");
BattleFile file = BattleFile.Load(start.Data, "battle.json", fighters);
battle = new Battle(fighters, file, BattleLevel.Normal);
chooser = new BattleChooser(battle, Pointing);
opponent = new BattleOpponent(battle, start.Random);
```

**Everything that happens is a `BattleCommand`.** The chooser and the opponent only give commands, and your game does them one after the other. So it can show each one before the next happens:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GateGame.cs -->
```csharp
// Each command is shown for a moment before the next one happens.
secondsToWait -= time.StepSeconds;

if (secondsToWait > 0f || battle.End != BattleEnd.None)
{
    return;
}

if (waiting.Count == 0)
{
    AddCommands(chooser.IsTurn ? chooser.Step(ReadChoice(input), time.StepSeconds) : Think());
}

if (waiting.TryDequeue(out BattleCommand command))
{
    events = battle.Do(command);
    secondsToWait = SecondsPerCommand;
}
```

`Do` gives a list of what happened, in its order: `Went`, `Acted`, `LostHealth`, `WasPushed`, `WentOut` and others. Start your pictures and sounds from it.

**The player** chooses with the mouse, the keys or a gamepad:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GateGame.cs -->
```csharp
private BattleChooserInput ReadChoice(InputState input)
{
    return new BattleChooserInput
    {
        Pointer = new GridPointerInput
        {
            StepsRight = (input.IsDown("move-right") ? 1 : 0) - (input.IsDown("move-left") ? 1 : 0),
            StepsUp = (input.IsDown("move-up") ? 1 : 0) - (input.IsDown("move-down") ? 1 : 0),
            MousePlace = input.MousePosition is Vector2 mouse ? FindPlace(mouse, input) : null,
            IsMouseUsed = input.HasMouseMoved || input.WasPressed("menu-click"),
        },
        IsConfirmed = input.WasPressed("choose"),
        IsCancelled = input.WasPressed("back"),
        StepsToAction = input.WasPressed("next-action") ? 1 : 0,
        StepsToFighter = input.WasPressed("next-person") ? 1 : 0,
        EndsTurn = input.WasPressed("end-turn"),
    };
}
```

After each step, the `BattleChooser` says what to draw: `Fighter` is who is chosen, `Places` where they can go, `Targets` whom they can reach, also after going, and `Way` the tiles in between. **`Forecast` says what the choice would do** before the player confirms it. When nothing can be done, `Refusal` names the reason, such as `TargetIsTooFar`, for a text of your game:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GateGame.cs -->
```csharp
// One small box for each point of health. What the choice would take away is dark.
BattleEffect? effect = chooser.Forecast?.Effects.FirstOrDefault(effect => effect.Fighter == fighter.Number);

for (int point = 0; point < fighter.Health; point++)
{
    bool isLost = effect is not null && point >= effect.HealthAfter;
    DrawBox(frame, middle + new Vector2((point * 0.14f) - 0.35f, 0.42f), new Vector2(0.1f), isLost ? Color.Black : Color.White);
}
```

**The computer** thinks a little in each step:

<!-- from tests/Shvlchck.Samples.Tests/Guide/GateGame.cs -->
```csharp
private IReadOnlyList<BattleCommand> Think()
{
    if (!isThinking)
    {
        opponent.Begin();
        isThinking = true;
    }

    // It thinks a little in each step, so the picture never stops.
    opponent.Step();
    isThinking = !opponent.IsReady;
    return opponent.IsReady ? opponent.Commands : [];
}
```

It plays without any settings. The level that the battle was made with says how far it looks and how careful it is. When it should care about other things, add `opponent` to `fighters.json`.

- **Ask before you do something of your own:** `battle.Check(command)` gives the reason why not, and `battle.Foresee(commands)` the whole result. Both use the same code as `Do`, so they never disagree.
- **Take back:** `BattleCommand.TakeBack` brings somebody back who went and has done nothing else yet. The chooser does it with `IsCancelled`.
- **Save:** `battle.Save()` gives a `SavedBattle`, which can be a part of a data file of your game. `Battle.Continue` goes on from there.
- **Test it without a window:** `ReportState` writes the whole battle into the state of the game. The same files, commands and random numbers always give the same battle.
- With `driveOff`, a clever opponent may keep the last one away from the heroes until the rounds run out, because then it wins. `holdOut` and `keepSafe` make it come.

#### Show a battle

`BattleTurns` in `Shvlchck.Battles` does what the game above does by hand: it hands the turn to the player or lets the computer think, and waits until the picture has shown everything. `Shvlchck.BattleViews` draws it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BarnGame.cs -->
```csharp
picture = new BattlePicture(start.Data, look.Battle, BarnLook.FileName, "ground.json", file, battle, devices.Graphics, stepsPerSecond);
words = new BattleWords(look.Texts, look.Battle, BarnLook.FileName);
sounds = new BattleSounds(start.Data, look.Sounds, devices.Mixer);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/BarnGame.cs -->
```csharp
picture.Step(turns.Events, turns.Way);
```

| Part | What it does |
|---|---|
| `BattlePicture` | Draws the map, everybody on it, and what the choice of the player would do. `FindPlace` says where on the map the mouse is |
| `BattleShow` | Shows one event after the other, although the rules have decided long before. `IsShowing` is true until then |
| `BattleWords` | Writes the lines above and below, such as what an action would do. All sentences come from a file |
| `BattleSounds` | Plays a sound for each action and for what happens |

Figures, colors, times and sentences are in `look.json` of this small battle, which `BarnGame.cs` shows with pictures of the library. Its data is in the folder `barn-game` beside it. To let a player choose, [add](#take-places-from-common-ground) the place `fights/on-a-grid`, which has the same battle with blocks.

### What the parts for games with turns cannot do

- A battle has no chance, no cover, no areas that hit several at once, nobody who is hidden, no more than two sides, and nothing that hurts in every turn. Nobody strikes back in the turn of the other side. Everybody stands on a grid, so a party in a row against a monster is not possible.
- Tiles are squares. There are no hexagons, no slanting steps and no floors above each other. An area is always as wide as it is high.
- `GridWays` looks at every tile within reach. For one far goal on a huge map it does more work than needed.
- Nobody sees farther than 12 tiles, counted like steps, and a tile hides completely or not at all.
- A `SideView` remembers tiles, but not where somebody was seen last. It knows no lamps, no noises and no smell. `Shvlchck.Battles` does not use it, so nobody is hidden in its battles.
- `MapCamera` does not zoom or turn. Buttons are in your game.
- The opponent is for two sides that take whole turns. It thinks one turn and one answer ahead, so it is good at games where position and numbers count, and weak in chess. It has no notion of chance. Of what is hidden it knows only your guesses. It puts its own turn together in the first guess, and it draws no conclusions from what the other side did or did not do.
- The tool for measuring is only in the engine's repository. A game [in a folder of its own](#where-the-game-is) cannot refer to it.

## Stories with scenes and large figures

A **scene** is a talk in which something also happens: people come in and leave, look at each other, feel something, and the picture waits a moment. The player can go back to the last choice, let it go on by itself, and skip what was read before. A **large figure** is a person in big pixel art, made of parts, who blinks, breathes, turns to whoever speaks and moves the mouth. Both were made for a visual novel, but they fit any game in which people talk.

They are two libraries, and neither needs the other. Take only what your game uses:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Figures/Shvlchck.Figures.csproj" />
<ProjectReference Include="../../../src/Shvlchck.Scenes/Shvlchck.Scenes.csproj" />
```

Use a [conversation](#talk-to-people) when people only talk, and a scene when more happens or when a story goes over several scenes. The examples here are from a small game seen from above. A girl walks to a smith, and then both are there as large figures: `MarketGame.cs` with its folder `market-game`, both in `tests/Shvlchck.Samples.Tests/Guide`.

### A scene

A scene has the same parts, choices and facts as a conversation. What is new stands in `before`: a list of **directions**, which happen one after the other before the words appear.

<!-- from tests/Shvlchck.Samples.Tests/Guide/market-game/scenes/bucket.json -->
```json
"take": {
  "sets": ["has-bucket"],
  "lines": [{ "before": [{ "bucketTo": "girl" }], "who": "girl", "feeling": "glad", "says": "I will find out." }],
  "goTo": "end"
},
```

- Each direction is exactly one thing: `enter` (with `at` for the spot), `leave`, `who` with `lookAt` or with `feels`, `changePlace`, `wait` or `playSound`. `bucketTo` is one that this game added.
- `who` is a name from the cast, and `feeling` is how the line is said. The face shows it too.
- A scene ends with `next`, a list of ways to other scenes, or with `ending`, the name of an ending. A file such as `story.json` lists all scenes of a story, with the first one at the top.
- The schema is `schemas/scene.schema.json` in the engine. With directions of your own, save one for your game, as with your other [data files](#data-files).

Say who can be there and what the story may use, and read it in the constructor. This finds every wrong way and fact, every wrong name in the lists that you give, and every text that does not fit into the box. A list that you leave out, such as `Voices` or `Sounds`, is not checked. `Places` is different: without it, a scene that names a place is a mistake:

<!-- from tests/Shvlchck.Samples.Tests/Guide/MarketGame.cs -->
```csharp
StorySettings settings = new()
{
    Cast = Cast,
    Looks = [new SceneLook(market.Box)],
    Faces = [.. faces.Feelings.Keys],
};
story = Story.Load(data, "story.json", settings, SceneFormat.Create(MarketJson.Default.SceneFile));
```

Without directions of your own, leave out the last argument. A `SceneReader` tells the story. It begins with the facts that your game remembers:

<!-- from tests/Shvlchck.Samples.Tests/Guide/MarketGame.cs -->
```csharp
SceneReaderSettings settings = new()
{
    Box = market.Box,
    Font = measuringFont,
    SelfReading = market.SelfReading,
    StepsPerSecond = stepsPerSecond,
};
reader = new SceneReader(StoryProgress.Begin(story, [.. facts]), settings, isNew: true);
```

Give it what the player does in every step. When `Ending` is there, the story is over, and `Facts` has everything that happened:

<!-- from tests/Shvlchck.Samples.Tests/Guide/MarketGame.cs -->
```csharp
ConversationInput words = new(input.WasPressed("use"), input.WasPressed("move-up"), input.WasPressed("move-down"));
scene.Step(new SceneInput(words, input.WasPressed("go-back") ? SceneCommand.GoBack : null));

if (scene.Progress.Ending is not null)
{
    facts.UnionWith(scene.Progress.Facts);
```

Draw `reader.Box` with a `ConversationPainter` while `IsBoxVisible` is true. `reader.Stage` says who is there, where, and what they look at and feel.

- **A direction of your own** is a record that inherits `StageDirection`, as `MarketDirection` in `MarketFiles.cs` shows. What the story has to remember of it is a *mark* on somebody: `stage.Mark("girl", "bucket")`. Going back, skipping, saved games and the test below then know it.
- **Sounds, and things to do in the middle of a scene**, are the work of an `IDirectionHandler`, which goes into `Directions` of the settings.
- **Voices** need an `ILineSpeaker` in `Speaker`, a small class around your [`SpeechPlayer`](#speak-with-a-voice).
- **Saving**: `reader.Progress.Position` is the whole story in a few numbers. `StoryBook` saves it in slots, `StoryProgress.Continue` goes on with it, `ReadLines` remembers what can be skipped, and `Chapters` remembers the way to each chapter. Save whenever `reader.IsTimeToSave` is true: then whatever has not happened yet, such as a task for the player, still happens after loading.
- **Everything said so far** is `reader.Progress.ListSaid()`. A `SaidPage` lets the player move in it, and a `SaidPagePainter` draws it.
- A `StoryRule` sets a fact when several others are right, for what a file cannot say, such as "two of these three".

Always let a test try every way through the story. It finds people who speak without being there, choices that are never open, and endings that nobody can reach, and says which answers lead there:

<!-- from tests/Shvlchck.Samples.Tests/Guide/MarketGameTests.cs -->
```csharp
// The second set of facts is that of a player who has the bucket already.
StoryReport report = StoryExplorer.Explore(story, startingFacts: [["has-bucket"]]);

Assert.True(report.Mistakes.Count == 0, string.Join(Environment.NewLine, report.Mistakes));
```

`StoryWays.ReadAll` lists every single way with its ending, words and minutes, for questions such as how long the story is. It refuses a story in which the player can go around in a circle without any new fact, because its ways would never end.

### A person with two feelings

How people look with a feeling is a list of numbers in `faces.json`. A feeling needs only those that differ from the usual face:

<!-- from tests/Shvlchck.Samples.Tests/Guide/market-game/faces.json -->
```json
"feelings": {
  "glad": { "mouthCurve": 1, "chin": 1, "headTilt": 1, "breathSeconds": 3 },
  "sad": { "mouthCurve": -1, "chin": -2, "headForward": 2, "shoulders": -2, "breathSeconds": 5 }
},
```

`movement.json` says how fast everything moves, for everybody. Copy the one in `market-game`. A `FigureGroup` keeps several people together. It lets them walk in and out, makes room, and turns them to whoever speaks:

<!-- from tests/Shvlchck.Samples.Tests/Guide/MarketGame.cs -->
```csharp
FigureMember person = new() { Figure = MarketPerson.Figure, Room = 200f };
Dictionary<string, FigureMember> members = new() { ["girl"] = person, ["smith"] = person };
FigureStage stage = new() { Width = 1280f, UnitsPerPixel = FigureScale };
people = new FigureGroup(members, faces, movement, stage, stepsPerSecond);
```

In every step, say who is there and who speaks. Here that comes from a scene, but any game can fill in a `FigurePlace` with a name, a place, somebody to look at and a feeling:

<!-- from tests/Shvlchck.Samples.Tests/Guide/MarketGame.cs -->
```csharp
FigurePlace[] places =
[
    .. stage.People.Select(person => new FigurePlace(
        person.Name, person.Spot == StageSpot.Left ? 250f : 1030f, stage.FindLook(person.Name), stage.FindFeeling(person.Name))),
];

// Without a voice, the mouth moves with the letters. With one, take the MouthOpenness of its SpeechPlayer.
float mouth = scene.Box.Text.IsComplete ? 0f : scene.Box.Text.LettersShown / 4 % 2;
FigureSpeech speech = new(scene.Speaker, scene.Progress.Line?.Feeling, mouth);
```

Then call `people.Step(places, speech)`, or `people.Jump(places, speech)` when the story jumped and nobody should be seen walking. Draw everybody from the back to the front:

<!-- from tests/Shvlchck.Samples.Tests/Guide/MarketGame.cs -->
```csharp
float middle = people.FindPixel(figure, frame.ScreenSize.Width / scale, frame.Blend);
Vector2 foot = new((frame.ScreenSize.Width / 2f) + (middle * scale), frame.ScreenSize.Height);
float light = figure.Brightness.Get(frame.Blend);
pictures![figure.Name].DrawOnScreen(frame, figure.Movement!, foot, scale, frame.Blend, new Color(light, light, light));
```

- `Draw` puts them into the world instead, where one pixel of the picture is one unit.
- For a single person without a group, make a `FigureMovement` and give it a `FigureGoal` in every step.
- `people.IsCalm = true` is for players who want less movement: nobody sways, bobs or swings.

### What a figure needs

A figure is one picture with all parts, and a `FigureFile` that says what is where. How the picture is made does not matter: by a person in a drawing program, or by code as in `MarketPerson.cs`, which makes both without any file. `FigureFile.Load` and `FigurePicture.Load` read them from data files.

- **Heights** are pixels above the lower edge of the person: `HipsY`, `ShouldersY`, `NeckY` and `EyesY`. Below the hips nothing moves. `HeadHeight` is how high the head is above the neck.
- **Values** are the numbers that choose pictures, each with a range and a count. `HeadTurn` from -1 to 1 with 3 pictures has left, straight and right. Use only what your person has: this one has `HeadTurn`, `Lids`, `MouthCurve` and `MouthOpen`. For a number without pictures, nothing happens. `FigureValue` lists all of them.
- **Parts** go from the back to the front. Each says what it moves with (`Body`, `Head`, `Face` or `Brows`), which values choose its picture, and in `Cells` which picture shows each combination. The last value changes fastest. `Lefts` is its left edge for each step of its first value, so a face can go aside when the head turns.
- The smallest person that shows two feelings has a body, a head, eyes with 2 pictures and a mouth with 6: sad, straight and glad, each closed and open.
- In a test, `figure.FindMistakes(image.Width, image.Height)` has to be empty.

### Painted places

A **painted place** is one picture that fills the window, or a few that lie one behind the other. A light falls on it, things stand in it, and something flies through the air. Several places can share a picture, such as a hill by day and the same hill at night. It is a library of its own, `Shvlchck.PaintedPlaces`, and it needs no story. The examples are from `HillGame.cs` with its folder `hill-game`, in `tests/Shvlchck.Samples.Tests/Guide`.

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.PaintedPlaces/Shvlchck.PaintedPlaces.csproj" />
```

One data file has all places, with the schema `schemas/painted-places.schema.json`. A picture has layers from the back to the front, and the far ones move less. These are two places with one picture:

<!-- from tests/Shvlchck.Samples.Tests/Guide/hill-game/places.json -->
```json
"places": {
  "hill-by-day": { "picture": "hill", "light": "day", "things": [{ "thing": "door" }] },
  "hill-at-night": {
    "picture": "hill",
    "light": "night",
    "things": [
      { "thing": "moon", "shine": 1, "halo": 0.5 },
      { "thing": "door" },
      { "thing": "window", "shine": 1, "halo": 0.6, "lamp": { "color": "#ffc860", "reach": 90, "strength": 0.7 } }
    ],
    "air": ["fireflies"]
  }
}
```

- **Everything is counted in the pixels of the pictures,** from the middle of the lower edge of the view. `x` is negative on the left.
- **A light** has the color that falls on everything, and can change colors, `colorfulness` and dark corners. Leave out what stays as it was painted.
- **A thing** belongs to a picture and to one of its layers. A place says which of them it shows, and can put a thing somewhere else with `x` and `y`. `shine` keeps it bright in the dark, `halo` glows around it, and `lamp` lights what is near.
- **Air** is particles between the layers, such as rain, pollen or fireflies.
- With `instead`, a place shows as another one once a fact is true, such as a hill where the fire burns. `PaintedPlaceSet.FindShown` answers which one.

Load the places, and say where the player is:

<!-- from tests/Shvlchck.Samples.Tests/Guide/HillGame.cs -->
```csharp
places = PaintedPlaceSet.Load(start.Data, "places.json");
show = new PlaceShow(places, stepsPerSecond);
show.GoTo("hill-by-day");
```

Call `Step` once in each step. `aside` lets the view go a little to the left or right, here toward the player:

<!-- from tests/Shvlchck.Samples.Tests/Guide/HillGame.cs -->
```csharp
show.Step(aside: place / MostAside);
```

`GoTo` goes softly to the next place. Between two places with one picture, the light changes and things come and go. Before another picture it gets dark first. Then ask what is beside the player or below the mouse:

<!-- from tests/Shvlchck.Samples.Tests/Guide/HillGame.cs -->
```csharp
string? near = show.FindThingNear(place, reach: 20f);
string? used = input.WasPressed("menu-click") ? show.FindThing(input.MousePosition, input.ScreenSize)
    : input.WasPressed("menu-select") ? near
    : null;
```

A `PlacePainter` draws it. Make it in `Load`, and draw your people after it. `FindFeet` says where they stand, so that they move with the picture, and the light of the place falls on them too:

<!-- from tests/Shvlchck.Samples.Tests/Guide/HillGame.cs -->
```csharp
painter!.Draw(frame, show, frame.Blend);

// The same light falls on whoever is drawn now.
Vector2 feet = show.FindFeet(float.Lerp(placeBefore, place, frame.Blend), frame.Blend);
```

- `PlacePainter.PeopleLayer` is the layer for people. A layer of the picture with `"isInFront": true`, such as bushes, is in front of them.
- `GoTo(name, isAtOnce: true)` is for loading a saved game.
- `IsDimmed` makes the place darker, such as behind a menu or a large text. `IsCalm` is for players who want less movement.
- `Shake` and `AddBurst` are for a blow or a puff of dust.
- A mistake in the file, such as a thing of another picture, has the code `SHV40001`, and the message names its line.
- To let a [scene](#a-scene) lead through places, call `GoTo` with the place that its stage has. [Common Ground](../../games/Spaces/src/Story/README.md) has a walk through six places.

### What the parts for stories cannot do

- A story is told line by line. There are no lines that several people say at once, no choice with a time limit, and no more than three choices.
- Facts are set by parts, by a `StoryRule` or before the story begins. Nothing in a scene counts or calculates, and your game cannot set a fact in the middle of a scene.
- The stage has five spots, and people do not walk between them. They leave and come in again.
- The reader draws no places and plays no music. Show [painted places](#painted-places), or draw your own. For music, see [music that follows the game](#music-that-follows-the-game).
- A figure stands at the lower edge and shows its upper body. It has no legs that walk, no profile and no back, and its arms have only the pictures that you draw. Small people who walk are [animations](#an-animation).
- In a painted place, nobody walks by themselves and nothing is in the way. Your game moves people to the left and right. The view does not scroll through a picture that is wider than the window: it only goes a little aside.
- Text is in one language, and no word in it can have another color.

## Physics

The library `Shvlchck.Physics` moves balls and bodies. Balls roll, slide, bounce, spin and push each other on a ground of any shape. [Bodies](#a-body-and-a-look-along-a-line) are things that turn and are pushed at several points. [Cars](#cars-and-roads) are made with them. There are no people that walk and no 2D physics. A new game does not have the library. Add this line to the `.csproj` file of your game, and `using Shvlchck.Physics;` to the code:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Physics/Shvlchck.Physics.csproj" />
```

| Type | What it is |
|---|---|
| `PhysicsWorld` | Holds everything. Call `Step` once in each `Update` |
| `Ball` | A ball. Read where it is, and push it |
| `Surface` | Triangles that balls touch. Make it with a `SurfaceBuilder`. It never moves |
| `SurfaceMaterial` | How a surface feels: `Friction`, `RollingResistance` and `Bounciness`. It can be a property of your data files |
| `MovingSurface` | A surface that your game moves, such as a platform |
| `Area` | An upright box that notices balls and pushes nothing, such as a finish |
| `Contact` | A push that a ball or a body got from something, for sounds and sparks |
| `Body` | A thing that turns and that your game pushes at any place, such as a sled. It touches surfaces that never move, and other bodies. For cars there is [a library](#cars-and-roads) |
| `BodyShape` | The mass, the size, the balls and the bars of a body |
| `BodyBall` | A ball that is a fixed part of a body. A body touches the ground and walls only with these |
| `BodyBar` | A ball that was pulled along a line, such as the side of a car. Only other bodies touch it |
| `LineHit` | What `PhysicsWorld.LookAlong` found on a line: the place, the distance, the way that the surface faces and its material |

The next examples are parts of one small class. In a real game its numbers belong in a data file.

### A ball on a floor with a slope

<!-- from tests/Shvlchck.Samples.Tests/Guide/BallWorld.cs -->
```csharp
private static readonly SurfaceMaterial Wood = new() { Friction = 0.7f, RollingResistance = 0.02f, Bounciness = 0.3f };
```

A surface is made of triangles whose corners run counterclockwise, seen from the side that balls touch. This is the same as for a mesh, so use one `MeshData` for both:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BallWorld.cs -->
```csharp
// Two triangles for the floor and two for the slope. They share the corners 1 and 2, so they are connected.
public static MeshData GroundShape { get; } = new(
    [
        CreateCorner(-10f, 0f, 5f), CreateCorner(4f, 0f, 5f), CreateCorner(4f, 0f, -5f), CreateCorner(-10f, 0f, -5f),
        CreateCorner(10f, 2f, 5f), CreateCorner(10f, 2f, -5f),
    ],
    [0, 1, 2, 0, 2, 3, 1, 4, 5, 1, 5, 2]);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/BallWorld.cs -->
```csharp
// The same shape is drawn and touched, so the two always fit together.
private static Surface CreateSurface(MeshData shape)
{
    SurfaceBuilder builder = new();

    for (int index = 0; index < shape.Indices.Length; index += 3)
    {
        builder.AddTriangle(
            shape.Vertices[shape.Indices[index]].Position,
            shape.Vertices[shape.Indices[index + 1]].Position,
            shape.Vertices[shape.Indices[index + 2]].Position,
            Wood);
    }

    return builder.Build();
}
```

Add everything to the world once:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BallWorld.cs -->
```csharp
private readonly PhysicsWorld world = new() { Gravity = new Vector3(0f, -20f, 0f) };
private readonly Area goal = new(new Vector3(9f, 2f, -5f), new Vector3(10f, 5f, 5f));
private float platformTime;

public BallWorld()
{
    world.Add(CreateSurface(GroundShape));
    world.Add(Platform);
    world.Add(Ball);
    world.Add(goal);
    Ball.PlaceAt(Start);
}
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/BallWorld.cs -->
```csharp
public Ball Ball { get; } = new(radius: 0.5f, highestSpeed: 30f);

public MovingSurface Platform { get; } = new(CreateSurface(PlatformShape), PlatformNearEnd);
```

- Put everything fixed that a ball rolls across into **one** surface, with triangles that share whole edges and exactly equal corners. Then a ball never bumps into the seams. In this example the floor and the slope are one shape.
- Balls fall through the back of a triangle. If one falls through the floor, the corners run the wrong way around.
- `PlaceAt` puts a ball somewhere else, where it lies still. Never do this in every step. The position is the **center**, so add the radius to stand it on the ground.
- `Build(kickSpeed: 9f)` makes a bumper, which pushes away every ball that hits it.
- `BallBounciness` and `BallFriction` of the world are for balls that hit each other.

### Pushes, a moving platform and an area

<!-- from tests/Shvlchck.Samples.Tests/Guide/BallWorld.cs -->
```csharp
public void Step(Vector3 direction, float seconds)
{
    Ball.Push = direction * PushStrength;
    Platform.NextPosition = GetPlatformPlace(platformTime + seconds);

    world.Step(seconds);

    // The platform waits while it would crush the ball. Its timetable has to wait too.
    platformTime += seconds * Platform.MovedShare;

    foreach (AreaEvent areaEvent in world.AreaEvents)
    {
        if (areaEvent.Area == goal && areaEvent.IsEntry)
        {
            GoalCount++;
        }
    }

    if (Ball.Position.Y < LowestPlace)
    {
        Ball.PlaceAt(Start);
    }
}
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/BallWorld.cs -->
```csharp
// It goes to and fro, and starts and stops gently. The ball slides on a platform that starts with a jerk.
private static Vector3 GetPlatformPlace(float time)
{
    float evenShare = MathF.Abs((time / SecondsPerWay % 2f) - 1f);
    float gentleShare = evenShare * evenShare * (3f - (2f * evenShare));
    return Vector3.Lerp(PlatformFarEnd, PlatformNearEnd, gentleShare);
}
```

- `Push` works like gravity: it makes the ball that much faster in each second, until you change it. For one shove, such as a jump, add to `Velocity` once.
- `NextPosition` is where the platform is after the **next** step, not where it goes in the end. Set it in every step. A platform cannot turn or tilt.
- `MovedShare` is below 1 when the platform had to wait for a ball. Without the line above, it would hurry afterwards.
- To let balls roll onto a platform, make its top exactly as high as the ground and leave no gap.
- An area notices the **center** of a ball. `AreaEvents` has only what happened in the last step, and `BallsInside` of the area has who is in it now.
- `Contacts` of a ball lists the pushes of the last step, with `Position`, `Normal` and `Strength`. `Strength` is large for a hard hit and small for rolling. The same floor can be in the list several times. `OtherBall` and `MovingSurface` say what it was.

Draw between the last two steps, like everything that moves:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BallGame.cs -->
```csharp
frame.Draw(new MeshInstance(platform!, white!)
{
    Position = Vector3.Lerp(World.Platform.PreviousPosition, World.Platform.Position, frame.Blend),
});
frame.Draw(new MeshInstance(ball!, stripes!)
{
    Position = Vector3.Lerp(World.Ball.PreviousPosition, World.Ball.Position, frame.Blend),
    Rotation = Quaternion.Slerp(World.Ball.PreviousRotation, World.Ball.Rotation, frame.Blend),
});
```

### A body and a look along a line

A `Body` does nothing by itself but fall, turn and slide along the ground. Everything else comes from your game. This crate floats, because each corner looks down for the ground and pushes the crate away from it. The [cars of the engine](#cars-and-roads) stand on their wheels in the same way.

<!-- from tests/Shvlchck.Samples.Tests/Guide/HoverWorld.cs -->
```csharp
// Four balls stand for a flat crate that is 2.6 wide and long and 0.6 high.
private static readonly BodyShape CrateShape = new()
{
    Mass = CrateMass,
    Size = new Vector3(2.6f, 0.6f, 2.6f),
    Balls = [.. Corners.Select(corner => new BodyBall(corner, Radius: 0.3f))],
};
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/HoverWorld.cs -->
```csharp
private float GetPush(Vector3 corner)
{
    Vector3 down = -Crate.GetDirection(Vector3.UnitY);

    if (world.LookAlong(corner, down, LookDistance) is not LineHit hit)
    {
        return 0f;
    }

    float closeness = 1f - (hit.Distance / LookDistance);
    float fallingSpeed = -Crate.GetVelocityAt(corner).Y;
    float push = CrateMass * ((closeness * SpringPush) + (fallingSpeed * SpringCalming));

    // Without the maximum, a corner that moves away quickly would be pulled back.
    return MathF.Max(push, 0f);
}
```

The world makes its step after the pushes:

<!-- from tests/Shvlchck.Samples.Tests/Guide/HoverWorld.cs -->
```csharp
public void Step(float seconds)
{
    // First all corners look, and then all of them push. Otherwise the second one would already feel the push of the first.
    for (int index = 0; index < Corners.Length; index++)
    {
        pushes[index] = GetPush(Crate.GetPlace(Corners[index]));
    }

    for (int index = 0; index < Corners.Length; index++)
    {
        Crate.Shove(Vector3.UnitY * pushes[index] * seconds, Crate.GetPlace(Corners[index]));
    }

    world.Step(seconds);
}
```

- A body has its own axes: X to its right, Y up and Z to its back, so its front is `(0, 0, -1)`. `GetPlace` and `GetDirection` turn a place or a direction in the body into one in the world, and `GetVelocityAt` says how fast a place on the body moves.
- `Shove` changes the speed at once. It is a mass times a speed: a shove of `Mass * 3` through the middle makes the body 3 units per second faster. For a force that lasts, shove in every step with the force times the seconds.
- `GetMassAt` says how heavy the body is for a shove at a place. A shove of that mass times 2 makes this place 2 units per second faster, which is how a tire can stop a car from sliding sideways.
- `Size` is the box that decides how hard the body is to turn. `Balls` are what touches the ground. A thing that is thinner than the gap between two balls can get in there, so let them overlap.
- `Roughness` and `Springiness` of the shape multiply the friction and the bounciness of what the body touches.
- `LookAlong` sees surfaces from their front only, also moving ones, and no balls, bodies or areas. It is fast: a car of `Shvlchck.Cars` looks four times in each small step, once for each wheel.
- Computer drivers in [a race](#a-race-against-computer-drivers) use the same `Body` and the same pushes as the player.
- With springs, several small steps of the world in one step of the game are calmer than one long one. Then keep the position from before the first of them for drawing, because `PreviousPosition` belongs to the last small step.

### Bodies that push each other

Bodies in the same world push each other when they touch, and a heavy one pushes harder. Nothing has to be turned on. Give each long side a `BodyBar`, so that two bodies slide along each other. Without bars they touch with their balls, which catch on each other:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BumpWorld.cs -->
```csharp
// Balls for the ground, and a bar along each side for other sleds.
private static readonly BodyShape SledShape = new()
{
    Mass = 100f,
    Size = new Vector3(1.8f, 0.6f, 3f),
    Balls =
    [
        new BodyBall(new Vector3(-Side, 0f, -End), 0.3f), new BodyBall(new Vector3(Side, 0f, -End), 0.3f),
        new BodyBall(new Vector3(-Side, 0f, End), 0.3f), new BodyBall(new Vector3(Side, 0f, End), 0.3f),
    ],
    Bars =
    [
        new BodyBar(new Vector3(-Side, 0f, -End), new Vector3(-Side, 0f, End), 0.3f),
        new BodyBar(new Vector3(Side, 0f, -End), new Vector3(Side, 0f, End), 0.3f),
        new BodyBar(new Vector3(-Side, 0f, -End), new Vector3(Side, 0f, -End), 0.3f),
        new BodyBar(new Vector3(-Side, 0f, End), new Vector3(Side, 0f, End), 0.3f),
    ],
    Roughness = 0.1f,
};
```

The world says how much bodies bounce off each other and how strongly they rub:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BumpWorld.cs -->
```csharp
private readonly PhysicsWorld world = new()
{
    Gravity = new Vector3(0f, -20f, 0f),
    BodyBounciness = 0.3f,
    BodyFriction = 0.2f,
};
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/BumpWorld.cs -->
```csharp
// For the sound of a hit. The ground is in the list too, but it has no other body.
public static float GetHardestHit(Body sled)
{
    float hardest = 0f;

    foreach (Contact contact in sled.Contacts)
    {
        if (contact.OtherBody is not null)
        {
            hardest = MathF.Max(hardest, contact.Strength);
        }
    }

    return hardest;
}
```

- `Contacts` has only the pushes of the last step of the world. With several small steps in one step of the game, look after each of them, or you miss the short hits.
- Bars inside each other at the start are pushed apart gently. Still, put bodies where there is room.
- A look along a line does not see bodies. Your game knows where they are.

### What the physics cannot do

- Bodies go through balls, through moving surfaces and through areas. They touch only surfaces that never move, and each other.
- Nothing can be removed from a world. For a new level, make a new `PhysicsWorld`.
- Platforms go through the ground and through each other, and balls never push them.
- A moving surface only slides and never turns, so there are no windmill blades, flippers or paddles that turn and hit balls. A `Body` turns, but balls go through it. A gate or a platform that slides in time can often take their place.
- It is made for some dozens of balls. A big heap of them takes much time and never lies completely still.
- It cannot tell what is inside a space. It can only look [along a line](#a-body-and-a-look-along-a-line), and that finds only surfaces.

## Cars and roads

These parts help a game in which somebody drives. Use only what you need:

| Part | What it does |
|---|---|
| `Shvlchck.Cars` | A car with four wheels, springs, gears, brakes and tires that can slide. It moves in a world of the [physics](#physics) |
| `Shvlchck.ChaseCameras` | A camera that stays behind something that turns, such as a car, and never goes through a wall |
| `Shvlchck.Roads` | Builds a road, the land beside it, walls and buildings from a few points, and says where on the road something is |
| `Shvlchck.Roadsides` | Finds places beside a road for [trees, signs, posts and other things](#things-beside-the-road) |
| `Shvlchck.Races` | [A race against computer drivers](#a-race-against-computer-drivers), with a countdown, laps, places and a finish |
| `Shvlchck.RaceViews` | [A map of the track, a speed dial, and the words of a race](#show-a-race) |
| `Shvlchck.Courses` | [A clock with laps and checkpoints](#a-clock-with-checkpoints-for-any-game), also for games without cars |

Each needs a line in the `.csproj` file, and so does the physics:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Cars/Shvlchck.Cars.csproj" />
<ProjectReference Include="../../../src/Shvlchck.ChaseCameras/Shvlchck.ChaseCameras.csproj" />
```

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Physics/Shvlchck.Physics.csproj" />
<ProjectReference Include="../../../src/Shvlchck.Roads/Shvlchck.Roads.csproj" />
```

The next examples are parts of one small game with a road that goes around, a car of boxes and laps. Its code is in the files that begin with `Drive` in `tests/Shvlchck.Samples.Tests/Guide`, and its data in the folder `drive-game` there. The race further below is on the same road, and its code is in the files that begin with `Race`. `games/Spaces/src/Racing` shows both with more around them.

### A road from a few points

A road is a line of points that goes around once and comes back to the first one. Between them it is straight, and each point is a corner. Its `radius` says how round it is, and without one it is as round as its neighbors allow. This is a `RoadPlan`, which can be the type of a property in your data file:

<!-- from tests/Shvlchck.Samples.Tests/Guide/drive-game/drive.json -->
```json
"road": {
  "surface": "asphalt",
  "edgeSurface": "curb",
  "groundSurface": "grass",
  "points": [
    { "name": "start", "x": 0, "z": 10, "height": 0, "width": 10 },
    { "name": "hill", "x": 0, "z": -60, "height": 5, "width": 10 },
    { "name": "far", "x": 90, "z": -90, "height": 5, "width": 10, "radius": 25 },
    { "name": "home", "x": 90, "z": 60, "height": 0, "width": 12 },
    { "name": "near", "x": 0, "z": 60, "height": 0, "width": 10 }
  ],
  "stretches": [{ "from": "hill", "to": "far", "leftWall": true }],
  "hills": [{ "x": -70, "z": -60, "radius": 50, "height": 12 }],
  "buildings": [
    {
      "height": 7,
      "surface": "brick",
      "outline": [{ "x": 30, "z": 0 }, { "x": 30, "z": -20 }, { "x": 55, "z": -20 }, { "x": 55, "z": 0 }]
    }
  ]
}
```

`stretches` give a part of the road another surface or walls, `hills` raise the land beside it, and `buildings` stand on it. What a surface such as `grass` is, only your game knows. `RoadBuildSettings` has the sizes that all roads of a game share, such as how high a wall is. Look for mistakes when you read the file, because a road can be impossible, such as a corner that is too tight:

<!-- from tests/Shvlchck.Samples.Tests/Guide/DriveFile.cs -->
```csharp
public static DriveFile Load(GameData data)
{
    DriveFile file = data.Read(FileName, Format);
    IReadOnlyList<string> mistakes = RoadBuilder.FindMistakes(file.Road, file.Building, [.. file.Surfaces.Keys]);

    if (mistakes.Count > 0)
    {
        throw new ShvlchckException("DRIVE1", $"{FileName}: {string.Join(Environment.NewLine, mistakes)}");
    }

    return file;
}
```

`RoadBuilder.Build` makes the land once, when a track begins:

<!-- from tests/Shvlchck.Samples.Tests/Guide/DriveWorld.cs -->
```csharp
world = new PhysicsWorld { Gravity = new Vector3(0f, -file.Gravity, 0f) };
Land = RoadBuilder.Build(file.Road, file.Building);
world.Add(BuildSurface(Land.Ground));
world.Add(BuildSurface(Land.Walls));
```

It gives triangles with the names of their surfaces. Put the same ones into the physics and into a mesh, so the wheels stand on what the player sees:

<!-- from tests/Shvlchck.Samples.Tests/Guide/DriveWorld.cs -->
```csharp
private Surface BuildSurface(IEnumerable<LandTriangle> triangles)
{
    SurfaceBuilder builder = new();

    foreach (LandTriangle triangle in triangles)
    {
        builder.AddTriangle(triangle.First, triangle.Second, triangle.Third, file.Surfaces[triangle.Surface].Feel);
    }

    return builder.Build();
}
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/DriveGame.cs -->
```csharp
private MeshData CreateLandMesh()
{
    List<MeshVertex> corners = [];

    foreach (LandTriangle triangle in world.Land.Ground.Concat(world.Land.Walls))
    {
        Color color = Color.Blend(file.Surfaces[triangle.Surface].Color, Color.Black, triangle.IsDark ? 0.15f : 0f);
        corners.Add(new MeshVertex(triangle.First, Vector2.Zero, color));
        corners.Add(new MeshVertex(triangle.Second, Vector2.Zero, color));
        corners.Add(new MeshVertex(triangle.Third, Vector2.Zero, color));
    }

    return new MeshData([.. corners], [.. Enumerable.Range(0, corners.Count)]);
}
```

- Give the points in the order in which the cars drive. Each corner needs room for its radius on both sides.
- `Land.Ground` is the road, its edges and the fields as one piece without a gap. `Land.Walls` is everything that stands on it. `Land.Fields`, `Land.Strip`, `Land.RoadWalls`, `Land.Buildings` and `Land.Fence` are the parts, when each should look different.
- `IsDark` is true for every second piece of a road's edges and walls, for a pattern that shows the speed.
- The land ends at a fence. Below `Land.LowestHeight` there is nothing, so a car that is there has fallen out of the world.
- A road is a line without crossings and without bridges, and always goes around.

### Where on the road something is

`Land.Line` is the middle of the road. Places on it are distances in units from the first point. This puts the car on the middle of the road, and turns it the way that the road goes:

<!-- from tests/Shvlchck.Samples.Tests/Guide/DriveWorld.cs -->
```csharp
private void PutCarOnRoad(float distance)
{
    RoadPlace place = Land.Line.GetPlace(distance);
    Car.StandAt(new StandingPlace(place.Center, Land.Line.GetRotation(distance)));
}
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/DriveWorld.cs -->
```csharp
public void PutBack()
{
    PutCarOnRoad(Land.Line.FindNearest(Car.Body.Position).Place.Distance);
    Camera.JumpTo(Car.Body.Position, Car.Forward);
}
```

Gates across the road find out whether a lap was really driven. This makes some at even distances:

<!-- from tests/Shvlchck.Samples.Tests/Guide/DriveWorld.cs -->
```csharp
gates = RoadGate.CreateEvenly(Land.Line, firstDistance: 0f, file.Gates, reachBeside: 3f);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/DriveWorld.cs -->
```csharp
private void CountLap(Vector3 before, Vector3 after)
{
    if (!gates[nextGate].IsCrossed(before, after, out _))
    {
        return;
    }

    if (nextGate == 0)
    {
        Laps++;
    }

    nextGate = (nextGate + 1) % gates.Count;
}
```

- `IsCrossed` gives the share of the step at which the gate was passed, so a clock can be more exact than one step.
- `FindNearest` gives the place on the middle line and how far to the right of it something is. `IsOnRoad` says whether that is still on the road.
- `GetWayAhead` is how far it is from one place to another in the direction of driving, also past the first point. `GetPlace` takes any distance, also one that is longer than the road.
- `Land.GetDistanceOf("hill")` finds a point of the plan by its name.
- A computer driver looks at `GetPlace` a little ahead and steers there. `DriveAlong` in `DriveGameTests.cs` does this in four lines, for a test. For opponents, take [the drivers of the engine](#a-race-against-computer-drivers), which also brake, overtake and get free.

### A car

Everything about how a car drives is in one data file. Its schema is `schemas/car.schema.json`, and `tests/Shvlchck.Samples.Tests/Guide/drive-game/car.json` is a car to begin with. This reads it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/DriveGame.cs -->
```csharp
carSettings = CarSettings.Load(start.Data, "car.json");
```

Several small steps of the physics in one step of the game keep the springs calm. Call `BeginStep` once, and then `Drive` before each small step of the world:

<!-- from tests/Shvlchck.Samples.Tests/Guide/DriveWorld.cs -->
```csharp
private void StepCar(CarControls controls, float seconds)
{
    float smallStep = seconds / file.SmallSteps;
    Car.BeginStep();
    hits.Clear();

    for (int step = 0; step < file.SmallSteps; step++)
    {
        Car.Drive(controls, smallStep);
        world.Step(smallStep);
        hits.Add(Car.Body.Contacts);
    }
}
```

What the player presses becomes `CarControls`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/DriveGame.cs -->
```csharp
CarControls controls = new(
    Throttle: input.GetStrength("move-up"),
    Brake: input.GetStrength("move-down"),
    Steering: input.GetStrength("move-right") - input.GetStrength("move-left"));
world.Step(controls, time.StepSeconds);
```

Draw the car between its last two places, and each wheel where its spring holds it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/DriveGame.cs -->
```csharp
private void DrawCar(Frame frame)
{
    Car car = world.Car;
    Vector3 position = Vector3.Lerp(car.PreviousPosition, car.Body.Position, frame.Blend);
    Quaternion rotation = Quaternion.Slerp(car.PreviousRotation, car.Body.Rotation, frame.Blend);
    frame.Draw(new MeshInstance(box!, white!) { Position = position, Rotation = rotation, Tint = BoxColor });

    foreach (Wheel each in car.Wheels)
    {
        frame.Draw(new MeshInstance(wheel!, white!)
        {
            Position = position + Vector3.Transform(each.PlaceInCar, rotation),
            Rotation = rotation * each.RotationInCar,
            Tint = WheelColor,
        });
    }
}
```

- The brake also drives backward when the car stands. There is no button for the gears, because the car changes them itself.
- With several cars, call `BeginStep` for all, then in each small step `Drive` for all and `Step` of the world once. They [push each other](#bodies-that-push-each-other).
- `HardestHits` keeps the hardest hit on a wall, on the ground and on other bodies over all small steps of one step. Use it for sounds, sparks and a shaking camera.
- `Wheels` say what each wheel does: `Ground` is the surface below it, and `Slip` is how much of the speed goes sideways. Above the `slidingSlip` of the tires it slides, for smoke and a squeal. `Gear`, `ForwardSpeed` and `IsPulling` are for the sound of the engine.
- To try other numbers while the game runs, read the file again, make a new `Car` in a new world, and call `ContinueFrom` with the old one.
- What the wheels stand on decides the grip: the `Friction` of its material is multiplied with the grip of the tires, and `RollingResistance` slows the car down.
- Useful changes: more `rearGrip` than `frontGrip` is calmer, and less makes the rear come around. A smaller `slidingGrip` makes slides longer.

### A camera behind the car

The numbers of the camera are a `ChaseCameraSettings` in your data file. Follow in each step, after the car has moved:

<!-- from tests/Shvlchck.Samples.Tests/Guide/DriveWorld.cs -->
```csharp
Camera.Follow(Car.Body.Position, Car.Forward, Car.Body.Velocity, world, seconds);
```

In `Draw`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/DriveGame.cs -->
```csharp
frame.UseCamera(world.Camera.GetCamera(frame.Blend));
```

- It gets the world of the physics to look for walls between the car and itself, and comes closer when there is one.
- `JumpTo` is for a car that was put somewhere else. `ChangeView` takes other settings at once, for a key that changes the view.
- The bigger `secondsToTurn` is, the more the player sees of a slide. `lookAlongWay` turns the camera to where the car really goes.
- To put any camera somewhere and let it look at a point, use `Camera.LookFrom`.

### A race against computer drivers

`Shvlchck.Races` has the whole race. It puts the cars at the start, counts down, drives the others, counts laps and places, and ends. The game gives it the road, the world of the physics and what the player does. The rules and the drivers are in one data file, whose schema is `schemas/race.schema.json`. This is the beginning of `race.json`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/drive-game/race.json -->
```json
"rules": {
  "laps": 2,
  "countdownSeconds": 3,
  "secondsAfterWinner": 30,
  "playerName": "You",
  "playerStartPlace": 3,
  "startDistance": 8,
  "startGap": 6,
  "startSide": 1.8,
  "putBackGap": 8,
  "fallDepth": 20,
  "smallSteps": 4
},
"levels": [
  { "name": "easy", "cornering": 6, "braking": 5.5, "topSpeed": 34, "variation": 0.03, "startDelay": 0.4 },
  { "name": "hard", "cornering": 8.5, "braking": 7, "topSpeed": 42, "variation": 0.015, "startDelay": 0.1 }
],
"drivers": [
  { "name": "Rita", "side": -0.8, "pace": 0.98 },
  { "name": "Otto", "side": 1.2, "pace": 1 }
],
```

A level says how good all drivers are, and the game chooses one by its name. Each driver differs only a little from it. Take the `habits` below it in the file as they are at first.

The start line and the checkpoints belong to the road, so they are a `TrackSettings` in the game's own file:

<!-- from tests/Shvlchck.Samples.Tests/Guide/drive-game/race-track.json -->
```json
"track": { "startPoint": "start", "startMeters": 30, "checkpoints": 6, "checkpointReach": 4, "wrongWaySpeed": 3, "wrongWaySeconds": 1 },
```

Put the ground and the walls into a world, and create the race. It gets the friction of each surface, so that the drivers brake earlier on sand:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RaceWorld.cs -->
```csharp
RaceTrack track = new(Land, file.Track, surface => drive.Surfaces[surface].Feel.Friction);
Race = new Race(settings, level, track, car, world, random);
Camera = new ChaseCamera(drive.Camera, Race.Player.Car.Body.Position, Race.Player.Car.Forward);
```

In each step, `Race.Step` does everything, also the small steps of the physics. So do not call `Drive` or `Step` of the world yourself:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RaceWorld.cs -->
```csharp
Racer player = Race.Player;
int before = player.PutBackCount;
Race.Step(controls, seconds);

if (isPutBack)
{
    Race.PutBack(player);
}

// The race also puts a car back that fell out of the world.
if (player.PutBackCount != before)
{
    Camera.JumpTo(player.Car.Body.Position, player.Car.Forward);
}
```

- `Race.State` is `Countdown`, `Running` or `Over`. `Order` has everybody from the first place to the last, and `GetPlaceOf` the place of one of them.
- `Race.Player.Laps.Clock` has the laps and times of the player, and its `Events` say what happened in this step, for a sound. Give the times to [the list of the best results](#a-list-of-the-best-results).
- After the finish, a computer drives the player's car on. `secondsAfterWinner` ends the race also when somebody never arrives.
- `IsPlayerDrivenByComputer` lets a computer drive from the start. With it, a test can finish a whole race.
- The same settings, seed and controls give the same race. Each race needs a new `PhysicsWorld`, because its cars stay in there.
- Drivers too slow or too fast? Change `cornering`, `braking` and `topSpeed` of the level. They leave the road when `cornering` is more than the tires of the car can hold.
- `catchUp` keeps the others closer to the player. Without it, the race is fair.
- For driving alone against the clock, leave `drivers` empty, or use a `TrackRun`, which counts the laps of one car.

### Things beside the road

`Shvlchck.Roadsides` turns a few lines of data into places for trees, signs and posts. None of them stands on the road or in a building, and nothing in a corner hides the road behind it. A `RoadsidePlan` is a part of your own data file:

<!-- from tests/Shvlchck.Samples.Tests/Guide/drive-game/race-track.json -->
```json
"roadside": {
  "seed": 5,
  "leastSolidGap": 3,
  "kinds": {
    "post": { "width": 0.25, "height": 1 },
    "arrow": { "width": 2.4, "height": 1.6, "depth": 0.15 },
    "tree": { "width": 1.6, "height": 6, "sizeVariation": 0.3, "solid": { "width": 1.6, "surface": "brick" } }
  },
  "cornerSigns": { "kind": "arrow", "mostRadius": 30, "count": 3, "gap": 8, "distance": 3 },
  "rows": [{ "kinds": ["post"], "side": "both", "gap": 16, "distance": 0.8 }],
  "groups": [{ "kinds": ["tree"], "count": 60, "nearest": 8, "farthest": 40, "together": 5, "spread": 12 }]
},
```

Look for mistakes when you read the file, with `RoadsidePlanner.FindMistakes`. Place the things once, and give what is solid to the physics:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RaceWorld.cs -->
```csharp
Land = RoadBuilder.Build(drive.Road, drive.Building);
Things = RoadsidePlanner.Place(file.Roadside, drive.Road, Land);

world = new PhysicsWorld { Gravity = new Vector3(0f, -drive.Gravity, 0f) };
world.Add(BuildSurface(drive, Land.Ground));
world.Add(BuildSurface(drive, Land.Walls));
world.Add(BuildSurface(drive, RoadsidePlanner.CreateSolidParts(file.Roadside, Things)));
```

Each `StandingThing` has its kind, its foot on the ground, its rotation and its size. What a tree looks like is up to the game. Here it is a box:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RaceGame.cs -->
```csharp
foreach (StandingThing thing in world.Things)
{
    DrawBox(frame, thing.Foot + new Vector3(0f, thing.Height / 2f, 0f), new Vector3(thing.Width, thing.Height, thing.Depth), thing.Rotation, file.Colors[thing.Kind]);
}
```

- A thing is as deep as it is wide, unless its kind has a `depth`, such as a flat sign.
- Signs in corners turn toward whoever comes. `IsForLeftCorner` says which way their arrow points.
- `things` puts single ones at an exact place. When one has no room there, the game stops with an error that names it. A row or a group leaves out what has no room.
- The same `seed` gives the same places.

### Show a race

`Shvlchck.RaceViews` draws a map of the track, a speed dial, and the place, lap, time, countdown and warnings. Their sizes, colors and words are a `TrackMapLook`, a `SpeedDialLook` and a `RaceSignsLook` in your data file. Make them once, in `Load`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RaceGame.cs -->
```csharp
Font font = Font.Load(data, "fonts/plain.json", devices.Graphics);
map = new TrackMap(world.Race.Track, file.Map, devices.Graphics);
dial = new SpeedDial(file.Dial, font, devices.Graphics);
signs = new RaceSigns(file.Signs, font);
```

And draw them after the world:

<!-- from tests/Shvlchck.Samples.Tests/Guide/RaceGame.cs -->
```csharp
map!.Draw(frame);
map.DrawRacers(frame, world.Race, GetColor);

Car car = world.Race.Player.Car;
dial!.Draw(frame, car.ForwardSpeed, car.Gear);
signs!.Draw(frame, world.Race);
```

- Their sizes are for a window of 1280 by 720, and they grow with the window without getting blurred. Free the map and the dial with `Dispose` when the game makes new ones.
- The map is at the lower left, the dial at the lower right, and the place, lap and time at the upper right.
- `StartLine.CreateMesh` makes the checkered line across the road, as a shape for the world.
- `RaceSigns.GetMessage` and `GetLines` give the same words as text, for a game that draws them in its own way.

### A clock with checkpoints for any game

`CourseClock` of `Shvlchck.Courses` is the clock inside of a race. It knows checkpoints only by their numbers, so it also fits a ball on a course or somebody who runs through a cave. The game finds out who touched which one, here somebody at a flag:

<!-- from tests/Shvlchck.Samples.Tests/Guide/CaveRun.cs -->
```csharp
private static readonly CourseRules Rules = new() { Kind = CourseKind.Forward, SecondsAllowed = 60f };
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/CaveRun.cs -->
```csharp
public void Step(float speed, float seconds)
{
    Clock.Step(seconds);
    Runner += speed * seconds;

    for (int flag = 0; flag < flags.Length; flag++)
    {
        if (MathF.Abs(flags[flag] - Runner) < 0.5f)
        {
            Clock.Pass(flag);
        }
    }
}

public void Fall()
{
    Runner = Clock.Return() is int flag ? flags[flag] : 0f;
}
```

| `CourseKind` | For |
|---|---|
| `Rounds` | Laps on a track. Checkpoint 0 is the start line and the finish |
| `EachInTurn` | A course on which no checkpoint can be left out |
| `Forward` | A level with flags, where some can be left out, but nobody goes back to an earlier one |
| `AnyOrder` | A cave in which the checkpoints can be touched in any order |

- In all but `Rounds`, the last checkpoint is the finish. `Start` lets the clock run.
- `State` is `Ready`, `Running`, `Finished` or `TimeIsUp`, and `FinishSeconds` is the time of the whole course.
- `CourseRules` can be a part of your data file. How many lives somebody has is a rule of your game.

### What the parts for cars and roads cannot do

- A car has four wheels, and the front ones steer. There are no motorcycles, trucks with trailers, handbrakes or damage, and nobody can change the gears by hand.
- Wheels stand on surfaces that never move. They do not stand on a moving platform or on another car.
- Roads have no crossings, bridges, tunnels, forks or loose ends, and do not lean in corners.
- A race is on one road that goes around, with one player. All of its cars drive with the same file.
- Computer drivers do not plan ahead for a fight: they overtake, but they do not block anybody. When a car stands still in front of them, they may have to be put back on the road once.
- The sound of an engine and the picture of a road with its lines are not in the engine. They are the look and sound of your game, so make your own.

## Data files

Each kind of file is a C# record. `DataFormat` reads and checks it, and a mistake in a file names the line and how to fix it. This is a complete kind of file, with a list by name, a choice and a value that can be left out.

<!-- from tests/Shvlchck.Samples.Tests/Guide/BirdsFile.cs -->
```csharp
/// <summary>The contents of <c>birds.json</c>.</summary>
internal sealed record BirdsFile
{
    public static DataFormat<BirdsFile> Format { get; } = new(
        "birds", version: 1, "The birds of each kind.", BirdsJson.Default.BirdsFile);

    [DataValue("The birds by name.")]
    public required IReadOnlyDictionary<string, Bird> Birds { get; init; }
}

internal sealed record Bird
{
    [DataValue("How many notes its song has.", Minimum = 1, Maximum = 100)]
    public required int Notes { get; init; }

    [DataValue("How it moves.")]
    public required BirdMovement Movement { get; init; }

    [DataValue("The color.")]
    public required Color Color { get; init; }

    // Not required, and nullable: a file can leave it out.
    [DataValue("How many points it gives. 0 if it is left out.", Minimum = 0)]
    public int? Points { get; init; }
}

[JsonConverter(typeof(DataEnumConverter<BirdMovement>))]
internal enum BirdMovement
{
    Walks,
    FliesInCircles,
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(BirdsFile))]
internal sealed partial class BirdsJson : JsonSerializerContext;
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/birds.json -->
```json
{
  "$schema": "../schemas/birds.schema.json",
  "formatVersion": 1,
  "birds": {
    "duck": { "notes": 1, "movement": "walks", "color": "#4caf50" },
    "swallow": { "notes": 6, "movement": "fliesInCircles", "color": "#7e57c2cc", "points": 50 }
  }
}
```

Read it in the constructor with `start.Data.Read("birds.json", BirdsFile.Format)`. To add a kind of file to a new game:

1. Add the record to `DataFiles.cs`, and a `[JsonSerializable]` line for it to the JSON class at the end of that file.
2. Add a line to `SavedSchema.AssertAreCurrent` in the test `TheSavedSchemasAreCurrent`.
3. Run the test. It fails, and its message has one command for each schema that is not saved yet. Run them all, then the test again. Do the same after every change to a record.
4. Write the file in `data/`, and run **check**.

Names of data files have only lowercase letters, digits, hyphens and dots, such as `levels/first-level.json`. Something that is only there until a better one is made can begin with `placeholder_`, such as `placeholder_wall.png`. For a value that names another file, add `FileExtension = ".png"` to its `[DataValue]`, and **check** also looks whether that file exists. Properties can be `string`, `bool`, `int`, `float`, `double`, `Color`, an enum, another record, a list, or a dictionary with `string` keys. A place in the world is two `float` properties, because `Vector2` is not in the list.

The engine has two records for parts of your own files. Use them as the type of a property, as `BirdsFile` uses `Bird`:

| Record | In the file | In the code |
|---|---|---|
| `PicturePart` in `Shvlchck.Graphics` | `{ "x": 4, "y": 4, "width": 128, "height": 64 }` | `Region = look.BasketPart.Pixels` |
| `SoundEntry` in `Shvlchck.Audio` | `{ "file": "sounds/hit.wav", "volume": 0.8 }` | `Sound.Load(data, sounds.Hit.File)` and `mixer.PlayEffect(hit, sounds.Hit.Volume)` |

## What is kept for the player

`start.PlayerFiles` reads and writes settings, high scores and saves with the same kind of record. They need no schema file. `SafePlayerFiles` makes sure that a damaged file or a full disk never stops the game. A file that cannot be read, or does not exist yet, is `null`. A new game keeps the settings this way, through `SettingsKeeper`. For the saves of a role-playing game, see [Save the game](#save-the-game). For a list of results with places, see [below](#a-list-of-the-best-results). This keeps a single best score:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BestScore.cs -->
```csharp
private readonly SafePlayerFiles files;

public BestScore(PlayerFiles files)
{
    // A damaged file or a full disk must not keep the player from playing.
    this.files = new SafePlayerFiles(files);
    Points = this.files.Read(BestScoreFile.FileName, BestScoreFile.Format)?.Points ?? 0;
}

public int Points { get; private set; }

/// <summary>Keeps the score if it is the best one.</summary>
public void Offer(int points)
{
    if (points <= Points)
    {
        return;
    }

    Points = points;
    files.Write(BestScoreFile.FileName, new BestScoreFile { Points = points }, BestScoreFile.Format);
}
```

`Write` returns whether it worked, and `Problem` says what went wrong last, so that the game can tell the player. `MenuPainter.DrawProblem` shows it on a menu.

### A list of the best results

For more than one number, such as the five best times of each course, use the library `Shvlchck.Records`. It keeps the lists, sorts them and says which place a result has. `data/records.json` describes them:

<!-- from tests/Shvlchck.Samples.Tests/Guide/bear-game/records.json -->
```json
{
  "$schema": "../../../../schemas/records.schema.json",
  "formatVersion": 1,
  "lists": [
    { "name": "walks", "better": "less", "kind": "time", "count": 5 }
  ]
}
```

`better` is `more` for points and `less` for times or strokes, `kind` is `number` or `time` in seconds, and `count` is how many are kept. Do not change the `name` later, because the results of players are kept under it. Load the lists in the constructor, with the names that your code uses (a missing one is the error `SHV23001`):

<!-- from tests/Shvlchck.Samples.Tests/Guide/BearGame.cs -->
```csharp
records = GameRecords.Load(data, "records.json", new SafePlayerFiles(start.PlayerFiles), ["walks"]);
```

After a game, offer the result, and show the page for it:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BearGame.cs -->
```csharp
private ResultsMenu KeepResult(double seconds)
{
    int? place = records.Offer("walks", seconds);
    ResultLine[] lines = [.. records.GetResults("walks").Select(result => new ResultLine(records.Format("walks", result.Value)))];
    ResultsList list = new("Past the bear", lines);
    return ResultsMenu.AfterGame(screen, style, list, records.Format("walks", seconds), place);
}
```

- `Offer` saves at once. It gives the place, where 0 is the best, or `null` when the result is not good enough. When two are equal, the older one stays ahead.
- A list can have parts, such as one for each course: `records.Offer("times", seconds, part: "forest")`. A part needs no line in the file.
- A result can have a few numbers with it: `details: new Dictionary<string, double> { ["level"] = 3 }`. `GetDetail("level")` reads them again.
- They are in `results.json` with the player's files, also in [a portable game](#files-beside-the-game). A damaged file never stops the game, and is copied before a new one is written.
- A game that kept its results in a file of its own before gives them to `AddOlder`.

**The page** is a `ResultsMenu` of `Shvlchck.Menus`. It only shows lines of text, so it works with any list. `ResultsMenu.AfterGame` shows one list with the new result marked. `new ResultsMenu(screen, style, lists)` shows several, and the player goes through them with left and right, for a line "Best results" on the title screen. Give it the input in each step, and leave it when it says so:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BearGame.cs -->
```csharp
else if (page.Step(input).IsLeaving)
{
    (page, walker, steps) = (null, Start, 0);
}
```

Where everything stands and what it says is a `ResultsScreen` in a data file:

<!-- from tests/Shvlchck.Samples.Tests/Guide/bear-game/results-page.json -->
```json
  "page": {
    "heading": "Best walks",
    "headingTop": 30,
    "nameTop": 160,
    "listTop": 230,
    "visibleLines": 5,
    "rowHeight": 52,
    "rowWidth": 820,
    "placeWidth": 90,
    "messageTop": 506,
    "buttonTop": 590,
    "newColor": "#ffd257",
    "texts": {
      "place": "{place}.",
      "empty": "Nobody has walked yet.",
      "back": "Back",
      "goOn": "Walk again",
      "newBest": "{value} is the best time so far!",
      "newPlace": "{value} is number {place} in the list.",
      "noPlace": "{value} was not fast enough for the list this time."
    }
  }
```

Players cannot type a name, and there are no lists on the internet.

### Tips for the first time

Try `story/first-time-tips` in Common Ground. Press E to mark a tip as read. If you are beside a door, press E again to open it. The [example](../../games/Spaces/src/Story/FirstTimeTips/TipsSpace.cs) uses one press for one job. To try the tips again, turn them off and back on with the key shown below the map.

`Shvlchck.Tips` shows a tip when the player needs it for the first time, and never again. One shows at a time. The library needs a line in the `.csproj` file:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Tips/Shvlchck.Tips.csproj" />
```

The tips are in a data file, the most important one first. Its schema is `schemas/tips.schema.json`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/hill-game/tips.json -->
```json
"secondsToStay": 12,
"secondsBetween": 1,
"tips": [
  { "name": "door", "text": "Open the door with {menu-select}." },
  { "name": "walk", "text": "Walk with {move-left} and {move-right}." }
]
```

Name the tips that your code uses when you load them, so that a missing one is found at once:

<!-- from tests/Shvlchck.Samples.Tests/Guide/HillGame.cs -->
```csharp
tips = FirstTimeTips.Load(start.Data, "tips.json", new SafePlayerFiles(start.PlayerFiles), stepsPerSecond, ["door", "walk"]);
```

In each step, say what would help now, and then call `Step`. When a tip is needed is a rule of your game:

<!-- from tests/Shvlchck.Samples.Tests/Guide/HillGame.cs -->
```csharp
if (near == "door")
{
    tips.Need("door");
}

tips.Need("walk");
tips.Step();
```

- Draw `Text` while it is not null, such as with [`ScreenText`](#lines-above-and-below-the-game), which puts the player's keys in the place of `{move-left}`.
- **A tip counts as read** once you call `Close`, or after `secondsToStay`. One that is no longer needed goes away and comes back later. `Interrupt` takes it away too, such as when a menu opens.
- What was read is in `tips.json` among the player's files, and not in a saved game. So nobody reads a tip again in a new game.
- `AreOn` is for a line in [the settings](#a-page-for-settings). Turned off and on again, all tips come once more.
- Do not call `Step` while the game is paused.
- A mistake in the file has the code `SHV41001`, and the message names its line.

### Files beside the game

A portable game keeps the player's files beside itself, so that somebody can take all of it with them, such as on a USB stick. Your game says that it can be portable with a line in `game.json`, which a new game already has. Without it, nothing changes:

<!-- from games/Starter/src/data/game.json -->
```json
"canBePortable": true
```

The engine does the rest when an exported game starts, and the line `portable` on [the page for settings](#a-page-for-settings) lets the player switch. Your code never has to know which folder is used. Go on naming files as before, because **the name decides where a file goes**:

| Name | Normal game | Portable game |
|---|---|---|
| `settings.json`, `controls.json`, `preferences.json`, and everything that starts with `settings/` | The player's own folder | `data/config/` beside the game |
| Everything else, such as `best-score.json` or `saves/first.json` | The player's own folder | `data/save/` beside the game |

- A game is portable when the folder `data` is beside it. On a Mac, that is beside the `.app`.
- Only an exported game can be portable. While you make a game, it always uses the player's own folder.
- The player's files are copied to the other place and never moved. When both places have files, those beside the game count, and nothing is replaced without a question.
- When the game stops being portable, the folder `data` is packed into a zip beside the game, which is compared with the folder before the folder is deleted.
- `PlayerFiles.InFolders(ownFolder, programFolder)` makes both places for a test. Never let a test use the folder of a real player.

[What players see](Exporting.md#a-game-that-can-be-taken-along) is on the page about exporting.

### Files that players change

In an exported game, players can change every file in `data/`: pictures, sounds, songs, fonts, texts, levels, scenes and numbers. A game that can be portable has this without any code. The engine looks for each file in `mods/` beside the game first, then in `data/game/` of a portable game, and then inside the program. [Files that players can change](Exporting.md#files-that-players-can-change) says what players see.

**A mistake in a changed file never stops the game.** `GameData.Read` and everything that the engine loads by the name of a file, such as `Image.Load`, `Sound.Load`, `Song.Load` and `EnemiesFile.Load`, use the game's own file then, and the engine shows a message with the file and the line. It does the same for `game.json`, `input.json` and the menus.

**Your part is a mistake that only your code finds,** such as a map without the mark where the hero begins, and files that are read in the middle of the game. `TileMap.Load` belongs there too, because its map is a part of a file that was read before. Put the code that reads and checks them into `ReadChecked`. When a changed file has a mistake, it runs again with the original:

<!-- from games/Spaces/src/SpacesGame.cs -->
```csharp
Space = data.ReadChecked(() => Flow.Space.Create!(loaded.Tools));
```

- `throw DataMistake.In("levels.json", "There is no 'start' on the map. Add one.")` names the file and what to do. Its code is `SHV3008`.
- The code inside must only read and make new things, because it can run several times. It must not count, play a sound or change the game.
- Without it, the engine still does not stop. It begins the whole game again without the changed file, and the player is back on the title screen.
- Mistakes in the game's own files are errors as always.

A test puts changed files into a folder of its own and calls `UseChangedFiles`. `ChangedFilesTests` of Common Ground breaks every file and goes everywhere:

<!-- from tests/Shvlchck.Spaces.Tests/ModsFolder.cs -->
```csharp
        GameData data = GameData.OpenFolder(DataFolder);
        data.UseChangedFiles(folder.FullPath);
        return data;
```

`data.ChangeProblems` then has the texts that a player would see.

- **Read files only through `start.Data`.** Then players can change them. What is a number in the C# code cannot be changed.
- **A list of files is asked for with `data.FileNames`.** It has the files that a player added too, such as another level.
- The files are looked for once, at the start. A game that runs from its source ignores `mods/`, because there you change `data/` itself.
- Best results are the same with and without changed files.

## Random numbers

`start.Random` has `NextInteger(1, 6)`, which includes both ends, `NextFloat(-5f, 5f)`, `NextBool(chance: 0.2f)`, `Pick(list)` and `Shuffle(list)`. Use it only in `Update` and in the constructor. For something that is only drawn, such as sparks, make a second one with `new RandomNumbers(seed: 1)`, so that pictures never change the game.

## Sound

Sounds are WAV files. Load them with `Sound.Load(data, "sounds/hit.wav")` in `Load`, keep `devices.Mixer`, and play them in `Update`:

<!-- from games/Starter/src/StarterGame.cs -->
```csharp
if (Flow.HasBumped)
{
    loaded.Mixer.PlayEffect(loaded.BumpSound);
}
```

`PlayEffect` also takes a `volume`, a `pan` from -1 for left to 1 for right, and a `pitch`. `PlayMusic(sound)` repeats a piece until `StopMusic()`. It can be called in every step. `EffectsVolume` and `MusicVolume` are for the player's settings.

Another piece takes the place of the one that plays. With `fadeSeconds`, one fades into the other, up to 60 seconds long. This works for sounds and for [songs of the Soundtrack Editor](#play-a-song-of-the-soundtrack-editor). Say in every step what should play, and it fades only when that changes:

<!-- from tests/Shvlchck.Samples.Tests/Guide/TwoSongsGame.cs -->
```csharp
mixer!.PlayMusic(isInForest ? forestSong! : villageSong!, fadeSeconds: FadeSeconds);
```

A song that comes back goes on from where it was, and a sound starts from its beginning. `PlayedSounds` lists the new piece in the step in which the fade begins, and that is also the `StoppedStep` of the old one.

Music can have an intro that plays only once. The WAV file itself says which part repeats, with loop points that a music program writes in its `smpl` chunk. The code stays the same: `PlayMusic` plays from the start of the file, then repeats only that part. Without loop points, the whole file repeats. Loop points that cannot be right are an error, which **check** finds too.

For a sound that goes on, such as an engine or a rolling ball, use `PlayLoop`. It repeats the file, or the part between its loop points, until you stop it, and gives a `SoundLoop` whose `Volume`, `Pan` and `Pitch` you can set in every step without clicks. Keep it in a field, and call `Stop` when the sound should end:

<!-- from tests/Shvlchck.Samples.Tests/Guide/WheelGame.cs -->
```csharp
if (speed > 0f)
{
    float share = speed / FastestSpeed;
    spinLoop ??= mixer!.PlayLoop(spinSound!, volume: 0f);
    spinLoop.Volume = share;
    spinLoop.Pitch = 0.5f + share;
}
else
{
    spinLoop?.Stop();
    spinLoop = null;
}
```

After `Stop`, the object does nothing any more, so start a new loop for the next time. At most 32 loops play at once, and one more is an error, because it nearly always means that a game forgot to stop them. The end of what repeats has to fit its beginning, or each repeat clicks. The **sounds** command takes care of that with `"repeats": true`.

To check in a test that a sound plays, look at `PlayedSounds` of `HeadlessGame`. It has the same list that **run** writes:

<!-- from tests/Shvlchck.Starter.Tests/StarterGameTests.cs -->
```csharp
Assert.Contains(
    game.PlayedSounds, sound => sound is { File: "sounds/bump.wav", Volume: > 0f } && sound.Step == game.StepCount);
```

`Step` is the step in which the sound started, and `StepCount` is the number of steps so far, so this finds a sound of the last step. Music that the game asks for in every step is in the list only when it starts. A [voice](#speak-with-a-voice) is in it with its name in place of a file. The volumes in the list do not include `EffectsVolume`, `MusicVolume` and `VoicesVolume`. A loop has `IsLoop`, and its `StoppedStep` is `null` while it still plays.

### Play a song of the Soundtrack Editor

A project file of the [Soundtrack Editor](https://github.com/SHVLCHCK/SHVLCHCK_SNDTRKEDTR) can play as it is. The engine makes the sound from its notes, exactly as the editor does. Only games that ask for the library `Shvlchck.Music` have it, so add it to the project of the game:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Music/Shvlchck.Music.csproj" />
```

Copy the project file into `data/songs/`, and give it a name in lowercase that ends in `.song`. Nothing in it needs to be changed, and **check** lists its mistakes. In a data file, a value that names a song has `FileExtension = ".song"`. Make the player in `Load`, with `using Shvlchck.Music;` at the top of the file:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SongGame.cs -->
```csharp
player = new SongPlayer(Song.Load(start.Data, "songs/test1.song"));
devices.Mixer.PlayMusic(player);
```

A player can also drag a project onto the window. [Files that the player drags onto the window](#files-that-the-player-drags-onto-the-window) shows how to play it.

The song plays its intro once, and then sections A, B, A and C again and again. `StopMusic()` stops it, and playing the same `SongPlayer` again goes on from there. For a new start, make a new one. To show something with the music, ask the player in `Update`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/SongGame.cs -->
```csharp
position = player!.Position;
drums = player.GetLoudness(SongLayer.Drums);
```

`Position` has the `Section`, the `Bar` in it and the `Beat` from 1 to 4. Bars count from 1 too. `GetLoudness` goes from 0 to 1 for each of the seven layers, and most stay far below 1. Without a window, the song moves on by the time of each step, so tests and `state.json` always have the same position. In a window it follows the speakers, so two runs differ a little. Use it for what the player sees, and never in the rules.

A song can change with the game. Every song has the states `exploration`, `combat`, `low health`, `safe`, `stealth`, `chase`, `boss` and `paused`, and the editor can add more. `song.StateNames` lists them. A state decides which layers are heard and how muffled the song is. Name the first one when you make the player, and change it whenever you want. This can be in every step:

<!-- from tests/Shvlchck.Samples.Tests/Guide/TreasureGame.cs -->
```csharp
player = new SongPlayer(Song.Load(start.Data, "songs/test1.song"), "exploration");
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/TreasureGame.cs -->
```csharp
player!.SetState(enemyDistance < FightDistance ? "combat" : "exploration");
```

A stinger is a short tune for something that happens. It plays over the song, in its key, and the song is quieter until it is over. Most have three versions, and none is heard twice in a row, so give it the random numbers of the game:

<!-- from tests/Shvlchck.Samples.Tests/Guide/TreasureGame.cs -->
```csharp
player.PlayStinger(SongStinger.ItemGet, start.Random);
```

| Call | What it does | When |
|---|---|---|
| `SetState("combat")` | Fades layers in and out, and changes the filter | Next bar |
| `PlayStinger(SongStinger.Victory, start.Random)` | Plays a short tune over the song. `SongStinger` has all 15 | Next beat |
| `GoTo(SongSection.Break)` | Goes to a section. After the break, the song goes on with section A | Next bar |
| `End()` | Plays the outro and ends the song. `HasEnded` says when | Next bar |
| `GoTo(SongSection.Intro)` | Starts the song again, also after its end | Next bar, or at once after the end |

A new call takes the place of one of the same kind that still waits. `State` and `Stinger` are what is heard now, and `NextState`, `NextSection` and `NextStinger` are what waits. Each of them can be `null`. In a data file, `SongStinger` and `SongSection` are names such as `"levelUp"`. A state that the song does not have is the error `SHV7003`.

To change the song with what happens in the game, do not write a class that decides it. [The next part](#music-that-follows-the-game) has one.

### Music that follows the game

A game rarely calls `SetState` itself. With `GameMusic`, also in `Shvlchck.Music`, a file says what is heard when, and the game only says what is true. It never names a state of the song. This is the whole file of a walk past a bear:

<!-- from tests/Shvlchck.Samples.Tests/Guide/bear-game/music.json -->
```json
{
  "$schema": "../../../../schemas/music.schema.json",
  "formatVersion": 1,
  "song": "songs/test1.song",
  "volume": 0.8,
  "menuVolume": 0.4,
  "moods": [
    { "name": "bearNear", "state": "combat", "lastsOnSeconds": 2, "shortestSeconds": 4 },
    { "name": "calm", "state": "exploration" }
  ],
  "tunes": [
    { "name": "arrived", "tune": "victory" }
  ]
}
```

**Moods** have the most important first, and the last one is what is heard when nothing else is true. The most important one that is true wins. `lastsOnSeconds` keeps a mood after it stopped being true, `shortestSeconds` is how long it stays at least, and `beginsAfterSeconds` lets it wait before it begins. So the music never gets nervous when an enemy comes and goes. **Tunes** are short, and also have the most important first: of two in one step, only that one is heard.

Load it in `Load`, with the names that your code uses. A name that the file does not have, and a state that the song does not have, are found right there with their line and column (`SHV7007`):

<!-- from tests/Shvlchck.Samples.Tests/Guide/BearGame.cs -->
```csharp
GameMusicNames names = new() { Moods = ["bearNear"], Tunes = ["arrived"] };
music = GameMusic.Load(data, "music.json", devices.Mixer, stepsPerSecond: 60, names);
```

Say in each step what is true, and call `Step` once, also in menus:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BearGame.cs -->
```csharp
music!.SetMood("bearNear", MathF.Abs(walker - BearPlace) < 2f);
music.Step(screen: page is null ? MusicScreen.Playing : MusicScreen.Menu);
```

Ask for a tune when something happens:

<!-- from tests/Shvlchck.Samples.Tests/Guide/BearGame.cs -->
```csharp
music!.Play("arrived");
```

| You want | Do this |
|---|---|
| A song for each place | Add `"places": { "forest": { "song": "songs/forest.song" } }`, and call `Step("forest")`. `fadeSeconds` says how long one song fades into the other. A song that is left goes back to its calm mood, so it never comes back in the middle of an old fight |
| Another sound of the same song in one place | Give the place a `state` for everything, such as for the menus, or `states` for single moods |
| Quieter music in menus and in a pause | `menuVolume` and `pauseVolume`, with `Step(screen: MusicScreen.Pause)` |
| The moods to stand still in a pause | `Step(isGoingOn: false)` |
| A sound in place of a tune for players without music | `Play` returns `false` when no tune is heard |
| The song to end after a race, and begin with the next one | `End()` or `End(waitsForTune: true)`, and `Restart()` |
| A calm beginning after the player starts again | `CalmDown()` |

Its random numbers are its own, so a game plays the same with and without music. In tests, look at `Mood`, `Place` and `RequestedTune`, and put `music.ReportState(state.AddGroup("music"))` into the state report. A new game made with `--with music` has one song for all its places, in `GameMusic` of its main class.

### Stop a sound, let it echo, or make it in code

`PlayEffect` gives back a `PlayingSound`. Most games do not need it. Its `SecondsPlayed` says how far the sound is, `IsPlaying` whether it is still heard, and `Stop` ends it early. After the end, all of them are harmless.

An echo belongs to a place, such as a cave. Make one `SoundEcho` for each place, keep it, and give it to every sound there. `PlayEffect`, `PlayLoop` and voices take it. `EchoSettings` can be the type of a value in your data files:

<!-- from tests/Shvlchck.Samples.Tests/Guide/VoiceGame.cs -->
```csharp
private readonly SoundEcho den = new(new EchoSettings { Size = 9f, Strength = 0.45f, Seconds = 1.8f });
private readonly MusicDip quietMusic = new() { Volume = 0.35f, SecondsDown = 0.25f, SecondsHeld = 0.8f, SecondsUp = 1.2f };
```

A `MusicDip` says how the music gets quieter while [a voice](#speak-with-a-voice) speaks.

A sound can also come from numbers that your code calculates, from -1 to 1. Make it in `Load`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/VoiceGame.cs -->
```csharp
rumble = Sound.FromSamples("rumble", CreateRumble(), samplesPerSecond: 22050);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/VoiceGame.cs -->
```csharp
playingRumble = mixer!.PlayEffect(rumble!, volume: 0.3f, echo: den);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/VoiceGame.cs -->
```csharp
speech.Stop();
playingRumble.Stop(fadeSeconds: 0.2f);
```

### Speak with a voice

You cannot record voices, but the engine can make them while the game runs. A voice either *murmurs*, with a short sound for each letter, or *says words*. Words sound like a talking computer of the 1980s. That fits ghosts, robots, monsters and old jars better than ordinary people, for whom murmuring is nicer. Always show the text too, because only part of it can be understood by ear.

Only games that ask for the library `Shvlchck.Voices` have it:

<!-- from games/Spaces/src/Spaces.csproj -->
```xml
<ProjectReference Include="../../../src/Shvlchck.Voices/Shvlchck.Voices.csproj" />
```

The voices are in `data/voices/voices.json`, which the [voice editor](https://github.com/SHVLCHCK/SHVLCHCK_VSYNTHEDTR) exports. The file must have this name. Copy the one in `tests/Shvlchck.Samples.Tests/Guide/voice-game/voices` for a start: it has six voices that murmur (`"engine": "babble"`) and six that say words (`"formant"`), and its numbers can also be changed by hand. Two more files are yours: `words.json` with pronunciations, and `feelings.json`. Load them all in `Load`, with `using Shvlchck.Voices;` at the top of the file:

<!-- from tests/Shvlchck.Samples.Tests/Guide/VoiceGame.cs -->
```csharp
VoiceBank voices = VoiceBank.Load(start.Data, "voices/voices.json", "voices/words.json");
feelings = start.Data.Read("voices/feelings.json", FeelingsFile.Format).Feelings;
speech = new SpeechPlayer(devices.Mixer, voices);
```

Make one `SpeechPlayer` for each conversation and keep it. `Say` starts a line, and cuts off the one before with a short fade. The feeling, the echo and what happens to the music can be left out:

<!-- from tests/Shvlchck.Samples.Tests/Guide/VoiceGame.cs -->
```csharp
speech.Say("badger", line, feelings!["proud"], echo: den, musicDip: quietMusic);
```

Ask in every `Update` how far the voice is. Each word then appears when it is said. After the line, and after `speech.Stop()`, it is the whole text:

<!-- from tests/Shvlchck.Samples.Tests/Guide/VoiceGame.cs -->
```csharp
text = Lines[(lineCount - 1) % Lines.Length][..speech!.CharactersBegun];
```

`MouthOpenness` goes from 0 for closed to 1, also for murmuring. Here a square is the mouth:

<!-- from tests/Shvlchck.Samples.Tests/Guide/VoiceGame.cs -->
```csharp
frame.Draw(new Sprite(white!) { Size = new Vector2(2f, 0.2f + speech!.MouthOpenness) });
```

`IsSpeaking` says whether the line still goes on, `Words` has the time of each word, and `voices.MeasureSeconds` tells how long a line takes without saying it. All this follows the speakers. Without a window, it goes on by the time of each step, so tests always see the same. Use it for what the player sees, and never in the rules.

Not everybody likes voices. `speech.Mode` can be `WordsAndMurmurs`, `OnlyMurmurs` or `Silent`, which moves text and mouths in the same time without a sound. `Mixer.VoicesVolume` is the volume for the player's settings.

English spelling says little about how a word sounds. A voice knows only 27 very short words, such as "the" and "you", and guesses the rest by rules, often wrongly. So write down every word that is said aloud:

<!-- from tests/Shvlchck.Samples.Tests/Guide/voice-game/words.json -->
```json
{
  "$schema": "../../../../../schemas/pronunciations.schema.json",
  "formatVersion": 1,
  "pronunciations": {
    "badger": "B AE1 D ZH ER0",
    "claws": "K L AA1 Z",
    "mine": "M AA1 IY N"
  }
}
```

- The vowels are `AA` as in father, `AE` as in cat, `AH` as in cup, `EH` as in bed, `IH` as in sit, `IY` as in see, `OW` as in go, `UH` as in book, `UW` as in moon and `ER` as in bird. `1` after a vowel makes it strong, and `0` weak.
- Some sounds are two: `AA IY` as in my, `EH IY` as in day, `AA UW` as in now, `OW IY` as in boy, `T SH` as in chair and `D ZH` as in jar.
- A digit is not spoken. Write "seven" and not "7".

**check** finds words that no list knows, when it can see which texts are spoken. Mark them in your record. The name of the voice can be beside the text, or in a group around it:

<!-- from games/Spaces/src/Sound/Voices/VoicesSpaceFile.cs -->
```csharp
[DataValue("The name of the voice in voices.json.", IsVoiceName = true)]
public required string Voice { get; init; }
```

<!-- from games/Spaces/src/Sound/Voices/VoicesSpaceFile.cs -->
```csharp
[DataValue("What it says, one line after the other. It begins again after the last one.", IsSpoken = true)]
public required IReadOnlyList<string> Lines { get; init; }
```

A person has to judge how a voice sounds. Say in your report which file has the numbers. The space **Voices** of Common Ground is a place for listening.

### Sounds that are made while they play

`Shvlchck.SoundMaking` makes rain, wind, running water, waves, drops, fire, buzzing, motors, thunder, blasts, rockets, steps, hits, swings, magic and rewards while the game runs. Nothing is recorded, so nothing repeats: rain never begins again, and no two steps are the same. A sound is described by a few numbers in the file of an effect, and the library has 68 to begin with. This copies one:

```sh
dotnet run --project tools/Shvlchck.Cli -- effects step-on-gravel games/StarCatch
```

Effects of weather and water, and the two of footprints, have a sound in the same file. A game in the engine's repository needs one more line in its `.csproj` file:

<!-- from tests/Shvlchck.Samples.Tests/Shvlchck.Samples.Tests.csproj -->
```xml
<ProjectReference Include="../../src/Shvlchck.SoundMaking/Shvlchck.SoundMaking.csproj" />
```

The parts below are from the game with [the thunderstorm](#rain-snow-and-thunderstorms). Make one `SoundMaker` in `Load`, read the recipes, and start what goes on:

<!-- from tests/Shvlchck.Samples.Tests/Guide/WeatherGame.cs -->
```csharp
sounds = new SoundMaker(devices.Mixer);
rain = sounds.Start(SoundRecipe.Load(start.Data, "effects/thunderstorm.json"), share: storm.Share);
thunder = SoundRecipe.Load(start.Data, "effects/sounds/thunder-over-the-hills.json");
```

Then change it in `Update`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/WeatherGame.cs -->
```csharp
// Less rain is not only softer, but has fewer drops.
rain!.Share = storm.Share;
```

- **What goes on** is `rain`, `wind`, `stream`, `waves`, `drops`, `fire`, `buzz` and `motor`. `Start` begins it, with a `volume` and a `pan` that stay, and gives an `OngoingSound` with `Share` and `Stop(fadeSeconds)`. At most 8 of one kind go on at once, and one more is an error.
- **What plays once** is `thunder`, `blast`, `rocket`, `step`, `hit`, `swing`, `magic` and `reward`. `Play` starts it, with a `volume`, a `pan` and a `share`. Of one kind, 8 are heard at once. When there is one more, the oldest fades away.
- **`Share` is how much of it there is,** from 0 to 2, and 1 is as in the file. A stronger wind howls higher, and a harder step has more crumbs. `volume` only makes it softer.
- **`distance`** in meters makes thunder, blasts and rockets duller, as air does.
- **Every game that runs with the same seed and input asks for the same sounds.** What is heard changes no rule, and `PlayedSounds` lists a sound by the file of its effect.
- **They can echo,** like any other sound, and belong to `EffectsVolume`.
- **Slow motion does not slow them.** They follow the clock of the loudspeakers. Those with [a place](#sounds-that-come-from-a-place-and-rooms) can follow the game.

**The section `sound`** of a file has the numbers. This is all that a step on gravel needs:

<!-- from editors/SFXEDTR/src/data/effects/sounds/step-on-gravel.json -->
```json
"sound": { "kind": "step", "ground": "gravel", "strength": 0.55, "size": 1, "grains": 170, "variety": 0.5 }
```

- **`kind`** is what is heard, and **`ground`** what it is made on: `leaves`, `grass`, `stone`, `wood`, `metal`, `cloth`, `water`, `gravel`, `sand`, `mud`, `snow` or `glass`. Steps and hits need one.
- **`strength`, `size`, `low` and `high`** work for every kind. Something large sounds deeper. `low` and `high` cut off tones in Hertz, such as `"high": 900` for rain that is heard inside a house.
- **The other values** are explained in `schemas/effect.schema.json`, and `check` names those that do nothing for a kind.
- **To hear one without a game,** write it into a WAV file, here with 30 seconds:

```sh
dotnet run --project tools/Shvlchck.Cli -- sounds games/StarCatch/src/data/effects/thunderstorm.json artifacts/storm.wav 30
```

SFXEDTR plays all of them, with sliders and a picture of their tones. Say in your report that a person has to listen.

### Sounds that come from a place, and rooms

`mixer.Space` lets sounds come from a place, in 2D and in 3D. Only a game that uses it has it, and sounds without a place stay as they are. Say in each step where the listener is, and play a sound with a `SoundPlace`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/HouseGame.cs -->
```csharp
Space.MoveListener(Player);
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/HouseGame.cs -->
```csharp
sounds!.Play(footstep!, new SoundPlace(Player, reach: 25f, room));
```

- **`reach`** is how far away it is still heard, in units of the game. There it is silent, and on the way it gets quieter and duller. Its side makes it louder on one ear.
- **For a WAV file,** use `Space.Play(sound, place)`, or `Space.PlayLoop(sound, place)` for one that goes on. `SoundMaker` takes a place in `Play` and `Start`.
- **To move it,** keep what these give and call `MoveTo` in each step. Movement changes the pitch, as with a car that passes. A jump does not. `PitchOfMovement` makes this stronger, or turns it off with 0.
- **In 3D,** use `MoveListener(position, forward, up)` with the camera.
- **A game that counts in pixels** sets `MetersPerUnit` once, such as `1f / 32f`.
- **Rain, wind and music are all around.** Play them without a place. A step of the player's own figure can have the place of the listener.

**A room** has an echo. Give the listener and each sound the room in which they are, or null for outside. The parts below are from a church with a door to a yard, in which a fire burns:

<!-- from tests/Shvlchck.Samples.Tests/Guide/HouseGame.cs -->
```csharp
church = new SoundRoom(SoundRooms.Load(start.Data, "effects/sounds/church.json"));
door = mixer.Space.AddDoor(from: church, to: null, DoorPlace);

SoundRecipe fire = SoundRecipe.Load(start.Data, "effects/sounds/fireplace.json");
Fire = sounds.Start(fire, new SoundPlace(FirePlace, reach: 25f, church));
```

<!-- from tests/Shvlchck.Samples.Tests/Guide/HouseGame.cs -->
```csharp
SoundRoom? room = Player.Y > WallY ? church : null;
Space.MoveListener(Player);
Space.ListenerRoom = room;
```

- **A sound in another room comes through the doors:** from the side of the nearest one, duller, and from as far as the way is long. `door.Openness` goes from 0 for closed to 1. When no door leads there, the sound is not heard.
- **Only the room of the listener echoes.** Somebody outside a church does not hear the echo in it. Going from one room to the next takes a moment.
- **The numbers can be your own:** `new SoundRoomSettings { Size = 6f, Hardness = 0.7f, Strength = 0.4f }`, with the size in meters.

**A filter** changes the tones of one sound with `new SoundPlace(…) { Filter = SoundFilter.BehindWall }`, or of everything except the music. `SoundFilter` also has `UnderWater`, `OldRadio` and `Telephone`, and `SoundFilters` reads one from a file:

<!-- from tests/Shvlchck.Samples.Tests/Guide/HouseGame.cs -->
```csharp
Space.Filter = Space.Filter is null ? SoundFilter.UnderWater : null;
```

**A bang gets room** when music steps back for it, together with every sound whose place has `StepsBack = true`:

<!-- from tests/Shvlchck.Samples.Tests/Guide/HouseGame.cs -->
```csharp
sounds!.Play(blast!, new SoundPlace(new Vector2(60f, -40f), reach: 400f));
Space.StepBack(new MusicDip { Volume = 0.4f, SecondsDown = 0.05f, SecondsHeld = 0.3f, SecondsUp = 1f });
```

- **In slow motion,** set `Space.Speed` to the speed of the game, and all sounds with a place get lower and slower.
- **`Space.ArrivesLate = true`** lets far sounds come later, by three seconds for each kilometer. The thunder of `EffectWeather` is late already, so do not use both for it.
- **`SoundPlace.Everywhere`** is for a sound that is all around but needs a filter.
- **Above, below and behind** sound like in front, only as far away as they are.

Three sections of a file go with this. `room` stands alone, `filter` stands alone or beside a `sound`, and `movement` says how a `sound` moves:

<!-- from editors/SFXEDTR/src/data/effects/sounds/church.json -->
```json
"room": { "size": 18, "length": 45, "hardness": 0.6, "strength": 0.5 }
```

SFXEDTR has a house with two rooms and a yard, where a person drags the noise and the listener. The `sounds` command plays a movement and a filter too, but no room.

### Make sounds

You cannot record sounds, but you can describe simple ones. Put a JSON file for each in `src/sounds` of the game, beside `data` and not in it, so that it is not exported. A new game brings this one for a bump, whose pitch goes down:

<!-- from games/Starter/src/sounds/bump.json -->
```json
{
  "$schema": "../../../../schemas/sound.schema.json",
  "formatVersion": 1,
  "seconds": 0.12,
  "loudness": 0.6,
  "tones": [
    { "kind": "triangle", "volume": 1, "seconds": 0.12, "pitch": 240, "endPitch": 140, "fadeOut": 0.09 }
  ]
}
```

Then run this, which writes `src/data/sounds/bump.wav`:

```sh
dotnet run --project tools/Shvlchck.Cli -- sounds games/StarCatch
```

A sound is one or more `tones` at the same time. Each has a `kind`, which is `sine`, `triangle`, `square` or `noise`, and either a `pitch` in Hertz, which can move to an `endPitch`, or `notes` such as `"E5 A5 C#6"` with `secondsPerNote`. `schemas/sound.schema.json` explains every value. The same description always makes the same file. `games/Spaces/src/sounds` has 14 examples. Say in your report that a person has to listen to the sounds, and which file to change when one is wrong.

The engine does not make pictures. The new game brings one. [The library of pictures](Pictures.md) has those of our games, each with the text that draws it. Draw others with a program of your own and keep it in the repository, as `games/prototypes/ActionRoguelite/art` does with cartoons: its `Program.cs` only says what to draw and where to save it. What such programs share is in `tools/Shvlchck.PixelArt` and `tools/Shvlchck.CartoonArt`. [An animation](#an-animation) says how to play pictures with many frames.

## Report the state

Override `ReportState` and add what someone who cannot see the picture needs: the screen, the score, and where things are. It is what **run** prints, and it must not change the game:

<!-- from games/Starter/src/StarterGame.cs -->
```csharp
protected override void ReportState(GameState state)
{
    state.Add("screen", Flow.Screen);
    Flow.Menu?.ReportState(state);
    Flow.SettingsPage?.ReportState(state);

    if (Flow.Screen == GameScreen.Manual)
    {
        ManualPage.ReportState(state);
    }

    state.Add("note", Flow.GetNote());
    state.Add("secondsLeft", Flow.Match.SecondsLeft);
    state.Add("position", Flow.Match.Position);
    state.Add("bumps", Flow.Match.Bumps);
    state.Add("playerFileProblem", pages.Files.Problem);
    Settings.ReportState(state.AddGroup("settings"));
}
```

`state.AddGroup("player")` gives a group for values that belong together, and `state.AddList` a list, such as of all enemies. `state.Add` also takes an enum, such as the screen that is shown.

## Export

The file gets its name, publisher, version and icon from `game.json`. A new game has no icon. Make a PNG of 1024 by 1024 pixels and add `"icon": "art/icon.png"`.

With `"engineIntro": "full"` or `"engineIntro": "short"` in `game.json`, the exported game shows [the engine's intro video](Exporting.md#show-the-engines-intro) before its title screen. The engine does all of it, also skipping it. Add or change the line only when you were asked to, and do not draw an intro of the engine yourself. It never plays in tests, in the **run** command or in recordings. Your own code can start as if it did not exist.

An exported game must let the player read the licenses of the software inside it. A new game does this with the line "Licenses" on its title screen, and a key works too. Keep `devices.Window` in `Load`, and call `ShowLicenses` in `Update`:

<!-- from games/Starter/src/StarterGame.cs -->
```csharp
if (Flow.AreLicensesRequested)
{
    loaded.Window.ShowLicenses();
}
```

An exported game ignores all options, and the **run** command always plays the normal build. Look for mistakes there, before you export.

## Test

`HeadlessGame` plays the real game in a test. It needs no graphics card unless you ask for `canTakeScreenshots: true`:

<!-- from tests/Shvlchck.Starter.Tests/StarterGameTests.cs -->
```csharp
[Fact]
public void TheTitleScreenWaitsUntilThePlayerChoosesPlay()
{
    using HeadlessGame<StarterGame> game = Start();
    game.Play("wait 60 steps");
    Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);

    game.Play("press menu-select");

    Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
    Assert.Null(game.Game.Flow.Menu);
}
```

`Start` is a method of the test:

<!-- from tests/Shvlchck.Starter.Tests/StarterGameTests.cs -->
```csharp
private static HeadlessGame<StarterGame> Start(PlayerFiles? playerFiles = null)
{
    return HeadlessGame.Start(start => new StarterGame(start), playerFiles: playerFiles);
}
```

- `game.Game` is your game class, `Play` runs a script, and the next `Play` goes on from there. `HeadlessGame.Start` also takes a `seed` for the random numbers.
- `GetState()` gives what `ReportState` added, and `PlayedSounds` lists the sounds that started. `TakeScreenshot()` gives an `Image`, and `SavePng` saves it.
- `HeadlessGame.Start(..., isExported: true)` plays the game as players get it, with `GameStart.IsExported` set.
- Test the rules, not the numbers of the data files, so that tuning the game does not break its tests.
- A script cannot react to what happens. To play like a person, loop in a test: look at `game.Game`, then `Play` a script of one step, such as `hold move-up for 1 step`.

## Common mistakes

| Mistake | What to do instead |
|---|---|
| Things move at another speed than planned | Multiply speeds with `time.StepSeconds` in `Update`, and nowhere else |
| Things tremble while they stand still, such as in a menu or after the game | Set the previous place to the current one in **every** step, also when nothing moves |
| Something flies across the picture when it is put somewhere else | Set the previous place too |
| The sides of the field are cut off in a narrow window | Set `MinimumViewWidth` of the camera to the width of the field |
| Pixel art is blurred, shimmers, or has thin lines between tiles | Use `TextureFilter.Pixelated`, and turn on `pixelArt` in `data/game.json`. See [Pixel art](#pixel-art) |
| Things are upside down or outside the picture | In the world Y points up and 0,0 is the middle. On the screen Y points down and 0,0 is the top left |
| Moving or counting in `Draw` | `Draw` only shows. Do it in `Update` |
| `SoundMaker` stops the game with an error that names `Start` or `Play` | Rain, wind, water, waves, drops and fire go on: call `Start` once, and keep what it returns. Everything else plays once, with `Play` |
| Making a texture, font or sound in `Update` or `Draw` | Make it once, in `Load`, or in `Update` when a new level starts. Free the old ones with `Dispose` |
| `error CS9258` or `CS1061` about `field` | In a property, `field` is a word of C#. Where you have a variable with this name, write `this.field` there, or give it another name |
| `ObjectDisposedException` when drawing | A texture or mesh was used after `Dispose`. Forget it when you free it, and never free anything in `Draw` |
| A lamp stops the game with an error | Call `UseEffects` in every picture with lamps when the camera is flat, and `UseLight` when it shows depth. A lamp with a `Direction` needs a camera that shows depth |
| Water stops the game with an error | Its camera is flat. Water needs `CameraView.Perspective` |
| Something of metal is nearly black | It has nothing to mirror. Give the picture a sky with `UseSky`, and use `UseSurroundings` |
| Glass stops the game with an error | Its camera is flat. Glass needs `CameraView.Perspective` |
| Water cannot be seen at all | The corners of its mesh run the wrong way around, or do not have the same Y. Seen from above, they run counterclockwise |
| Marks, bars or letters are too dark at night | Give them a `Glow`, put them above `LastLayer`, or use `DrawOnScreen` |
| A model is black or very dark | The light comes from the other side, or `AmbientStrength` is 0. `Direction` is the way that the light travels, so Y is negative for a sun |
| A ball falls through the floor | The corners of the triangles run the wrong way around. Seen from above, they must run counterclockwise |
| A ball flies away when the player pushes | `Push` and `Velocity` were mixed up. `Push` goes on in every step, and `Velocity` is changed once |
| A platform jumps to the end of its way | `NextPosition` is the place after one step. Give it a place a little farther along in each step |
| A character sinks into the ground or shakes on a slope | Move a `TileBox` through the map, and draw at its `BottomCenter`. Pass `IsOnGround` to `MoveSideways` |
| Somebody who stands trembles, although nothing moves | Call `Step(Vector2.Zero)` of a `Walker` in every step in which it does nothing else |
| Somebody goes back into the area that they came from | Give a new `ExitWatcher` the mark of the tile where they arrive |
| A car shakes, or jumps when it lands | Make several small steps of the world in each step, and call `Drive` before each one of them |
| A car is drawn in jerks, although it drives well | Call `BeginStep` once in each step of the game, before the small steps |
| A road has a mistake that names two points | Put them farther apart, or give their corners a smaller `radius` |
| The computer opponent takes a different turn in a test than in the game | Give both the same situation, settings and random numbers. How many situations it looks at in each step does not matter |
| The computer opponent does something silly | It is good only at what `Judge` counts. Look at `Plans` and their answers |
| The computer opponent seems to know what is hidden | Make its situations only from what its side knows, and its guesses from another seed than the one that shuffled the cards |
| Something from a saved game is gone | Only what is in the `GameMemory` is saved |
| An animation stays at its first frame | `Play` begins it again. Call it only when the name changes |
| A map is upside down in the code | Row 0 is the lowest row, which is the last line of the drawing |
| `protected internal override` does not build | Write `protected override` |
| "There is no action named ..." | Add the action to `data/input.json`. The names must match exactly |
| A new record does not build, because the JSON class has no property for it | Add `[JsonSerializable(typeof(YourFile))]` |
| A test says that a schema does not match | Run the command in its message |
| Two runs differ | Something does not follow from the input, the seed and the data. See "The main ideas" |
| Something that is dragged moves although the player let go in a menu | Call `Interrupt` of `DragAndDrop` when the game pauses or loses the focus |
| Dragging does not find what is below the mouse in some windows | Give `ScreenSize` from `input.ScreenSize`, and use it in `FindThing` and `FindPlace` instead of fixed pixels |
| Somebody in a scene speaks but is not there | They need a direction with `enter` first. Let `StoryExplorer` look in a test |
| A thing from a direction of your own is gone after going back or loading | Put it on the stage as a mark, in `Change`. An `IDirectionHandler` is not called then |
| A large figure never shows a feeling | Its file needs `MouthCurve`, `BrowTilt` or another value that the feeling changes, with pictures for it |
| A script does nothing | A title screen or menu may wait for a press first |

## What the engine does not have

[What the engine has](Engine-Systems.md) lists all systems, and those that are missing, such as shops and experience. When a game needs one of them, stop and tell the user. Do not write a small version in your game.

These do not exist either, so do not look for them. Choose something else or leave it out, and say so in your report:

- Physics for anything but [balls and bodies on 3D ground](#physics). [Tile maps](#2d-levels) stop boxes at walls, but nothing falls, pushes or bounces by itself.
- Entities, components, trees of scenes and nodes as in other engines, and finding a way through a level that is seen from the side. [Seen from above](#find-the-way-around-walls) there is one.
- Hexagons, more than two sides that take turns, and an opponent for chess. [Games with turns on a grid](#games-with-turns-on-a-grid) says what there is.
- Vehicles that are not [cars](#cars-and-roads).
- Cloth that wraps around things, ground that really gets lower under a foot, waves that break on a beach, clouds that one can fly through, and a day longer in summer than in winter. There are [skies with a time of day](#sun-moon-clouds-and-the-time-of-day), [lakes](#water-that-mirrors-the-world), and [the sea and rivers](#waves-rivers-and-things-that-float).
- More than one light from a direction, shadows of [lamps](#lamps-in-a-world-with-depth), walls that stop their light, things that mirror each other while they move, model files such as glTF, and shaders made by a game.
- MP3 and OGG files, recorded or human voices, and choosing which sound belongs to what happens.
- Menus with columns or pages. Buttons and text fields are [a library for tools](#buttons-sliders-and-text-fields), without a gamepad.
- Hiding the mouse pointer, and several players with gamepads of their own.
- Networks, phones, browsers and Linux.

## Larger examples

These games show how the parts of the engine work together. **Copy only from `games/Spaces`, which is Common Ground.**

- `games/Spaces` is a map with a space for each system, from moving to menus, made of plain blocks and lines. Each subspace has at most 300 lines of code, uses no other one, and has its data in a folder with the same name, such as `src/Fights/FromAbove` with `src/data/fights/from-above`. `dotnet run --project games/Spaces/src -- fights/from-above` starts right there, and [`add`](#take-places-from-common-ground) copies one into your game.
- `games/Blank` is the nearly empty game that the `new` command copies. It has everything that `--with` offers.
- `games/Starter` is a small finished game with menus, settings, a manual inside the program and a sound, in which a ball is steered until the time is up.
- `games/prototypes/ActionRoguelite` is the dungeon game with which the engine grew last. It is a game to play and to look at. What it needed is [in the engine](Engine-Systems.md#the-engines-own-games), so do not copy its code.
- The finished games before it, from Pong to "Well, Spoken", are in [an archive of their own](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES) with their downloads and their code. They were built with older versions of the engine, and some have systems of their own. Play them and look at them, but do not copy or rebuild their systems.
- `docs/TROUBLESHOOTING.md` explains every error code, such as `SHV3001`.
- Every public type and method has a comment in `src/`. Read it when you are not sure what a method does. A build also puts the comments in XML files next to the program, such as `games/StarCatch/src/bin/Debug/net11.0/Shvlchck.Engine.xml`.
