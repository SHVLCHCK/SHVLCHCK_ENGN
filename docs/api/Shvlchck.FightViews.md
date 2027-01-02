❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.FightViews</h1>

</div>

Draws fighters, warnings and health bars. It also plays sounds for events in a fight. It uses [Shvlchck.Audio](Shvlchck.Audio.md), [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Enemies](Shvlchck.Enemies.md), [Shvlchck.Fights](Shvlchck.Fights.md), [Shvlchck.Graphics](Shvlchck.Graphics.md), [Shvlchck.MapViews](Shvlchck.MapViews.md), [Shvlchck.TileMaps](Shvlchck.TileMaps.md).

| Type | What it does |
| --- | --- |
| [AttackLook](#attacklook) | How warnings, shots and clouds look. |
| [CloudLook](#cloudlook) | How one kind of cloud looks. |
| [ShotLook](#shotlook) | How one kind of shot looks: a ball above its shadow. |
| [AttackPicture](#attackpicture) | Draws the warnings on the ground, the shots and the clouds of a fight. |
| [AttackSignLook](#attacksignlook) | How the signs of `AttackSigns` look, which show on the ground of a 3D world where an attack will hit. |
| [AttackSigns](#attacksigns) | Draws on the ground of a 3D world what everybody who warns will hit. |
| [BossBar](#bossbar) | Draws a bar for a boss, with one part for each of its stages. |
| [BossBarFile](#bossbarfile) | The contents of a file such as `boss-bar.json`: how the bar looks that shows how much a boss can still take. |
| [EnemyPictures](#enemypictures) | Draws all kinds of enemies who are seen from above. |
| [FightPicture](#fightpicture) | Draws the ground of a fight that is seen from above and everybody on it, so that whoever stands lower on the picture covers those behind them. |
| [FightSoundSettings](#fightsoundsettings) | The files of the sounds of a fight, for data files. |
| [FightSounds](#fightsounds) | Plays the sounds of a fight. |
| [FightView](#fightview) | Draws what the rules of a fight see above the picture of any game: the boxes of all fighters, what hits right now, whose touch hurts, what a warning will hit, shots, clouds and weapons that fire by themselves. |
| [HeartsFile](#heartsfile) | The contents of a file such as `hearts.json`: how the hearts look that show how much the player can still take. |
| [HeartsPicture](#heartspicture) | Draws a row of hearts in the upper left corner of the screen, and those that enemies left on the ground. |
| [HeroLook](#herolook) | How a hero looks who is seen from above, for data files. |
| [SideHeroLook](#sideherolook) | How a hero looks who is seen from the side, for data files. |
| [HeroPicture](#heropicture) | Draws a hero who is seen from above. |
| [HitAreaPainting](#hitareapainting) | Turns an area that an attack hits into something to draw, so that a warning on the ground has exactly the size and the place that count. |
| [SideEnemyPictures](#sideenemypictures) | Draws all kinds of enemies who are seen from the side. |
| [SideHeroPicture](#sideheropicture) | Draws a hero who runs, jumps and fights and is seen from the side. |

## AttackLook

[Source](../../src/Shvlchck.FightViews/AttackLook.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed record AttackLook`

How warnings, shots and clouds look.

Create it with `new AttackLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required Color Warning { get; init; }` | Gets the color of a warning on the ground. |
| `required Color WarningEdge { get; init; }` | Gets the color of the edge up to which a warning is full. |
| `required float PixelsPerTile { get; init; }` | Gets how many pixels of the pictures are on one tile. In a data file, minimum `1`, maximum `256`. |
| `required IReadOnlyDictionary<string, ShotLook> Shots { get; init; }` | Gets how each shot of the moves looks, by its name. |
| `IReadOnlyDictionary<string, CloudLook>? Clouds { get; init; }` | Gets how each cloud of the moves looks, by its name. Leave it out when no move leaves one. |

## CloudLook

[Source](../../src/Shvlchck.FightViews/AttackLook.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed record CloudLook`

How one kind of cloud looks.

Create it with `new CloudLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required Color Edge { get; init; }` | Gets the color of its edge, up to which it hurts. |
| `required Color Middle { get; init; }` | Gets the color inside. |

## ShotLook

[Source](../../src/Shvlchck.FightViews/AttackLook.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed record ShotLook`

How one kind of shot looks: a ball above its shadow.

Create it with `new ShotLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required Color Edge { get; init; }` | Gets the color of its edge. |
| `required Color Middle { get; init; }` | Gets the color of its middle. |
| `required float TilesUp { get; init; }` | Gets how far above the ground it flies, in tiles. In a data file, minimum `0`, maximum `5`. |

## AttackPicture

[Source](../../src/Shvlchck.FightViews/AttackPicture.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed class AttackPicture`

Draws the warnings on the ground, the shots and the clouds of a fight. A warning is painted with the pattern of the effects for warnings, but with the exact size of the attack, which an effect cannot have when a strip ends at a wall. It is for fights that are seen from above and from the side. The layers are those of `MapLayers`.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `AttackPicture(AttackLook look, string lookFile)` | Prepares the pictures. `look` — How everything looks. `lookFile` — The file with the look, for the message when a shot or a cloud is missing in it. `ArgumentNullException` if `look` is null. |
| `void Draw(Frame frame, Fight fight, float blend)` | Draws everything that warns, flies or lies in the air. `frame` — The frame. It already uses the camera. `fight` — The fight. `blend` — How far the picture is between the last two steps, which is `Frame.Blend`. `ShvlchckException` — Thrown when the look has no entry for a shot or a cloud. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `fight` is null. |

Given `AttackPicture picture, Frame frame, Fight fight, float blend`.

```csharp
picture.Draw(frame, fight, blend);
```

## AttackSignLook

[Source](../../src/Shvlchck.FightViews/AttackSignLook.cs) · [AI guide](../man/AI-Guide.md#warnings-on-the-ground-in-3d)

`sealed record AttackSignLook`

How the signs of `AttackSigns` look, which show on the ground of a 3D world where an attack will hit. Use it as the type of a property in a data file.

Create it with `new AttackSignLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required Color Area { get; init; }` | Gets the color of the whole area. |
| `required Color Growing { get; init; }` | Gets the color of the part that grows from the middle until the attack hits. |
| `required Color Line { get; init; }` | Gets the color of the line around the area. |
| `required float LineWidth { get; init; }` | Gets how wide that line is, in tiles. In a data file, minimum `0.005`, maximum `1`. |
| `required Color Hits { get; init; }` | Gets the color of the area in the moment in which it hits. |

## AttackSigns

[Source](../../src/Shvlchck.FightViews/AttackSigns.cs) · [AI guide](../man/AI-Guide.md#warnings-on-the-ground-in-3d)

`sealed class AttackSigns(AttackSignLook look, Func<Vector2, float, Vector3> toWorld)`

Draws on the ground of a 3D world what everybody who warns will hit. The fight itself says it, so the picture is never wrong: a sign ends at walls and has a gap behind a pillar. `AttackPicture` is the same for flat maps, and draws shots and clouds too. `look` — How the signs look. `toWorld` — Puts a place of the map and a height above the ground into the world, such as RoomShapes.ToWorld.

Pass the arguments shown above.

| Member | What it does |
| --- | --- |
| `void Clear()` | Forgets all signs, because another room begins. |
| `void Step(Fight fight, ReadOnlySpan<Enemy> enemies, Func<Vector2, Vector2, bool> isLineFree)` | Finds the signs of a step. `fight` — The fight. `enemies` — Everybody who can attack. `isLineFree` — Says whether nothing is between two places. `ArgumentNullException` if `fight` is null. `ArgumentNullException` if `isLineFree` is null. |
| `void Draw(Frame frame)` | Draws all signs. Call it before everybody who stands on the ground. `frame` — The frame. `ArgumentNullException` if `frame` is null. |

Given `AttackSigns signs, Fight fight, ReadOnlySpan<Enemy> enemies, Func<Vector2, Vector2, bool> clear`.

```csharp
signs.Step(fight, enemies, clear);
```

## BossBar

[Source](../../src/Shvlchck.FightViews/BossBar.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed class BossBar`

Draws a bar for a boss, with one part for each of its stages.

Load it with `BossBar.Load`.

| Member | What it does |
| --- | --- |
| `int Layer { get; set; } = -1` | Gets or sets the draw layer on the screen. The menus of the engine are on layer 0 and above. |
| `static BossBar Load(GameData data, string fileName, GraphicsDevice graphics)` | Loads the bar. `data` — The game's data. `fileName` — The file with the look, such as `boss-bar.json`. `graphics` — The graphics card. `ShvlchckException` — Thrown when the file is missing or has a mistake. **Returns** The bar. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `graphics` is null. |
| `void Draw(Frame frame, EnemyGroup enemies)` | Draws the bar for the boss who is after the player. When no boss is, it draws nothing. `frame` — The frame. `enemies` — The enemies. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `enemies` is null. |

Given `GameData data, GraphicsDevice graphics`.

```csharp
var bar = BossBar.Load(data, "boss.json", graphics);
```

## BossBarFile

[Source](../../src/Shvlchck.FightViews/BossBarFile.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed record BossBarFile`

The contents of a file such as `boss-bar.json`: how the bar looks that shows how much a boss can still take.

Create it with `new BossBarFile { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `static DataFormat<BossBarFile> Format { get; }` | Gets the format, with which a game reads the file. Format version 1. |
| `required float WidthShare { get; init; }` | Gets how wide it is, as a share of the height of the window. In a data file, minimum `0.1`, maximum `1`. |
| `required float HeightShare { get; init; }` | Gets how high it is, as a share of the height of the window. In a data file, minimum `0.005`, maximum `0.2`. |
| `required float UpShare { get; init; }` | Gets how far its middle is from the lower edge, as a share of the height of the window. In a data file, minimum `0`, maximum `1`. |
| `required float GapShare { get; init; }` | Gets the space around it and between its parts, as a share of the height of the window. In a data file, minimum `0`, maximum `0.1`. |
| `required Color Left { get; init; }` | Gets the color of what is left. |
| `required Color Lost { get; init; }` | Gets the color of what is lost. |
| `required Color Panel { get; init; }` | Gets the color behind it. |

## EnemyPictures

[Source](../../src/Shvlchck.FightViews/EnemyPictures.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed class EnemyPictures : IDisposable`

Draws all kinds of enemies who are seen from above. Which picture shows follows only from what somebody does in the fight. Dispose it to free the pictures. A kind needs the animations `stand`, `walk` and `beaten`, and those that its look names for its moves. Without any, it needs `warn`, `attack`, `rest` and `dazed`.

Use the constructor below. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `EnemyPictures(GameData data, IReadOnlyDictionary<string, MapFigureLook> looks, string lookFile, float secondsOfWhite, GraphicsDevice graphics, int stepsPerSecond)` | Loads the pictures of all kinds. `data` — The game's data. `looks` — How each kind looks, by its name. `lookFile` — The file with the looks, for the message when a kind is missing in it. `secondsOfWhite` — How long somebody is white after a hit. `graphics` — The graphics card. `stepsPerSecond` — How many steps the game makes in a second. `ShvlchckException` — Thrown when a picture or an animation is missing. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `looks` is null. `ArgumentNullException` if `graphics` is null. |
| `void Clear()` | Forgets everybody, for a fight that begins again. |
| `void Step(Enemy enemy)` | Follows one step of an enemy. `enemy` — The enemy. `ShvlchckException` — Thrown when there is no look for this kind of enemy or for its move. `ArgumentNullException` if `enemy` is null. |
| `void Draw(Frame frame, Enemy enemy, Vector2 ground, float blend)` | Draws an enemy. `frame` — The frame. `enemy` — The enemy. `ground` — The point on the ground between the feet, in tiles. `blend` — How far the picture is between the last two steps. `ArgumentNullException` if `enemy` is null. |
| `void Dispose()` | Frees the pictures. |

Given `EnemyPictures pictures, Enemy enemy`.

```csharp
pictures.Step(enemy);
```

## FightPicture

[Source](../../src/Shvlchck.FightViews/FightPicture.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed class FightPicture(MapGround ground, HeroPicture heroPicture, EnemyPictures enemyPictures)`

Draws the ground of a fight that is seen from above and everybody on it, so that whoever stands lower on the picture covers those behind them. `ground` — The ground. `heroPicture` — The picture of the hero. `enemyPictures` — The pictures of all others.

Pass the arguments shown above.

| Member | What it does |
| --- | --- |
| `void Draw(Frame frame, Camera view, Fighter hero, ReadOnlySpan<Enemy> enemies, float blend)` | Draws all of them. `frame` — The frame. It already uses the camera. `view` — The camera. `hero` — The hero. `enemies` — All others. `blend` — How far the picture is between the last two steps. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `view` is null. `ArgumentNullException` if `hero` is null. |

Given `FightPicture picture, Frame frame, Camera camera, Fighter hero, ReadOnlySpan<Enemy> enemies, float blend`.

```csharp
picture.Draw(frame, camera, hero, enemies, blend);
```

## FightSoundSettings

[Source](../../src/Shvlchck.FightViews/FightSoundSettings.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed record FightSoundSettings`

The files of the sounds of a fight, for data files.

Create it with `new FightSoundSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required IReadOnlyDictionary<string, string> Moves { get; init; }` | Gets the sounds when a move begins, by the name of the move. |
| `required string EnemyHit { get; init; }` | Gets the sound when an enemy is hit. |
| `required string EnemyDrivenOff { get; init; }` | Gets the sound when an enemy is driven off. |
| `required string HeroHit { get; init; }` | Gets the sound when the hero is hit. |
| `required string HeroDrivenOff { get; init; }` | Gets the sound when the hero is driven off. |
| `required string ShotFired { get; init; }` | Gets the sound when somebody sends off a shot. |
| `required string ShotSweptAway { get; init; }` | Gets the sound when a swing sweeps a shot away. |
| `required float PitchRange { get; init; }` | Gets how much higher or lower each sound is by chance. In a data file, minimum `0`, maximum `0.5`. |

## FightSounds

[Source](../../src/Shvlchck.FightViews/FightSounds.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed class FightSounds`

Plays the sounds of a fight. Call `Play(Fight, Fighter)` once in each step.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `FightSounds(GameData data, FightSoundSettings look, SoundMixer mixer)` | Loads the sounds. `data` — The game's data. `look` — The files of the sounds. `mixer` — What plays them. `ShvlchckException` — Thrown when a sound is missing. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `look` is null. `ArgumentNullException` if `mixer` is null. |
| `void Play(Fight fight, Fighter hero)` | Plays each sound of an event at most once in a step. Twenty rats that are hit at once would only be too loud. `fight` — The fight. `hero` — Whose hits sound different. `ArgumentNullException` if `fight` is null. |

Given `FightSounds sounds, Fight fight, Fighter hero`.

```csharp
sounds.Play(fight, hero);
```

## FightView

[Source](../../src/Shvlchck.FightViews/FightView.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed class FightView`

Draws what the rules of a fight see above the picture of any game: the boxes of all fighters, what hits right now, whose touch hurts, what a warning will hit, shots, clouds and weapons that fire by themselves. It is for the time in which a game is made. Start the game with `--show-boxes`, and draw this only when `GameStart.ShowsBoxes` is true. It shows everybody where the last step left them, so a smoothly drawn figure can be a little behind its box.

Use `new FightView()`.

| Member | What it does |
| --- | --- |
| `const int UsualLayer = 1000` | The layer that is used when the game chooses none. It is above everything that games usually draw. |
| `int Layer { get; init; } = 1000` | Gets the draw layer. |
| `void Draw(Frame frame, Fight fight)` | Draws a fight whose tiles are the units of the world, seen from above or from the side. `frame` — The frame, with the camera of the game. `fight` — The fight. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `fight` is null. |
| `void Draw(Frame frame, EnemyGroup enemies)` | Draws the things that enemies left. The outer circle shows from how far away a thing flies to the hero. `frame` — The frame, with the camera of the game. `enemies` — The enemies. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `enemies` is null. |
| `void Draw(Frame frame, EnemyWaves waves, Fighter hero)` | Draws a circle of dots around the hero in which nobody of a wave appears. `frame` — The frame, with the camera of the game. `waves` — The waves. `hero` — Whom they are after. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `waves` is null. `ArgumentNullException` if `hero` is null. |

Given `FightView view, Frame frame, Fight fight`.

```csharp
view.Draw(frame, fight);
```

## HeartsFile

[Source](../../src/Shvlchck.FightViews/HeartsFile.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed record HeartsFile`

The contents of a file such as `hearts.json`: how the hearts look that show how much the player can still take.

Create it with `new HeartsFile { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `static DataFormat<HeartsFile> Format { get; }` | Gets the format, with which a game reads the file. Format version 1. |
| `required IReadOnlyList<string> Rows { get; init; }` | Gets the rows of one heart from the top to the bottom. |
| `required Color Edge { get; init; }` | Gets the color of the edge. |
| `required Color Middle { get; init; }` | Gets the color of the middle. |
| `required Color Lost { get; init; }` | Gets the color of all of a heart that is lost. |
| `required float HeightShare { get; init; }` | Gets how high a heart is, as a share of the height of the window. In a data file, minimum `0.01`, maximum `0.3`. |
| `required float MarginShare { get; init; }` | Gets the space around each heart, as a share of the height of the window. In a data file, minimum `0`, maximum `0.2`. |
| `required float TilesWideOnGround { get; init; }` | Gets how wide a heart is that lies on the ground, in tiles. In a data file, minimum `0.05`, maximum `10`. |

## HeartsPicture

[Source](../../src/Shvlchck.FightViews/HeartsPicture.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed class HeartsPicture : IDisposable`

Draws a row of hearts in the upper left corner of the screen, and those that enemies left on the ground. Dispose it to free the pictures.

Load it with `HeartsPicture.Load`. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `int Layer { get; set; } = -1` | Gets or sets the draw layer on the screen. The menus of the engine are on layer 0 and above. |
| `Func<Vector2, Vector3>? ToWorld { get; set; }` | Gets or sets what puts a place of the map into a 3D world, or null for a flat map. In 3D, the hearts on the ground stand upright and turn to the camera, and walls in front of them hide them. |
| `static HeartsPicture Load(GameData data, string fileName, GraphicsDevice graphics)` | Loads the look and paints the hearts. `data` — The game's data. `fileName` — The file with the look, such as `hearts.json`. `graphics` — The graphics card. `ShvlchckException` — Thrown when the file is missing or has a mistake, or when its rows are not equally long. **Returns** The hearts. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `graphics` is null. |
| `void Draw(Frame frame, int left, int most)` | Draws the row on the screen. `frame` — The frame. `left` — How many are left. `most` — How many there are at most. `ArgumentNullException` if `frame` is null. |
| `void DrawOnGround(Frame frame, ReadOnlySpan<DroppedThing> things, float blend)` | Draws what enemies left. In a fight where they leave other things too, each name needs its own picture. `frame` — The frame. It already uses the camera. `things` — The things. `blend` — How far the picture is between the last two steps. `ArgumentNullException` if `frame` is null. |
| `void Dispose()` | Frees the pictures. |

Given `HeartsPicture hearts, Frame frame`.

```csharp
hearts.Draw(frame, 3, 5);
```

## HeroLook

[Source](../../src/Shvlchck.FightViews/HeroLook.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed record HeroLook`

How a hero looks who is seen from above, for data files.

Create it with `new HeroLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required MapFigureLook Figure { get; init; }` | Gets the pictures and the shadow. |
| `required float RunsFrom { get; init; }` | Gets from which speed on the hero runs instead of walking, in tiles per second. In a data file, minimum `0`, maximum `100`. |
| `required float SecondsOfWhite { get; init; }` | Gets how long the hero is white after a hit. In a data file, minimum `0`, maximum `2`. |
| `required float SecondsOfBlink { get; init; }` | Gets how long the hero is pale and then not, while nothing can hit the hero after a hit. In a data file, minimum `0.02`, maximum `1`. |
| `required float OpacityOfBlink { get; init; }` | Gets how much of the hero is seen while pale, from 0 to 1. In a data file, minimum `0`, maximum `1`. |

## SideHeroLook

[Source](../../src/Shvlchck.FightViews/HeroLook.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed record SideHeroLook`

How a hero looks who is seen from the side, for data files.

Create it with `new SideHeroLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required SideFigureLook Figure { get; init; }` | Gets the pictures. |
| `required float RunsFrom { get; init; }` | Gets from which speed on the hero runs instead of walking. In a data file, minimum `0`, maximum `100`. |
| `required float SecondsOfBlink { get; init; }` | Gets how long the hero is pale and then not, after a hit. In a data file, minimum `0.02`, maximum `1`. |
| `required float OpacityOfBlink { get; init; }` | Gets how much of the hero is seen while pale. In a data file, minimum `0`, maximum `1`. |

## HeroPicture

[Source](../../src/Shvlchck.FightViews/HeroPicture.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed class HeroPicture : IDisposable`

Draws a hero who is seen from above. Dispose it to free the pictures. The animations are `stand`, `walk`, `run`, `hurt`, `beaten`, and one for each move with its name.

Use the constructor below. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `HeroPicture(GameData data, HeroLook look, MovesFile moves, GraphicsDevice graphics, int stepsPerSecond, params IReadOnlyList<string> names)` | Loads the pictures. `data` — The game's data. `look` — How the hero looks. `moves` — The file with the moves. `graphics` — The graphics card. `stepsPerSecond` — How many steps the game makes in a second. `names` — The names of the moves. `ShvlchckException` — Thrown when a picture or an animation is missing. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `look` is null. `ArgumentNullException` if `moves` is null. `ArgumentNullException` if `graphics` is null. `ArgumentNullException` if `names` is null. |
| `void Restart(Fighter hero)` | Lets the hero stand, for a fight that begins again. `hero` — What the rules know about the hero. `ArgumentNullException` if `hero` is null. |
| `void Step(Fighter hero)` | Follows one step. `hero` — What the rules know about the hero. `ArgumentNullException` if `hero` is null. |
| `void Draw(Frame frame, Fighter hero, Vector2 ground, float blend)` | Draws the hero, who blinks for as long as nothing can hit the hero after a hit. `frame` — The frame. `hero` — What the rules know about the hero. `ground` — The point on the ground between the feet, in tiles. `blend` — How far the picture is between the last two steps. `ArgumentNullException` if `hero` is null. |
| `void Dispose()` | Frees the pictures. |

Given `HeroPicture picture, Frame frame, Fighter hero, Vector2 ground, float blend`.

```csharp
picture.Draw(frame, hero, ground, blend);
```

## HitAreaPainting

[Source](../../src/Shvlchck.FightViews/HitAreaPainting.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`static class HitAreaPainting`

Turns an area that an attack hits into something to draw, so that a warning on the ground has exactly the size and the place that count.

Call the methods on `HitAreaPainting` directly.

| Member | What it does |
| --- | --- |
| `static Painting Create(in HitArea area)` | Makes the painting for an area of a fight whose tiles are the units of the world. Give it colors and a layer of the game, and in `Painting.Detail` how full it is, such as `Fighter.PartProgress`. `area` — The area, such as one from `Fight.FindWarnedAreas`. **Returns** The painting, in white. |

## SideEnemyPictures

[Source](../../src/Shvlchck.FightViews/SideEnemyPictures.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed class SideEnemyPictures : IDisposable`

Draws all kinds of enemies who are seen from the side. Which picture shows follows only from what somebody does in the fight. Dispose it to free the pictures.

Use the constructor below. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `SideEnemyPictures(GameData data, IReadOnlyDictionary<string, SideFigureLook> looks, string lookFile, GraphicsDevice graphics, int stepsPerSecond)` | Loads the pictures of all kinds. `data` — The game's data. `looks` — How each kind looks, by its name. `lookFile` — The file with the looks, for the message when a kind is missing in it. `graphics` — The graphics card. `stepsPerSecond` — How many steps the game makes in a second. `ShvlchckException` — Thrown when a picture or an animation is missing. `ArgumentNullException` if `looks` is null. |
| `void Clear()` | Forgets everybody, for a fight that begins again. |
| `void Step(Enemy enemy)` | Follows one step of an enemy. `enemy` — The enemy. `ShvlchckException` — Thrown when there is no look for this kind of enemy. `ArgumentNullException` if `enemy` is null. |
| `void Draw(Frame frame, ReadOnlySpan<Enemy> enemies, float blend)` | Draws all enemies of a group. `frame` — The frame. It already uses the camera. `enemies` — The enemies. `blend` — How far the picture is between the last two steps, which is `Frame.Blend`. |
| `void Dispose()` | Frees the pictures. |

Given `SideEnemyPictures pictures, Frame frame, ReadOnlySpan<Enemy> enemies, float blend`.

```csharp
pictures.Draw(frame, enemies, blend);
```

## SideHeroPicture

[Source](../../src/Shvlchck.FightViews/SideHeroPicture.cs) · [AI guide](../man/AI-Guide.md#draw-heroes-enemies-and-hearts)

`sealed class SideHeroPicture : IDisposable`

Draws a hero who runs, jumps and fights and is seen from the side. Dispose it to free the pictures.

Use the constructor below. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `SideHeroPicture(GameData data, SideHeroLook look, MovesFile moves, GraphicsDevice graphics, int stepsPerSecond, params IReadOnlyList<string> names)` | Loads the pictures. `data` — The game's data. `look` — How the hero looks. `moves` — The file with the moves. `graphics` — The graphics card. `stepsPerSecond` — How many steps the game makes in a second. `names` — The names of the moves. All of them show the pose for an attack. `ShvlchckException` — Thrown when a picture, an animation or a move is missing. `ArgumentNullException` if `look` is null. `ArgumentNullException` if `moves` is null. `ArgumentNullException` if `names` is null. |
| `void Restart()` | Begins from the start, for a fight that begins again. |
| `void Step(Fighter hero, Vector2 velocity, float way, bool hasLanded)` | Follows one step. `hero` — What the rules know about the hero. `velocity` — The speed, in tiles per second. Above 0, X goes to the right and Y up. `way` — How far the hero walked in this step, in tiles. `hasLanded` — Whether the hero came to the ground in this step. `ArgumentNullException` if `hero` is null. |
| `void Draw(Frame frame, Fighter hero, float blend)` | Draws the hero, who blinks for as long as nothing can hit the hero after a hit. `frame` — The frame. It already uses the camera. `hero` — What the rules know about the hero. `blend` — How far the picture is between the last two steps, which is `Frame.Blend`. `ArgumentNullException` if `hero` is null. |
| `void Dispose()` | Frees the pictures. |

Given `SideHeroPicture picture, Frame frame, Fighter hero, float blend`.

```csharp
picture.Draw(frame, hero, blend);
```

***

❰ [Back to the API reference](README.md)
