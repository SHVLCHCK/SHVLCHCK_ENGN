❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Graphics.Screen</h1>

</div>

Apply a look to a whole picture or change from one picture to another. The game controls when the scene changes. These types belong to [Graphics](Shvlchck.Graphics.md), which uses [Core](Shvlchck.Core.md) and [Platform](../../src/Shvlchck.Platform/).

| Type | What it does |
| --- | --- |
| [BigPixels](#bigpixels) | Shows the picture with fewer and larger pixels. |
| [BrokenSignal](#brokensignal) | A bad signal: rows slip to the side, colors come apart, and some blocks are wrong. |
| [ChangeForm](#changeform) | How one picture becomes the next. |
| [ChangeLook](#changelook) | What a change from one picture to the next looks like. |
| [ColorFringes](#colorfringes) | Red and blue come a little apart, as with a cheap lens. |
| [DangerAtEdges](#dangeratedges) | Danger that creeps in from the edges, such as when a player has little life left. |
| [FisheyeLens](#fisheyelens) | A very wide lens. |
| [FrostOnLens](#frostonlens) | Frost that grows from the edges of the lens. |
| [NightVision](#nightvision) | Glasses for the night: everything is seen in one color and with grain, and dark places are brighter. |
| [OldFilm](#oldfilm) | An old film: one color, grain, scratches, dust and a dark edge. |
| [OldTv](#oldtv) | The screen of an old TV or of a machine in an arcade. |
| [PictureChanger](#picturechanger) | Changes from what is on the screen now to something else, for example from a menu to the game. |
| [PictureLooks](#picturelooks) | Changes how the whole finished picture looks: as on an old TV, in an old film, with rain on the lens and more. |
| [RainOnLens](#rainonlens) | Rain drops on the lens. |

## BigPixels

[Source](../../src/Shvlchck.Graphics/BigPixels.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

Shows the picture with fewer and larger pixels. `Strength` — How far the pixels have grown, from 0 for those of the screen to 1 for those of `Height`.

Construct with `BigPixels(float Strength)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `int Height { get; init; } = 180` | Gets how many pixels are above each other, from 8 to 1080. |
| `int ColorSteps { get; init; }` | Gets how many steps of brightness red, green and blue have, from 2 to 64, or 0 for all of them. A few look like an old game. |

## BrokenSignal

[Source](../../src/Shvlchck.Graphics/BrokenSignal.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

A bad signal: rows slip to the side, colors come apart, and some blocks are wrong. It gets worse and better again. It changes six times in one second at most, so that it never flashes more than three times. `Strength` — How much of it is seen, from 0 for nothing to 1.

Construct with `BrokenSignal(float Strength)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `float Slip { get; init; } = 0.6f` | Gets how far the rows slip, from 0 to 1. |
| `float Fringes { get; init; } = 0.5f` | Gets how far the colors come apart, from 0 to 1. |
| `float Blocks { get; init; } = 0.5f` | Gets how many blocks are wrong, from 0 to 1. |

## ChangeForm

[Source](../../src/Shvlchck.Graphics/ChangeForm.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

How one picture becomes the next.

| Value | Behavior |
| --- | --- |
| `Fade = 0` | The new picture comes softly. |
| `Circle = 1` | A circle with the new picture grows. With `ChangeLook.Between`, a circle closes and opens again. |
| `Wipe = 2` | The new picture comes from one side. |
| `BigPixels = 3` | The pixels grow until nothing can be recognized, and get smaller again. |
| `Melting = 4` | The old picture runs down like wax. |
| `Blinds = 5` | The slats of a blind turn one after the other. |
| `Slash = 6` | A cut goes through the old picture, and both halves slide away. |
| `Burning = 7` | The old picture burns away like paper. |
| `Shattering = 8` | The old picture breaks like glass and falls down. |
| `TvOff = 9` | The old picture goes out as on an old TV, and the new one goes on. |

## ChangeLook

[Source](../../src/Shvlchck.Graphics/ChangeLook.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

What a change from one picture to the next looks like. Give it to `PictureChanger.Start`. `Form` — How the picture changes.

Construct with `ChangeLook(ChangeForm Form)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `Vector2 Point { get; init; } = new(0.5f, 0.5f)` | Gets where it begins, from (0, 0) for the top left corner of the picture to (1, 1) for the bottom right one. A circle, a slash and shattering use it. |
| `Vector2 Side { get; init; } = new(-1f, 0f)` | Gets the side that changes first, with X to the right and Y up. The length makes no difference. A wipe, blinds and burning use it. A slash cuts across it. |
| `float EdgeWidth { get; init; } = 0.3f` | Gets how wide the glowing border between both pictures is, from 0 for none to 1. |
| `Color Color { get; init; } = new(1f, 0.45f, 0.1f)` | Gets the color of the border. A lower alpha makes it weaker. |
| `Color HotColor { get; init; } = new(1f, 0.95f, 0.8f)` | Gets the color where the border is brightest. |
| `Color? Between { get; init; }` | Gets a color that covers the old picture before the new one comes, or null to go straight to the new one. A fade, a circle, a wipe and blinds use it. |
| `int Count { get; init; }` | Gets how many slats a blind has, how many columns run down in the height of the picture, how many pixels are left at most, or how fine the border of a fire is, from 1 to 64. 0 takes what looks good. |
| `float Seed { get; init; }` | Gets a number from 0 to 1 that makes this change different from others. |

## ColorFringes

[Source](../../src/Shvlchck.Graphics/ColorFringes.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

Red and blue come a little apart, as with a cheap lens. `Strength` — How much of it is seen, from 0 for nothing to 1.

Construct with `ColorFringes(float Strength)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `float InMiddle { get; init; } = 0f` | Gets how much of it is also seen near the middle of the picture, from 0 for only at the edge to 1. |

## DangerAtEdges

[Source](../../src/Shvlchck.Graphics/DangerAtEdges.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

Danger that creeps in from the edges, such as when a player has little life left. `Strength` — How much of it is seen, from 0 for nothing to 1.

Construct with `DangerAtEdges(float Strength)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `Color Color { get; init; } = new(0.75f, 0.03f, 0.05f)` | Gets the color. |
| `float Reach { get; init; } = 0.5f` | Gets how far it reaches into the picture, from 0 to 1. |
| `float Roughness { get; init; } = 0.6f` | Gets how ragged its border is, from 0 to 1. |
| `float Beats { get; init; } = 1f` | Gets how many times in one second it beats like a heart, from 0 to 2. |
| `float BeatStrength { get; init; } = 0.6f` | Gets how strong the beat is, from 0 for none to 1. |

## FisheyeLens

[Source](../../src/Shvlchck.Graphics/FisheyeLens.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

A very wide lens. The middle of the picture looks larger, and its edge is squeezed. The corners stay in their places, so nothing outside of the picture is ever seen. `Strength` — How much of it is seen, from 0 for nothing to 1.

Construct with `FisheyeLens(float Strength)`. The arguments are init-only properties and deconstruct in that order.

## FrostOnLens

[Source](../../src/Shvlchck.Graphics/FrostOnLens.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

Frost that grows from the edges of the lens. The strength says how much of the picture is frozen. `Strength` — How much of it is seen, from 0 for nothing to 1.

Construct with `FrostOnLens(float Strength)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `Color Color { get; init; } = new(0.82f, 0.92f, 1f)` | Gets the color of the ice. |
| `float Needles { get; init; } = 0.7f` | Gets how clearly the needles of the ice are seen, from 0 to 1. |
| `float Thickness { get; init; } = 0.8f` | Gets how much the ice hides, from 0 for clear ice to 1. |

## NightVision

[Source](../../src/Shvlchck.Graphics/NightVision.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

Glasses for the night: everything is seen in one color and with grain, and dark places are brighter. `Strength` — How much of it is seen, from 0 for nothing to 1.

Construct with `NightVision(float Strength)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `Color Color { get; init; } = new(0.35f, 1f, 0.45f)` | Gets the color of the light. |
| `float Grain { get; init; } = 0.5f` | Gets how much grain there is, from 0 to 1. |
| `float Boost { get; init; } = 0.6f` | Gets how much brighter dark places get, from 0 to 1. |
| `float Glasses { get; init; } = 1f` | Gets how much of the round, dark edge of the glasses is seen, from 0 to 1. |

## OldFilm

[Source](../../src/Shvlchck.Graphics/OldFilm.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

An old film: one color, grain, scratches, dust and a dark edge. `Strength` — How much of it is seen, from 0 for nothing to 1.

Construct with `OldFilm(float Strength)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `Color Color { get; init; } = new(1f, 0.86f, 0.66f)` | Gets the color of the film. White is black and white. |
| `float Grain { get; init; } = 0.5f` | Gets how much grain there is, from 0 to 1. |
| `float Scratches { get; init; } = 0.5f` | Gets how many scratches and how much dust there are, from 0 to 1. |
| `float Unrest { get; init; } = 0.5f` | Gets how unsteady the picture and its light are, from 0 to 1. It never flashes. |
| `float DarkEdge { get; init; } = 0.5f` | Gets how dark the edge of the picture is, from 0 to 1. |

## OldTv

[Source](../../src/Shvlchck.Graphics/OldTv.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

The screen of an old TV or of a machine in an arcade. `Strength` — How much of it is seen, from 0 for nothing to 1.

Construct with `OldTv(float Strength)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `float Curve { get; init; } = 0.5f` | Gets how curved the screen is, from 0 for flat to 1. |
| `float Lines { get; init; } = 0.5f` | Gets how dark the lines between the rows are, from 0 to 1. |
| `int LineCount { get; init; } = 240` | Gets how many rows there are. A small window shows fewer, because each of them needs two pixels. It goes from 60 to 540. |
| `float Softness { get; init; } = 0.5f` | Gets how soft the picture is, from 0 for sharp to 1. |
| `float Stripes { get; init; } = 0.4f` | Gets how clearly the red, green and blue stripes of the screen are seen, from 0 to 1. |
| `float DarkEdge { get; init; } = 0.5f` | Gets how dark the edge of the screen is, from 0 to 1. |
| `float Band { get; init; } = 0.4f` | Gets how clearly a slightly brighter band moves down the screen, from 0 to 1. |

## PictureChanger

[Source](../../src/Shvlchck.Graphics/PictureChanger.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

Changes from what is on the screen now to something else, for example from a menu to the game. Before the game changes to its next scene, call `Start` with what draws the present one. It is kept as a picture. From then on, call `Step` in every step and `Use` at the end of every picture. The new scene goes on below the change, and at the end it is seen exactly as it is. Everything on the picture changes, also texts and menus. A new change can start while another one runs. It then begins with what was seen.

 Dispose it when you finish using it.

| Member | Behavior |
| --- | --- |
| `PictureChanger(GraphicsDevice device)` | Creates something that changes pictures. Keep it as long as the game runs. `device` — The connection to the graphics card. Passing null for `device` throws `ArgumentNullException`. |
| `ChangeLook Look { get; }` | Gets what the change looks like. |
| `float Share { get; }` | Gets how far the change has come, from 0 for only the old picture to 1 for only the new one. |
| `bool IsOver { get; }` | Gets whether only the new picture is seen. |
| `void Start(in ChangeLook look, float seconds, ScreenSize size, Action<Frame> drawWhatIsSeenNow)` | Starts a change. Call it before the game changes anything. `look` — What it looks like. `seconds` — How long it takes, above 0. `size` — How large the window is, such as the last `Frame.ScreenSize`. `drawWhatIsSeenNow` — Draws the picture that is on the screen now, such as `Game.Draw`. When it calls `Use` itself, a change that still runs is also on it. `ArgumentException` — Thrown when one of the numbers is not possible. `ShvlchckException` — Thrown when the graphics card fails. Passing null for `drawWhatIsSeenNow` throws `ArgumentNullException`. |
| `void Step(float stepSeconds)` | Lets time go by. Without it, the change stands still. `stepSeconds` — How much time went by. `ArgumentOutOfRangeException` — Thrown when the time is below 0. |
| `void GoTo(float share)` | Goes to a moment of the change, such as 0.5 for the middle. `share` — How far it has come, from 0 to 1. `ArgumentOutOfRangeException` — Thrown when it is not a number from 0 to 1. |
| `void Stop()` | Ends the change at once. Only the new picture is seen. |
| `void Use(Frame frame)` | Shows the change on a picture. Call it for every picture. When the change is over, it does nothing. `frame` — The picture, with the new scene. Passing null for `frame` throws `ArgumentNullException`. |
| `void Dispose()` | Frees the memory that the old pictures take. |

Example from the AI guide

*Not compiled.*

```csharp
changer!.Use(frame);
```

## PictureLooks

[Source](../../src/Shvlchck.Graphics/PictureLooks.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

Changes how the whole finished picture looks: as on an old TV, in an old film, with rain on the lens and more. Use it with `Frame.UseLooks`. Every look that is not null is seen, and any number of them work at once. Whatever the order is in which a game sets them, the picture always goes through them in this one, from the world to the eyes of the player: `Rain` and `Frost` on the lens, `Fisheye`, `Fringes`, `BigPixels`, `NightVision`, `Danger`, `Film`, `Signal`, `Tv`. So an old TV can show an old film, and rain is in front of the camera and not on the TV. All of them together take one more pass over the picture, however many there are. A picture without a look takes none.

Create with `new PictureLooks()`.

| Member | Behavior |
| --- | --- |
| `RainOnLens? Rain { get; set; }` | Gets or sets the rain drops on the lens, or null for none. |
| `FrostOnLens? Frost { get; set; }` | Gets or sets the frost on the lens, or null for none. |
| `FisheyeLens? Fisheye { get; set; }` | Gets or sets the round view of a fisheye, or null for none. |
| `ColorFringes? Fringes { get; set; }` | Gets or sets the colors that come apart, or null for none. |
| `BigPixels? BigPixels { get; set; }` | Gets or sets the big pixels, or null for none. |
| `NightVision? NightVision { get; set; }` | Gets or sets the glasses for the night, or null for none. |
| `DangerAtEdges? Danger { get; set; }` | Gets or sets the danger that creeps in from the edges, or null for none. |
| `OldFilm? Film { get; set; }` | Gets or sets the old film, or null for none. |
| `BrokenSignal? Signal { get; set; }` | Gets or sets the broken signal, or null for none. |
| `OldTv? Tv { get; set; }` | Gets or sets the old TV, or null for none. |
| `bool CoverScreen { get; set; }` | Gets or sets whether the looks also change what `Frame.DrawOnScreen(in Sprite)` draws, such as texts and menus. False keeps them easy to read. True looks more like one real old screen. |
| `float Seconds { get; set; }` | Gets or sets how much time went by, in seconds. What moves in a look moves with it. `ArgumentOutOfRangeException` — Thrown when it is not an ordinary number. |
| `float Seed { get; set; }` | Gets or sets a number from 0 to 1 that makes the drops, scratches and so on different from those of another game. `ArgumentOutOfRangeException` — Thrown when it is not a number from 0 to 1. |

## RainOnLens

[Source](../../src/Shvlchck.Graphics/RainOnLens.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

Rain drops on the lens. Some sit there, and others run down and wipe a way through them. Each drop shows the picture behind it upside down, as real ones do. `Strength` — How much of it is seen, from 0 for nothing to 1.

Construct with `RainOnLens(float Strength)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `float Size { get; init; } = 1f` | Gets how large the drops are. 1 is a normal size. It goes from 0.25 to 4. |
| `float Speed { get; init; } = 1f` | Gets how fast the drops run down. 1 is normal. It goes from 0 to 3. |
| `float Mist { get; init; } = 0.5f` | Gets how misty the lens is between the drops, from 0 for clear to 1. |

***

❰ [Back to the API reference](README.md)
