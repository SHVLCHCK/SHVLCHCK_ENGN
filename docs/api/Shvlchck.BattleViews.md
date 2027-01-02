❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.BattleViews</h1>

</div>

Shows a turn-based battle on a grid. It plays events in order while the battle keeps its current state. It uses [Shvlchck.Audio](Shvlchck.Audio.md), [Shvlchck.Battles](Shvlchck.Battles.md), [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Graphics](Shvlchck.Graphics.md), [Shvlchck.Grids](Shvlchck.Grids.md), [Shvlchck.MapViews](Shvlchck.MapViews.md), [Shvlchck.TileMaps](Shvlchck.TileMaps.md).

| Type | What it does |
| --- | --- |
| [BattleLook](#battlelook) | How a battle on a map with tiles looks, for data files. |
| [BattleFigureLook](#battlefigurelook) | How somebody looks who fights in a battle, for data files. |
| [BattleConditionLook](#battleconditionlook) | How a condition shows, for data files. |
| [BattleTimes](#battletimes) | How long everything takes in the picture of a battle, in seconds, for data files. |
| [BattleColors](#battlecolors) | The colors of the signs in the picture of a battle, for data files. |
| [BattlePicture](#battlepicture) | Draws a battle on a map with tiles, everybody in it, and what the player's choice would do. |
| [BattleShow](#battleshow) | Shows what happened in the battle one after the other. |
| [BattleSoundSettings](#battlesoundsettings) | The files of the sounds of a battle, for data files. |
| [BattleSounds](#battlesounds) | Plays the sounds of a battle when it shows what they belong to. |
| [BattleTexts](#battletexts) | The texts of a battle, for data files. |
| [BattleWords](#battlewords) | Puts into words what the player can do now, and what it would do. |
| [ShownFighter](#shownfighter) | Somebody as the picture shows them now, which is a little behind the rules. |
| [TileSigns](#tilesigns) | Draws simple signs on a map with tiles: filled tiles, edges around them, and rows of small squares above somebody's head. |

## BattleLook

[Source](../../src/Shvlchck.BattleViews/BattleLook.cs) · [AI guide](../man/AI-Guide.md#show-a-battle)

`sealed record BattleLook`

How a battle on a map with tiles looks, for data files. The rules are in the two files of the battle.

Create it with `new BattleLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float ViewTilesWide { get; init; }` | Gets how many tiles the picture shows from left to right at least. In a data file, minimum `4`, maximum `100`. |
| `required float ViewTilesHigh { get; init; }` | Gets how many tiles it shows from top to bottom. In a data file, minimum `4`, maximum `100`. |
| `required float MapTilesUp { get; init; }` | Gets how far the map is above the middle of the picture. In a data file, minimum `-20`, maximum `20`. |
| `required IReadOnlyDictionary<string, string> Things { get; init; }` | Gets what stands or lies on the tiles, by their characters in the file of the battle. |
| `required IReadOnlyDictionary<string, BattleFigureLook> Figures { get; init; }` | Gets everybody who fights, by their names in the file of the fighters. |
| `required IReadOnlyDictionary<string, BattleConditionLook> Conditions { get; init; }` | Gets the conditions, by their names in the file of the fighters. |
| `required BattleTimes Seconds { get; init; }` | Gets how long everything takes. |
| `required BattleColors Colors { get; init; }` | Gets the colors of the signs on the ground and above the heads. |

## BattleFigureLook

[Source](../../src/Shvlchck.BattleViews/BattleLook.cs) · [AI guide](../man/AI-Guide.md#show-a-battle)

`sealed record BattleFigureLook`

How somebody looks who fights in a battle, for data files.

Create it with `new BattleFigureLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Name { get; init; }` | Gets the name on the screen. |
| `required MapFigureLook Look { get; init; }` | Gets the pictures. |
| `required float SignsTilesUp { get; init; }` | Gets how far the squares for the health are above the feet, in tiles. In a data file, minimum `0`, maximum `10`. |
| `required string Act { get; init; }` | Gets the movement of an action. |
| `required string Hurt { get; init; }` | Gets the movement of somebody who loses health. |
| `required string Out { get; init; }` | Gets the movement of somebody who is out. |

## BattleConditionLook

[Source](../../src/Shvlchck.BattleViews/BattleLook.cs) · [AI guide](../man/AI-Guide.md#show-a-battle)

`sealed record BattleConditionLook`

How a condition shows, for data files.

Create it with `new BattleConditionLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required Color Color { get; init; }` | Gets the color of its square above the head. |
| `required string Text { get; init; }` | Gets what it does, after a name, such as 'is slowed down'. |

## BattleTimes

[Source](../../src/Shvlchck.BattleViews/BattleLook.cs) · [AI guide](../man/AI-Guide.md#show-a-battle)

`sealed record BattleTimes`

How long everything takes in the picture of a battle, in seconds, for data files.

Create it with `new BattleTimes { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Tile { get; init; }` | Gets how long going one tile takes. In a data file, minimum `0.01`, maximum `5`. |
| `required float FastTile { get; init; }` | Gets how long being pushed or charging one tile takes. In a data file, minimum `0.01`, maximum `5`. |
| `required float Act { get; init; }` | Gets how long the whole movement of an action takes. In a data file, minimum `0.01`, maximum `5`. |
| `required float ToHit { get; init; }` | Gets how long it takes from the beginning of an action until it hits. In a data file, minimum `0.01`, maximum `5`. |
| `required float Change { get; init; }` | Gets how long losing or getting health takes, or a new condition. In a data file, minimum `0.01`, maximum `5`. |
| `required float Leave { get; init; }` | Gets how long somebody takes to leave the map or to come to it. In a data file, minimum `0.01`, maximum `5`. |
| `required float Turn { get; init; }` | Gets how long the break between two turns is. In a data file, minimum `0.01`, maximum `5`. |

## BattleColors

[Source](../../src/Shvlchck.BattleViews/BattleLook.cs) · [AI guide](../man/AI-Guide.md#show-a-battle)

`sealed record BattleColors`

The colors of the signs in the picture of a battle, for data files.

Create it with `new BattleColors { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required Color Place { get; init; }` | Gets the color of the tiles where the chosen one can go. |
| `required Color Way { get; init; }` | Gets the color of the way there. |
| `required Color Pointer { get; init; }` | Gets the color of the edge of the tile that is pointed at. |
| `required Color Chosen { get; init; }` | Gets the color of the edge around the chosen one. |
| `required Color Target { get; init; }` | Gets the color of the edge around whoever the action can get at. |
| `required Color Foreseen { get; init; }` | Gets the color of what the choice would change. |
| `required Color HeroHealth { get; init; }` | Gets the color of the health of the side of the player. |
| `required Color EnemyHealth { get; init; }` | Gets the color of the health of the other side. |
| `required Color LostHealth { get; init; }` | Gets the color of health that is lost. |

## BattlePicture

[Source](../../src/Shvlchck.BattleViews/BattlePicture.cs) · [AI guide](../man/AI-Guide.md#show-a-battle)

`sealed class BattlePicture : IDisposable`

Draws a battle on a map with tiles, everybody in it, and what the player's choice would do. Dispose it to free the pictures. Call `Step` in each step, and `Begin` when another battle begins on the same map.

Use the constructor below. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `BattlePicture(GameData data, BattleLook look, string lookFile, string groundFile, BattleFile file, Battle battle, GraphicsDevice graphics, int stepsPerSecond)` | Loads the pictures. `data` — The game's data. `look` — How the battle looks. `lookFile` — The file with the look, for the message when something is missing in it. `groundFile` — The file with the pictures of the ground, such as `ground/ground.json`. It has the format of `MapGroundFile`. `file` — The file of the battle, whose rows are the map. `battle` — The battle. `graphics` — The graphics card. `stepsPerSecond` — How many steps the game makes in a second. `ShvlchckException` — Thrown when a look, a picture or an animation is missing. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `look` is null. `ArgumentNullException` if `file` is null. `ArgumentNullException` if `battle` is null. `ArgumentNullException` if `graphics` is null. |
| `BattleShow Show { get; }` | Gets what shows one after the other what happened. |
| `Vector2? FindPlace(Vector2 pixel, ScreenSize screen)` | Finds the place on the map that is below a pixel, such as for the mouse. `pixel` — The pixel, counted from the upper left corner. `screen` — The size of the window. |
| `void Begin(Battle newBattle)` | Shows another battle on the same map from its beginning. `newBattle` — The battle. `ArgumentNullException` if `newBattle` is null. |
| `void Step(IReadOnlyList<BattleEvent> happened, IReadOnlyList<GridPlace> wayOfWalker)` | Goes on by one step. `happened` — What happened in the battle in this step, which is what `Battle.Do` gave. `wayOfWalker` — The way of whoever went in this step, from `Battle.CopyWay`. `ArgumentNullException` if `happened` is null. `ArgumentNullException` if `wayOfWalker` is null. |
| `void Draw(Frame frame, BattleChooser? chooser, float blend)` | Draws the battle. `frame` — The frame. It uses the camera of the battle afterward. `chooser` — What the player chooses, or null when the player cannot choose now. It shows only when nothing else does. `blend` — How far the picture is between the last two steps, which is `Frame.Blend`. `ArgumentNullException` if `frame` is null. |
| `void Dispose()` | Frees the pictures. |

Given `BattlePicture picture, Battle battle`.

```csharp
picture.Begin(battle);
```

## BattleShow

[Source](../../src/Shvlchck.BattleViews/BattleShow.cs) · [AI guide](../man/AI-Guide.md#show-a-battle)

`sealed class BattleShow`

Shows what happened in the battle one after the other. It never changes the battle. `BattlePicture` has one. Ask it whether something still shows, and let nothing new happen until then.

Get it from `BattlePicture.Show`.

| Member | What it does |
| --- | --- |
| `IReadOnlyList<ShownFighter> Fighters { get; }` | Gets everybody, with the numbers that they have in the battle. |
| `bool IsShowing { get; }` | Gets whether something still shows that happened before. |
| `IReadOnlyList<BattleEvent> Begun { get; }` | Gets what began to show in the last step, for the sounds. |

## BattleSoundSettings

[Source](../../src/Shvlchck.BattleViews/BattleSounds.cs) · [AI guide](../man/AI-Guide.md#show-a-battle)

`sealed record BattleSoundSettings`

The files of the sounds of a battle, for data files.

Create it with `new BattleSoundSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required IReadOnlyDictionary<string, string> Actions { get; init; }` | Gets the sounds when an action begins, by its name. |
| `required IReadOnlyDictionary<string, string> Events { get; init; }` | Gets the sounds when something happens to somebody, by what it is. |

## BattleSounds

[Source](../../src/Shvlchck.BattleViews/BattleSounds.cs) · [AI guide](../man/AI-Guide.md#show-a-battle)

`sealed class BattleSounds`

Plays the sounds of a battle when it shows what they belong to.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `BattleSounds(GameData data, BattleSoundSettings look, SoundMixer mixer)` | Loads the sounds. `data` — The game's data. `look` — The files of the sounds. `mixer` — What plays them. `ShvlchckException` — Thrown when a sound is missing. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `look` is null. `ArgumentNullException` if `mixer` is null. |
| `void Play(in BattleEvent begun)` | Plays the sound of something that began to show, if it has one. An action without one uses the sound for all actions. `begun` — What began, from `BattleShow.Begun`. |

Given `BattleSounds sounds, BattleEvent begun`.

```csharp
sounds.Play(begun);
```

## BattleTexts

[Source](../../src/Shvlchck.BattleViews/BattleTexts.cs) · [AI guide](../man/AI-Guide.md#show-a-battle)

`sealed record BattleTexts`

The texts of a battle, for data files. Actions of the player in braces, such as `{choose}`, become their keys.

Create it with `new BattleTexts { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Welcome { get; init; }` | Gets the text before the first battle. |
| `required IReadOnlyDictionary<string, string> Ends { get; init; }` | Gets the texts after a battle, by how it ended. |
| `required string Choice { get; init; }` | Gets the text that says how to choose a level. |
| `required IReadOnlyDictionary<string, string> Levels { get; init; }` | Gets the names of the levels. |
| `required string Top { get; init; }` | Gets the line at the top. |
| `required string OwnTurn { get; init; }` | Gets the words for the turn of the player. |
| `required string OtherTurn { get; init; }` | Gets the words for the turn of the others. |
| `required string Help { get; init; }` | Gets the text with the keys. |
| `required IReadOnlyDictionary<string, string> Actions { get; init; }` | Gets the names of the actions. |
| `required string UsesLeft { get; init; }` | Gets the text after the name of an action that can be used only a few times. |
| `required IReadOnlyDictionary<string, string> Foreseen { get; init; }` | Gets the texts for what a confirmation would do. |
| `required IReadOnlyDictionary<string, string> Refusals { get; init; }` | Gets the texts for why something cannot be done, by the name of the reason. |

## BattleWords

[Source](../../src/Shvlchck.BattleViews/BattleWords.cs) · [AI guide](../man/AI-Guide.md#show-a-battle)

`sealed class BattleWords(BattleTexts texts, BattleLook look, string lookFile)`

Puts into words what the player can do now, and what it would do. `texts` — The texts. `look` — How everybody looks, for their names and for what the conditions do. `lookFile` — The file with the texts and the look, for the message when something is missing in it.

Pass the arguments shown above.

| Member | What it does |
| --- | --- |
| `static string ToKey<T>(T value) where T : struct, Enum` | Gives a name as the files write it, such as `outOfReach`. `T` — The kind of name. `value` — The value. |
| `string WriteTop(Battle battle, bool isChoosingLevel)` | Writes how the battle stands, or how to choose a level. `battle` — The battle. `isChoosingLevel` — Whether the player chooses a level now. `ArgumentNullException` if `battle` is null. |
| `string WriteChoice(Battle battle, BattleChooser chooser, int doneCount)` | Writes who is chosen, with what, and what a confirmation would do. `battle` — The battle. `chooser` — What the player chooses. `doneCount` — How many commands were done, so that it notices a change. `ArgumentNullException` if `battle` is null. `ArgumentNullException` if `chooser` is null. |

## ShownFighter

[Source](../../src/Shvlchck.BattleViews/ShownFighter.cs) · [AI guide](../man/AI-Guide.md#show-a-battle)

`sealed class ShownFighter`

Somebody as the picture shows them now, which is a little behind the rules.

Get it from `BattleShow.Fighters`.

| Member | What it does |
| --- | --- |
| `const string Stand = "stand"` | The animation of somebody who does nothing. |
| `const string Walk = "walk"` | The animation of somebody who goes. |
| `MapFigureMotion Motion { get; }` | Gets the movement that shows. |
| `BattleFigureLook Figure { get; }` | Gets how this one looks. |
| `bool IsHere { get; }` | Gets whether this one is on the map. |
| `int Health { get; }` | Gets the health that shows. |
| `IReadOnlyList<string> Conditions { get; }` | Gets the names of the conditions that show, in the order in which they came. |
| `Vector2 Place { get; }` | Gets the tile, with parts of tiles on the way to another one. |
| `Vector2 PreviousPlace { get; }` | Gets the place before the last step. |
| `Vector2 Look { get; }` | Gets where this one looks. |

## TileSigns

[Source](../../src/Shvlchck.BattleViews/TileSigns.cs) · [AI guide](../man/AI-Guide.md#show-a-battle)

`sealed class TileSigns`

Draws simple signs on a map with tiles: filled tiles, edges around them, and rows of small squares above somebody's head.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `TileSigns(GraphicsDevice graphics)` | Makes the picture. `graphics` — The graphics card. `ArgumentNullException` if `graphics` is null. |
| `void Fill(Frame frame, GridPlace tile, Color color)` | Fills a tile, with a little space around it. `frame` — The frame. It already uses the camera. `tile` — The tile. `color` — The color. |
| `void DrawEdge(Frame frame, GridPlace tile, Color color)` | Draws an edge around a tile. `frame` — The frame. It already uses the camera. `tile` — The tile. `color` — The color. |
| `void DrawPip(Frame frame, Vector2 center, int index, int count, Color color)` | Draws one of the small squares of a row. `frame` — The frame. `center` — The middle of the whole row. `index` — Which one it is, from the left. `count` — How many the row has. `color` — Its color. |

***

❰ [Back to the API reference](README.md)
