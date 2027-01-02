❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Manual</h1>

</div>

This manual is for people who make games with SHVLCHCK. If you would rather not type commands, start [the shelf](../../editors/Shelf/docs/man/README.md) with `start/Windows/Shelf.cmd` or, on a Mac, `start/MacOS/Shelf.command`. Open `docs/index.html` in a browser to find the engine and editor manuals offline. The links to game manuals there go to GitHub. This manual starts with a first game and then explains each part of the engine. [The guide for AI models](AI-Guide.md) has the complete examples and the rules of thumb, and is short enough for people too. [The command line tool](Command-Line.md) lists every command with an example. To let an AI agent make a whole game, follow [this page](New-Game-Prompt.md). [What the engine has](Engine-Systems.md) lists every system, and those that are missing. [The pictures](Pictures.md) of our games are there for yours.

| CONTENTS |
|---|
| [What you need](#what-you-need) |
| [Your first game](#your-first-game) |
| [Where a game can be](#where-a-game-can-be) |
| [Find an example](#find-an-example) |
| [How a game works](#how-a-game-works) |
| [Drawing](#drawing) |
| [2D levels](#2d-levels) |
| [Games seen from above](#games-seen-from-above) |
| [Input](#input) |
| [Physics](#physics) |
| [Cars and roads](#cars-and-roads) |
| [Games with turns](#games-with-turns) |
| [Drag and drop](#drag-and-drop) |
| [Stories and large figures](#stories-and-large-figures) |
| [Menus](#menus) |
| [Buttons and text fields](#buttons-and-text-fields) |
| [Sound](#sound) |
| [Voices](#voices) |
| [Text](#text) |
| [Data](#data) |
| [Exporting](#exporting) |

***

## What you need

- 64-bit Windows 10 or newer, with a graphics card that supports Direct3D 12. There is code for Macs, but [little of it has been tried on a real one](../KNOWN-ISSUES.md#platforms).
- The [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0).
- This repository, cloned or downloaded. It is the engine's folder, the one with `Shvlchck.slnx`.

Download SDL3 once, in the engine's folder. It opens the window and reads input:

```sh
dotnet run --project tools/Shvlchck.Cli -- setup
```

## Your first game

A new game is nearly empty, but it already works: a title screen, settings, a manual, a pause menu and one empty screen to play on. You copy whole systems into it, such as a fight, and change them into your own game.

**1. Make it.** The name starts with a capital letter and has only English letters and digits:

```sh
dotnet run --project tools/Shvlchck.Cli -- new StarCatch "C:/Games/Star Catch"
```

The folder can be anywhere outside the engine's folder, and must be new or empty. The game uses the engine from there, and never changes it. Run all other commands in the game's folder:

```sh
cd "C:/Games/Star Catch"
```

**2. Play it.** A window opens. Choose **Play** to see the empty screen, pause with Escape, and close the window to end:

```sh
dotnet run --project src
```

**3. Put something in.** [Common Ground](../../games/Spaces/docs/man/README.md) has a small working place for each system of the engine. This lists them, and the second command copies a fight into your game:

```sh
dotnet run --project engine -- add
dotnet run --project engine -- add fights/from-above
```

Play again. The title screen has a new line, **Fights: from above**, and you are a blue block with a sword and a bow.

**4. Change something.** Open `src/data/fights/from-above/placeholder_fight.json` and make `tilesPerSecond` larger. Play again, and you are faster. No code changed. The texts and colors of the menus are in `src/data/menus.json`.

The code is in `src/`. `SpaceList.cs` has the places of the game, `Play/` is the empty one, and `Fights/FromAbove/` is the fight. [The guide](AI-Guide.md#the-files-of-a-game) explains each file, and [A picture instead of a block](AI-Guide.md#a-picture-instead-of-a-block) shows how the blue block becomes a person.

**5. Check the data.** A spelling mistake or a missing value is found without starting the game:

```sh
dotnet run --project engine -- check .
```

**6. Look at it without a window.** This plays 120 steps, which is two seconds of the title screen, then prints the game's state and saves a picture:

```sh
dotnet run --project engine -- run . --steps 120 --screenshots end
```

The picture and the state are in `artifacts/runs/StarCatch/`. To press keys too, make a file named `play.txt` with these lines:

```text
press menu-down
press menu-select
hold move-left for 45 steps
press sword
```

Then give it to the game:

```sh
dotnet run --project engine -- run . --input play.txt --screenshots end
```

[Read the results of a run](Reading-a-Run.md) follows a ball through such a script. It shows which picture to open and how to tell whether the ball reached the edge.

**7. Test it.** The new game brings its own tests, and so does each place that you copy:

```sh
dotnet test
```

**8. Tell players who made it.** `src/data/game.json` has the title and the publisher. Write your own name there before anyone else plays the game, because their settings are kept in a folder with that name.

### Where a game can be

The game above has a folder of its own. `engine-folder.txt` in it says where the engine is. That is the only thing to correct when you move the engine, or when you give the game's folder to somebody whose engine is in another place.

A game can also be in the engine's `games/` folder, beside Common Ground and the other games that come with the engine. To make one there, leave out the folder:

```sh
dotnet run --project tools/Shvlchck.Cli -- new StarCatch
```

This makes the game in `games/StarCatch/` and its tests in `tests/Shvlchck.StarCatch.Tests/`, and adds both to the solution. Add a row for it to [games/README.md](../../games/README.md), with links to `StarCatch/docs/man/README.md`, `StarCatch/src` and, once you publish it, to its download on the Releases page of your repository. Git ignores the zip that `export` makes. A test of the engine fails until you do. Commands then run in the engine's folder and name the game, such as `dotnet run --project tools/Shvlchck.Cli -- check games/StarCatch`. The other pages of this manual show commands in this way, and [the guide](AI-Guide.md#where-the-game-is) has a table with both.

## Find an example

Pick the part you want to try. The middle column shows how to build it. The last column leads to the part of Common Ground where you can try it, or to a finished game. For a name such as `moving/run-and-jump`, run this in the engine's folder and put the name you want at the end.

```sh
dotnet run --project games/Spaces/src -- moving/run-and-jump
```

To bring that place into your own game, use [add](Command-Line.md#add) with the same name.

| I want to | Start here | Try it in a game |
|---|---|---|
| Run and jump over ledges | [Run and jump](AI-Guide.md#run-and-jump) | `moving/run-and-jump` |
| Give an enemy a move or fire a shot | [Describe moves and enemies](AI-Guide.md#describe-moves-and-enemies) | `fights/from-above` |
| Send enemies in waves and change how a boss fights | [Waves and a boss](AI-Guide.md#waves-and-a-boss) | [The waves](../../tests/Shvlchck.Samples.Tests/Guide/round-game/waves.json) and [the Landlord](../../games/prototypes/ActionRoguelite/docs/man/README.md#the-landlord) |
| Equip things from a bag | [Things in a bag and a chest](AI-Guide.md#things-in-a-bag-and-a-chest) | `quests-and-things/bag-and-things-to-wear` |
| Change a number with an upgrade | [Numbers that things and upgrades change](AI-Guide.md#numbers-that-things-and-upgrades-change) | `quests-and-things/upgrades` |
| Build a room in 3D | [A room from a map](AI-Guide.md#a-room-from-a-map) | `levels/rooms-in-3d` |
| Change the order of rooms | [Rooms that are different each time](AI-Guide.md#rooms-that-are-different-each-time) | `levels/levels-that-change` |
| Catch an enemy in a trap | [Holes, soft walls and other traps](AI-Guide.md#holes-soft-walls-and-other-traps) | [ActionRoguelite](../../games/prototypes/ActionRoguelite/docs/man/README.md#the-fight) |
| Race against other cars | [A race against computer drivers](AI-Guide.md#a-race-against-computer-drivers) | `racing/a-race` |
| Deal a hand | [Card games](AI-Guide.md#card-games) | `cards/deck-and-hand` |
| Design a card | [Draw the face of a card](AI-Guide.md#draw-the-face-of-a-card) | `cards/cards-with-powers` |
| Show what happens in a card game, with effects | [Show a match with effects](AI-Guide.md#show-a-match-with-effects) | `cards/cards-with-powers`. The guide has a small example |
| Play a card game with turns and fights | [A whole table for a match](AI-Guide.md#a-whole-table-for-a-match) and [a match with rules](AI-Guide.md#a-match-with-rules) | `cards/cards-with-powers` |
| Let the computer play a card game | [An opponent for a match](AI-Guide.md#an-opponent-for-a-match) | `cards/cards-with-powers` |
| Find cards and change a deck | [Look for cards and build a deck](AI-Guide.md#look-for-cards-and-build-a-deck) | The guide shows how to build your own page |
| Draw a menu over a moving painting | [A title with a painting that lives](AI-Guide.md#a-title-with-a-painting-that-lives) | [The painting, its guide and the menu](../../tests/Shvlchck.Samples.Tests/Guide/painted-title) |
| Let a painted picture move a little, such as on a card | [A picture that lives](AI-Guide.md#a-picture-that-lives) | The guide has a small example |
| Light a painted background | [Painted places](AI-Guide.md#painted-places) | `story/painted-places` |
| Remember which tips a player has read | [Tips for the first time](AI-Guide.md#tips-for-the-first-time) | `story/first-time-tips` |
| Connect the settings and other menus | [From one menu to the next](AI-Guide.md#from-one-menu-to-the-next) | `menus/settings-and-keys` |
| Keep a list of the best results | [A list of the best results](AI-Guide.md#a-list-of-the-best-results) | [Common Ground](../../games/Spaces/src/Menus/README.md) |
| Let the music follow the game | [Music that follows the game](AI-Guide.md#music-that-follows-the-game) | [Common Ground](../../games/Spaces/src/Sound/README.md) |
| Roll a ball down a slope | [A ball on a floor with a slope](AI-Guide.md#a-ball-on-a-floor-with-a-slope) | [Common Ground](../../games/Spaces/src/Physics/README.md) |
| Let a player open a file | [Files dragged onto the window](AI-Guide.md#files-that-the-player-drags-onto-the-window) | [Jukebox](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/Jukebox/manual/README.md#play-your-own-songs), in the archive |
| Make a level out of text | [A level from text](AI-Guide.md#a-level-from-text) | [Common Ground](../../games/Spaces/src/Levels/README.md) |
| Remember a conversation | [Talk to people](AI-Guide.md#talk-to-people) and [save the game](AI-Guide.md#save-the-game) | [Common Ground](../../games/Spaces/src/Story/README.md) |
| Give quests, keys and chests | [Quests, doors, keys and chests](AI-Guide.md#quests-doors-keys-and-chests) | [Common Ground](../../games/Spaces/src/QuestsAndThings/README.md) |
| Tell a story with voices | [Stories with scenes and large figures](AI-Guide.md#stories-with-scenes-and-large-figures) and [speak with a voice](AI-Guide.md#speak-with-a-voice) | [Common Ground](../../games/Spaces/src/Story/README.md) |
| Show people who blink and have feelings | [A person with two feelings](AI-Guide.md#a-person-with-two-feelings) | [Common Ground](../../games/Spaces/src/Story/README.md) |
| Find a picture for a new game | [Every picture of the library](Pictures.md) | [The command `pictures`](Command-Line.md#pictures) lists them and copies one into your game |
| Let something move softly | [A value that follows a goal](AI-Guide.md#a-value-that-follows-a-goal) | [Common Ground](../../games/Spaces/src/Cards/README.md) |
| Let the player drag things to places | [Drag things to places](AI-Guide.md#drag-things-to-places) | [Common Ground](../../games/Spaces/src/Cards/README.md) |
| Count laps | [Find a place on the road](AI-Guide.md#where-on-the-road-something-is) | [Common Ground](../../games/Spaces/src/Racing/README.md) |
| Show where a villager can go | [Find everything within reach](AI-Guide.md#find-everything-within-reach) | [Common Ground](../../games/Spaces/src/Fights/README.md) |

## How a game works

A game is a class that inherits `Game`. `Program.cs` only starts it:

```csharp
return GameRunner.Run(args, start => new StarterGame(start));
```

The engine calls these methods:

| Method | When | What goes in it |
|---|---|---|
| `Load` | Once, at the start | Making textures, fonts and sounds |
| `Update` | A fixed number of times per second, usually 60 | All the rules and movement |
| `Draw` | For each picture on the screen | Drawing only. It must not change the game |
| `ReportState` | When run without a window | What someone who cannot see the picture needs, such as the score |

Because `Update` runs at a fixed rate and `Draw` follows the screen, draw moving things between their last two places, using `frame.Blend`. A game must give the same result from the same input, so take random numbers from `start.Random` and never from the system. [The main ideas](AI-Guide.md#the-main-ideas) says more.

## Drawing

For a card that follows a hand, see [the cards of the engine](AI-Guide.md#card-games). The parts for this kind of animation live in `Shvlchck.Graphics`. Give them the game's steps per second. `SecondsBehind` describes the delay behind a steadily moving goal. It does not set a time of arrival.

| What moves | What to use |
|---|---|
| One number | [SmoothedValue](AI-Guide.md#a-value-that-follows-a-goal), or `BlendedValue` to call `StepTo` each update and `Get(frame.Blend)` when drawing |
| A rotation | `SmoothedTurn` takes the shorter way to the new rotation |
| Position, rotation and scale together | Give `SmoothedPose.StepTo` a `Pose` each update and draw at `GetBetween(frame.Blend)`. A positive `hop` adds an arc above the ground |

Use `JumpTo` after a sudden change of place. When a texture looks restless in the distance, try the `smallerCopies` argument of `GraphicsDevice.CreateTexture`. Each copy halves the dimensions down to a minimum of one pixel. `Texture.SmallerCopies` tells you how many you got.

[The page with pictures](Pictures.md) shows houses, trees, people, animals, ground and things that your game can use.

Pictures are PNG or JPG files. A painted one can [move a little by itself](AI-Guide.md#a-picture-that-lives), and hundreds of large ones can [load when they are needed](AI-Guide.md#many-large-pictures). Several parts can share one picture, and a white or gray part takes any color with `Tint`. The world is measured in units, with Y pointing **up** and 0,0 in the middle. The screen is measured in pixels, from the top left, with Y pointing down.

One camera shows the world flat or in perspective. Sprites and 3D shapes can be in the same scene. A light from one direction makes 3D shapes throw shadows, and sprites can stand upright among them. A camera can follow something smoothly, such as the player. A game can turn on [smooth edges](AI-Guide.md#smooth-edges) for its 3D shapes, or [pixel art](AI-Guide.md#pixel-art), which stays crisp in a window of any size. A flat world can be dark, with [lamps and things that glow](AI-Guide.md#night-lamps-and-glow), and so can [a world with depth](AI-Guide.md#lamps-in-a-world-with-depth), with street lamps and torches. [Light can be brighter than white](AI-Guide.md#light-that-is-brighter-than-white), so that the sun dazzles and hot metal glows. [The background can be blurred](AI-Guide.md#blur-the-background-and-bend-the-picture), and hot air or a blast can bend the picture. Dust, sparks and smoke can fly, and [the view can shake](AI-Guide.md#particles-and-shaking) for a moment. The particles are in a library of their own, `Shvlchck.Particles`, so a game without them does not carry it.

[Draw](AI-Guide.md#draw) has complete examples, including 3D, light and shadows.

### 2D levels

For a game with 2D levels, seen from the side or from above, the engine has these parts. Use any of them on its own:

- **Tile maps:** a level is a drawing made of text in a data file. Boxes move through it, stop at walls and walk up slopes, and the game can change a tile while it plays.
- **Running and jumping,** `Shvlchck.Platforming`: a character seen from the side whose jumps feel good. How high and how fast is in a data file.
- **Animations:** a picture has all frames of a character, and a file says which ones make up each movement.
- **A camera** that waits, looks ahead and stays inside the level.
- **Backgrounds** that repeat and scroll more slowly than the level.

Tile maps, running and jumping, and animations are in libraries of their own, `Shvlchck.TileMaps`, `Shvlchck.Platforming` and `Shvlchck.Animation`, so a game without them does not carry them. [2D levels](AI-Guide.md#2d-levels) builds small games with them, and [Common Ground](../../games/Spaces/src/Moving/README.md) has a place to run and jump in. Two whole games with them are in [our archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES): Spadework, seen from the side, and Deep Sett, seen from above.

### Games seen from above

For [a conversation](AI-Guide.md#talk-to-people), use `ways` to take the first open route automatically and `choices` to ask the player. `Answer` gives the choice that led here, if any. Watch `LinesBegun` to start a voice even when a line repeats. Pass `CharactersBegun` to `ConversationBox.Step` after the input while following speech. Stop the voice if the player finishes the line early.

Save `Conversation.Place` with the game's facts to resume in the middle. It is null after the end. Check that the part and its line, counted from zero, still exist before passing the place to the constructor. Adding the part's facts again must be safe.

Four more libraries are for games with a map that is seen from above, and none of them needs another:

- **Walking,** `Shvlchck.TopDown`: somebody walks in every direction, slides along walls and helps itself around corners. Others find their way around walls to a goal.
- **Areas,** `Shvlchck.Travel`: an exit leads to a place in another area, with a short fade. Exits that lead nowhere are found before the game starts.
- **Saved games,** `Shvlchck.SavedGames`: slots that keep where the player was, and what the game wants to remember.
- **Conversations,** `Shvlchck.Conversations`: people talk in a box at the lower edge, with choices, and remember what was said. Each conversation is a data file. The words can appear together with [a voice](#voices).

Two more are for fights, seen from above or from the side:

- **Fights,** `Shvlchck.Fights`: health, swings, rolls, leaps, warnings, shots, clouds, pushes and jumping on enemies. Every move is described in a data file, and a hit can stop everybody for a moment. Weapons can also fire by themselves.
- **Enemies,** `Shvlchck.Enemies`: a crowd of hundreds that goes around walls and surrounds the player, and enemies that notice somebody, warn, attack and give up. Seen from the side, they walk to and fro, hop, fly or stand and shoot. They can come in waves, split, leave hearts, and be bosses with several stages.

Three draw what these decide, from the pictures of the game:

- **Maps,** `Shvlchck.MapViews`: the ground, walls, things and people of a map in the right order, and fences that join by themselves.
- **Fights,** `Shvlchck.FightViews`: heroes, enemies, attacks with their warnings, hearts and the bar of a boss, with sounds.
- **Battles in turns,** `Shvlchck.BattleViews`: figures, marks on tiles, and sentences that say what an action will do.

For what somebody carries, wears and chooses:

- **An inventory,** `Shvlchck.Inventory`: bags, chests and things to wear, in squares, with stacks, sorting, and things that lie on the ground. `Shvlchck.InventoryViews` is [a page for it](AI-Guide.md#the-page-with-the-bag), for the mouse, the keyboard and a gamepad.
- **Numbers,** `Shvlchck.Numbers`: how fast or strong somebody is with all that they wear and chose, and [upgrades to choose from](AI-Guide.md#numbers-that-things-and-upgrades-change).

For a game that is seen from above and shown [in 3D](AI-Guide.md#rooms-in-3d):

- **Rooms,** `Shvlchck.MapRooms`: walls, ground, pillars and pits from a flat map, with things along the walls.
- **Figures with joints,** `Shvlchck.JointedFigures`: people and animals of a few pictures, which walk, swing and look in every direction. A command makes plain ones from blocks.
- **Rooms that are different each time,** `Shvlchck.LevelPlans`: which room follows which, and which ways the player can choose. The same number always gives the same plan.
- **Traps,** `Shvlchck.Traps` and `Shvlchck.TrapViews`: holes that hold enemies, walls that break, a bell that dazes, and walls that close in.

A small one, `Shvlchck.StoryMaps`, finds who can be talked to on a map, and checks that its story can be finished.

[Fights and enemies](AI-Guide.md#fights-and-enemies) shows how, and [Common Ground](../../games/Spaces/docs/man/README.md) is a game to try and to copy from. [The command `add`](Command-Line.md#add) copies a fight into your game, with enemies and tests that already work.

Two more are for stories, and work with the same facts as conversations and saved games:

- **Finds,** `Shvlchck.Finds`: things that somebody carries, chests, doors and keys, and a check that the game can be finished: no key behind its own door, and no step that can never be done.
- **Quests,** `Shvlchck.Quests`: quests with steps that may be done in any order, with a page in the menus that shows what is open and done.

[Quests, doors, keys and chests](AI-Guide.md#quests-doors-keys-and-chests) shows how.

Saved games and conversations fit other kinds of games too. [Games seen from above](AI-Guide.md#games-seen-from-above) builds a small village with all four.

### Special effects

[SFXEDTR](../../editors/SFXEDTR/docs/man/README.md) has a library of finished effects, such as fire, smoke, explosions, fireworks, swings, shots, hits, magic, things that break and dissolve, lamps, moods, old screens, scene changes, water, materials, skies, wind, rain, snow, footprints, slime and jelly for flat games, and sounds. Copy one into your game with the editor or with [the `effects` command](Command-Line.md#effects). `Shvlchck.Effects` plays it, in 2D and 3D, and in a realistic, a cartoon or a pixel art style. [Play an effect from the library](AI-Guide.md#play-an-effect-from-the-library) shows a game in which a click starts one, [Make a hit feel strong](AI-Guide.md#make-a-hit-feel-strong) one in which somebody swings an axe, [Cast a spell](AI-Guide.md#cast-a-spell) one with lightning, a beam, a shield and ice, and [Break, dissolve and change the picture](AI-Guide.md#break-dissolve-and-change-the-picture) one with a pot that breaks, an old TV and a change of scenes. [Water that mirrors the world](AI-Guide.md#water-that-mirrors-the-world) shows a lake with rings.

## Input

Code asks for actions, such as `move-left`, and never for keys. `data/input.json` connects each action to keys, mouse buttons and gamepad controls:

```json
"move-left": ["keyLeft", "keyA", "gamepadLeft", "gamepadLeftStickLeft"],
```

A game that moves freely in every direction can use the steering directions of a stick, such as `gamepadLeftStickSteerLeft`, which keep its exact direction.

A few old or uncommon gamepads are [not found on Windows](../TROUBLESHOOTING.md#a-gamepad-does-not-work). The names of all controls are in [`input.schema.json`](../../schemas/input.schema.json). [Input](AI-Guide.md#input) says which question to ask in code.

A player can also drag files onto the window, which is the only way for a game to read a file from somewhere else. [The guide](AI-Guide.md#files-that-the-player-drags-onto-the-window) has an example.

You can record a game in the window and play it back. A recording starts like a new player and does not touch your own settings or high scores:

```sh
dotnet run --project games/Starter/src -- --record artifacts/my-game.json
```

```sh
dotnet run --project games/Starter/src -- --play artifacts/my-game.json
```

## Physics

The engine can move balls: they roll, slide, bounce, spin and push each other. The ground can have any shape made of triangles, with slopes, walls and gaps. Platforms carry balls, bumpers push them away, and areas notice them, for example at a finish. How a surface feels is a few numbers, which belong in a data file.

A body is a thing that turns and that the game pushes at any place, such as a car. Bodies push each other. The game can also look along a line to see where the ground or a wall is. There are no people that walk and no 2D physics. The physics is in a library of its own, `Shvlchck.Physics`, so a game without it does not carry it. [Physics](AI-Guide.md#physics) shows a ball on a floor with a slope, a moving platform and an area, and [Common Ground](../../games/Spaces/src/Physics/README.md) has balls and platforms to try. [Marble Run](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/MarbleRun), in our archive, is a whole game made with it.

### Sky, fog and the time of day

The sky of a world with depth can have a sun, a moon with its phase, stars, clouds, northern lights, shooting stars and a rainbow. A time of day gives the sky, the light, the haze and the mood that belong together, and moves through a whole day without a jump. A game can let it run, stop it, or follow the clock of the player.

Fog can lie on the ground and drift, and sunlight can be seen in the air between trees or behind a window. [Sun, moon, clouds and the time of day](AI-Guide.md#sun-moon-clouds-and-the-time-of-day) shows a game in which a day goes by in a minute.

### Wind, grass, trees and flags

One wind blows over the whole world, with gusts that travel over the land. Grass, trees, bushes, flags, clouds, ripples and flying things move in it, and the rules of a game ask the same wind. Grass grows blade by blade on any ground, and bends away from what goes through it. [Wind, grass, trees and flags](AI-Guide.md#wind-grass-trees-and-flags) shows a game with a lawn over which gusts carry a ball.

### Rain, snow and thunderstorms

Rain, hail, snow or ash falls around the camera, but not under a roof. The world slowly gets wet, with puddles that mirror, or white, and dries and melts again. A game saves only two numbers for it. [Rain, snow and thunderstorms](AI-Guide.md#rain-snow-and-thunderstorms) shows a yard over which a thunderstorm comes.

### Footprints, tracks and fog that parts

Feet, wheels and balls leave marks in snow, sand and mud, with a raised edge in light and shadow. Grass stays down where somebody went, and gets up slowly. Fog on the ground opens around somebody who walks. The marks are only seen, and the ground keeps its shape for the physics. [Footprints, tracks and fog that parts](AI-Guide.md#footprints-tracks-and-fog-that-parts) shows a snowy field over which somebody walks.

### Water, weather, slime and jelly in 2D

A flat game can have a pond that is seen from the side. Whoever jumps in makes a splash as high as the fall, and waves that come back from both ends. Rain, snow and fog move in several depths and land on ledges. Slime flows together and drips from a ceiling, and jelly wobbles when it lands or is hit. All of it is smooth, drawn as in a cartoon, or in the pixels of the art. [Water, weather, slime and jelly in 2D](AI-Guide.md#water-weather-slime-and-jelly-in-2d) shows a small level with all of them.

### Metal, glass, wood and ground

A thing in a world with depth can have a material: how rough it is, whether it is metal, a coat of varnish, a glow, and a pattern such as wood, brushed metal, stone, gravel or grass. The sun and the lamps shine on it. It mirrors a picture of its surroundings, which the engine takes once or whenever the game asks. Glass bends what is behind it, and anything can be dry or wet.

No pictures are needed for any of it. [Metal, glass, wood and ground](AI-Guide.md#metal-glass-wood-and-ground) shows a yard with a golden ball, a ball of glass and lava, which gets wet in the rain.

### Water and what floats on it

A world with depth can have lakes and pools that mirror it, a sea with waves up to the horizon, and rivers with rocks and waterfalls. The water is seen as it is worked out, so a game always knows how high it is at a place, which way it leans and where it flows.

`Shvlchck.Floating` is a library of its own for things that float. It lifts the bodies of the physics, slows them down, turns them with the waves and takes them down a river. A game with water alone does not carry the physics, and one with physics alone does not carry the water. [Waves, rivers and things that float](AI-Guide.md#waves-rivers-and-things-that-float) shows a crate on the sea and a river with a waterfall.

### Cars and roads

Seven more libraries are for games in which somebody drives. Take only those that you need:

- **Cars,** `Shvlchck.Cars`: a car with springs, gears, brakes and tires that can slide, on any ground of the physics. How it drives is one data file.
- **A camera behind a car,** `Shvlchck.ChaseCameras`: it turns with the car, stays back a little when the car slides, and never goes through a wall.
- **Roads,** `Shvlchck.Roads`: a list of points becomes a road with edges, walls, hills and buildings beside it. It also says where on the road a car is, for laps and computer drivers.
- **Things beside the road,** `Shvlchck.Roadsides`: a few lines of data become places for trees, signs and posts, never on the road or in the way of the view.
- **Races,** `Shvlchck.Races`: a countdown, laps, places and a finish, against computer drivers who brake before corners, overtake and get free when they are stuck. Their levels are in a data file.
- **What a race shows,** `Shvlchck.RaceViews`: a map of the track, a speed dial, and the place, the lap, the time and warnings.
- **A clock with checkpoints,** `Shvlchck.Courses`: it knows nothing of cars, so it also fits a ball on a course and somebody who runs.

[Cars and roads](AI-Guide.md#cars-and-roads) builds a small driving game and a race with them, and [Common Ground](../../games/Spaces/src/Racing/README.md) has both made of blocks. Roadworks in [our archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES) is a whole racing game, which is older than the last four.

### Games with turns

For hidden cards, give `TurnPlanner.BeginWithGuesses` several possible hands consistent with what the computer knows. It plans its own moves in the first situation and compares the average results of replies across guesses. The guesses share one limit. If a card becomes known mid-turn, plan again. [A computer opponent](AI-Guide.md#a-computer-opponent) shows how to check what the computer can see.

Three libraries are for games in which everybody stands on tiles or takes turns. The first two do not need each other, and the third uses both:

- **Grids,** `Shvlchck.Grids`: every tile that somebody can reach when ground takes a different number of steps, what can be seen from a tile, a tile that the player chooses with the mouse, the keys or a gamepad, a view that moves over a large map, and what each side sees now, has seen before or never saw.
- **A computer opponent,** `Shvlchck.TurnPlanning`: it plans whole turns and thinks about the answer of the other side. When something is hidden, such as the cards in a hand, it can try its turn in several guesses. It works for any game with two sides that take turns, also without a grid.
- **Battles,** `Shvlchck.Battles`: a few people on each side go over tiles, strike, throw, charge, push and help each other, one side after the other. The game says beforehand exactly what an action will do. Fighters, actions and maps are data files, and the computer can play the other side on easy, normal or hard.

A tool, `tools/Shvlchck.Measuring`, lets the computer play a game many times and says how sure the result is, such as whether the first player has an advantage. No game carries it.

[Games with turns on a grid](AI-Guide.md#games-with-turns-on-a-grid) shows all of them with small examples. [The fight on a grid in Common Ground](../../games/Spaces/src/Fights/README.md) is a battle to try and to copy from. In [our archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES), Turned Earth is a whole strategy game, and the computer in Call a Spade guesses hidden cards.

### Card games

Eight libraries are for games with cards:

- **Cards,** `Shvlchck.Cards`: a deck from a data file, shuffling, and hands and piles between which cards move. Each side gets a view in which a hidden card has no name, so a picture or a computer player cannot give it away.
- **Matches,** `Shvlchck.CardMatches`: the rules of a card game for two, from data files. It has turns, costs, attacks with blocks and reactions, keywords and tokens, and says what each side can do and what happened. What a card can do is put together from building blocks in its data file, such as "when it is played, deal 2 damage to an enemy". The library writes the text of the card from the same blocks, with words from a file of your game.
- **Opponents,** `Shvlchck.CardOpponents`: a computer player for such a match. It sees only what its side may see, needs no list of your cards, and has what it likes in a data file.
- **Building decks,** `Shvlchck.CardCollections`: looking for cards with filters and words, changing a deck with undo, filling the rest of it with good cards, and keeping the decks of the player beside the ready-made ones of your game.
- **Showing cards,** `Shvlchck.CardViews`: where cards lie in a hand, a row, a pile or a grid that scrolls. It deals them one after the other, moves them softly and turns them over, for flat pictures and for a table in 3D.
- **The faces of cards,** `Shvlchck.CardFaces`: frames of metal, stone and gems that catch the light, a picture that can live, texts that fit by themselves, signs, and numbers that show when they changed. The whole design is in a data file, and a faction or a rarity changes its colors and frames.
- **Showing a match,** `Shvlchck.CardMatchViews`: everything that happens is shown one after the other, with movements, numbers and effects. A data file says which effect belongs to what, and each faction can have its own look of it. The same file says which sounds to play when the player sees each event.
- **The table,** `Shvlchck.CardTables`: a finished table for such a match, which puts the others together. The player uses it with the mouse, keys or a gamepad. Where everything lies, what it looks like and every text are in a data file, so a new card game needs little code of its own.

[Card games](AI-Guide.md#card-games) builds a small game on a table in 3D with them, and [Common Ground](../../games/Spaces/src/Cards/README.md) has flat cards to drag, a tiny game of 21, and a match against the computer with cards that have powers. Call a Spade in [our archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES) is a whole card game, which is older than these libraries.

### Drag and drop

[Move things with a mouse, keys or a gamepad](Dragging.md) explains where to test a drop, how to show a refusal and when to change the game.

`Shvlchck.Dragging` lets the player move things to places that accept them, such as cards on a table or pieces on a board. For a bag or a chest, take [the finished page](AI-Guide.md#the-page-with-the-bag). The player can drag with the mouse, click the thing and then its place, or use keys or a gamepad. The library knows nothing about your game: it asks what can be picked up, what is below the mouse and what a place accepts, and it says where something was dropped. Only games that name it in their project carry it.

[Drag things to places](AI-Guide.md#drag-things-to-places) shows a row of five squares, and [Common Ground](../../games/Spaces/src/Cards/README.md) has cards to drag.

### Stories and large figures

[Tell a story with choices](Scenes.md) follows one decision through a second visit. [Draw a large figure](Figures.md) shows how to prepare the parts and put a moving face on the speaker.

Three libraries help a game that tells a story. None needs another one, none needs voices, and only games that name them in their project carry them:

- **Scenes,** `Shvlchck.Scenes`: a story in data files. Between the lines, people come in, leave, look at each other and feel something, and your game can add things of its own that happen. Players can go back to the last choice, skip what they read before, let the story go on by itself and look at everything said. A test can try every way through a story and finds whatever leads nowhere.
- **Large figures,** `Shvlchck.Figures`: people in large pixel art made of parts, who breathe, blink, turn to whoever speaks, show feelings, walk in and out and move their mouths. Data files say how a feeling looks. The pictures can be drawn in any way.
- **Painted places,** `Shvlchck.PaintedPlaces`: a place from one painted picture or several layers, with a light, lamps, things to click on, and rain or fireflies. A hill by day becomes the same hill at night softly. It also fits a game without a story.

[Stories with scenes and large figures](AI-Guide.md#stories-with-scenes-and-large-figures) shows the first two in a small game seen from above, and [Painted places](AI-Guide.md#painted-places) the third. [Common Ground](../../games/Spaces/src/Story/README.md) has all of them made of blocks. Well, Spoken in [our archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES) is a whole visual novel.

## Menus

In a new game, open **Settings** from the title screen, go back, then try it from the pause menu. Both use the same page. For its layout, open `src/data/settings-page.json`. To see how the game gets back to the right menu, follow `MenuAction.Settings` in `src/Shared/GameFlow.cs`. [From one menu to the next](AI-Guide.md#from-one-menu-to-the-next) explains how `MenuFlow` and `PlayerPages` work together.

For a separate voice slider, use `MenuSetting.VoicesVolume` and apply `PlayerSettings.VoicesLoudness` to `SoundMixer.VoicesVolume`. Starting a little below the other sounds, such as at 80, worked well for us. `SettingsKeeper` fills in a missing voice volume from the new player settings when loading an older save.

The engine has menus that work with the keyboard, the mouse and a gamepad. A menu is a heading and a list of lines. A line does something that your game decides, or it shows a setting: the volume of the music, of the sounds or of the voices, full screen, or how strongly the gamepad vibrates. The menu changes and saves settings by itself.

Texts, places, sizes and colors are in a data file, so you can change the look without code. Menus are in a library of their own, `Shvlchck.Menus`, so a game without them does not carry it. [Menus](AI-Guide.md#menus) shows a whole title screen.

**A page for settings** is ready too. A data file says which lines it has: volumes, silence in the background, how voices speak, full screen, calm effects, the size and speed of texts, keys and buttons, vibration, the folder with the saves, and going back to the original settings. A game can add lines of its own, such as how hard it is. With one line, players make the game portable, so that it keeps its saves beside itself, together with [all files that players can change](Exporting.md#files-that-players-can-change). A game made with the `new` command has this page already, on its title screen and in its pause menu. [A page for settings](AI-Guide.md#a-page-for-settings) shows all of it.

**A page for the best results** shows lists of scores or times, and after a game the place of the new result. The library `Shvlchck.Records` keeps the lists, with one for each course or level if you like. [A list of the best results](AI-Guide.md#a-list-of-the-best-results) shows both in a small game.

**First-time tips** tell a new player what they need to know at that moment, such as how to open the first door. The library `Shvlchck.Tips` shows one at a time and remembers for each player what was read. Your game says when a tip would help. [Tips for the first time](AI-Guide.md#tips-for-the-first-time) shows how.

**The manual inside the game** is on a page "How to play", also on the title screen and in the pause menu of a new game. You write `docs/man/README.md` once, and each main heading becomes a page. [The manual inside the game](AI-Guide.md#the-manual-inside-the-game) shows how it works.

Players can also choose their own keys and buttons on a page of this library. It keeps them, and it never lets anybody lock themselves out of the menus. In a new game, it opens from the page for settings. [Let players choose their keys](AI-Guide.md#let-players-choose-their-keys) shows a small game with it, and the menus of [Common Ground](../../games/Spaces/src/Menus/README.md) have such a page to try.

The same library has a list that scrolls, for lines that change while the game runs. [A list that scrolls](AI-Guide.md#a-list-that-scrolls) shows one.

## Buttons and text fields

For an editor or another tool, `Shvlchck.Panels` has buttons, check boxes, tabs, sliders, text fields, lists, a way to choose a color, questions, hints and areas side by side whose borders can be dragged. All of it works with the mouse and with the keyboard alone, and stays sharp at every size that is set in Windows. It also has undo and redo. Colors, sizes and fonts are in one data file.

A program can also open the windows of the system for choosing files and folders, and copy and paste text.

[Buttons, sliders and text fields](AI-Guide.md#buttons-sliders-and-text-fields) shows a small tool, and [SFXEDTR](../../editors/SFXEDTR/docs/man/README.md) has a page with every control.

## Sound

Keep the `PlayingSound` returned by `PlayEffect` or `PlayVoice` if you want to stop one sound early. During a fade `IsPlaying` stays true. After the sound ends `SecondsPlayed` is null. [The sound example](AI-Guide.md#stop-a-sound-let-it-echo-or-make-it-in-code) makes an effect with `Sound.FromSamples` and shares a `SoundEcho` between the effect and a voice. Give the voice a `MusicDip` to lower the music while it speaks. The mixer allows eight echoes at once and eight simultaneous voices. A ninth voice replaces the oldest.

**Music can follow the game.** A file says which mood has which state of a song, such as calm, a fight and a boss, how long a mood lasts on, which short tune belongs to what, and which place has which song. The game only says what is true. [Music that follows the game](AI-Guide.md#music-that-follows-the-game) shows it.

Sounds are uncompressed WAV files. Load them in `Load` and play them in `Update`. An effect can have a volume, a place from left to right and a pitch, and one piece of music can repeat. When its file has loop points, which many music programs can write, an intro plays only once. One piece can fade into the next. A sound can also go on until the game stops it, and change while it plays, such as an engine that gets faster. An effect can also be stopped early, and any sound can echo, as in a cave. Effects, music and voices each have a volume for the player's settings. On a computer without sound the game goes on in silence.

Bring your own sounds, or describe simple ones in JSON and let the `sounds` command make the files. [Sound](AI-Guide.md#sound) has the calls, and [Make sounds](AI-Guide.md#make-sounds) the command.

Rain, wind, water, waves, fire, thunder, blasts, steps, hits, magic and rewards can be made while the game runs, from a few numbers in a file. They never repeat, and rain gets stronger and weaker without a click. [Sounds that are made while they play](AI-Guide.md#sounds-that-are-made-while-they-play) shows how, and [SFXEDTR](../../editors/SFXEDTR/docs/man/Sounds.md) has 68 to begin with.

A sound can come from a place, in 2D and 3D: quieter and duller far away, louder on one ear, and with a changing pitch when it moves. Rooms have an echo, sounds from another room come through its door, and filters make a sound like behind a wall, under water, on an old radio or on the telephone. [Sounds that come from a place, and rooms](AI-Guide.md#sounds-that-come-from-a-place-and-rooms) shows how.

A song that was made with the [Soundtrack Editor](https://github.com/SHVLCHCK/SHVLCHCK_SNDTRKEDTR) can play straight from its project file, without a WAV file, also when the player drags it onto the window. It sounds as in the editor, and the game can follow its bars, beats and layers. It can also change the song while it plays, such as for a fight or low health, and play short tunes over it. [Play a song of the Soundtrack Editor](AI-Guide.md#play-a-song-of-the-soundtrack-editor) shows how, and the space for music in [Common Ground](../../games/Spaces/src/Sound/README.md) is an example.

### Voices

[Give somebody a voice](Voices.md) takes you from the editor's file to a talking face and shows how to fix a name that sounds wrong.

`Shvlchck.Voices` lets people in a game speak without a single recording. The voices come from our [voice editor](https://github.com/SHVLCHCK/SHVLCHCK_VSYNTHEDTR), which saves them in a file, and the engine makes the sound while the game runs. A voice either murmurs, with a short sound for each letter, or says real words. It sounds like a talking computer of the 1980s, so show the text too.

The game knows when each word begins and how open the mouth is, so text and faces can follow the voice. A data file says how feelings change a voice. Only games that name the library in their project carry it.

[Speak with a voice](AI-Guide.md#speak-with-a-voice) has an example, and [Common Ground](../../games/Spaces/src/Sound/README.md) has a place to listen to voices.

## Text

A font is a PNG with white characters and a JSON file that says where each character is. A new game brings one with the characters of a US keyboard. `games/Starter/src/data/fonts/plain.json` shows the format.

Text can be drawn in the world or on the screen, wrapped, aligned and measured. A character that the font does not have is an error, so check with `font.CanDraw` before you show text that a player typed or that was translated. [Draw](AI-Guide.md#draw) has an example.

## Data

If several libraries report a bad number, check the value where you calculate it. [NumberCheck.cs](../../src/Shared/NumberCheck.cs) contains the common checks for finite numbers, ranges, directions and rotations. Libraries such as [Graphics](../../src/Shvlchck.Graphics/Shvlchck.Graphics.csproj) and [Physics](../../src/Shvlchck.Physics/Shvlchck.Physics.csproj) compile the file into their own projects. Your game needs no reference to `Shared`.

Everything a person may want to change goes in `data/`: sizes, speeds, timings, colors and words. The code reads it through a C# record, which also says what is allowed. The engine makes a JSON schema from the record, so editors can help while you type.

- Every file starts with `$schema` and `formatVersion`.
- A misspelled name or a missing value is an error that names the file and the line. Nothing is quietly replaced with a default.
- File names have only lowercase letters, digits, hyphens and dots. A file that waits for a better one can begin with `placeholder_`.
- Settings, high scores and saves go in the player's own folder. Only [a portable game](Exporting.md#a-game-that-can-be-taken-along) keeps them next to itself.

[Data files](AI-Guide.md#data-files) shows how to add a new kind of file, and [Troubleshooting](../TROUBLESHOOTING.md) explains every error code.

## Exporting

To show [the engine’s intro](Exporting.md#show-the-engines-intro) before the title screen, choose `short` or `full` in `src/data/game.json`. The linked page shows how to preview it before you export.

Exporting makes one program with your game's name, icon and data, which players start without installing anything. On Windows you also need Visual Studio with **Desktop development with C++**:

```sh
dotnet run --project engine -- export .
```

The result is `release/StarCatch.zip` in the game's folder. The game's manual is in it as a web page too, with a short text on how to start the game. [Exporting a game](Exporting.md) covers names, icons, licenses, games that can be taken along and what players see.

***

❰ [Back to repository main page](../../README.md)
