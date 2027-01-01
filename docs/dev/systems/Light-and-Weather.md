❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Light and weather</h1>

</div>

This system makes a place look like day or night, wet or cold: light and shadows, lamps, the sky, haze and fog, water, materials such as metal and glass, wind, grass, rain, snow and footprints. It also has the looks that cover the whole picture, such as an old film.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Graphics` | All of it | `Core`, `Platform` |

Recipes for it, such as a sunset or a storm, are files of [Effects](Effects.md). Its sounds are in [Sound](Sound.md).

## Public names

| Group | Names |
|---|---|
| Light | `Light`, `Lamp`, `LampFlicker`, `Glow`, `ColorMood`, `BrightLight`, `EyeAdaptation`, `WorldEffects` |
| Sky and air | `Sky` with `SkySun`, `SkyMoon`, `SkyStars`, `SkyClouds`, `SkyNorthernLights`, `SkyShootingStars`, `SkyRainbow` and `SkyFlash`, `TimeOfDay`, `Haze`, `GroundFog`, `Sunbeams` |
| Water | `Water`, `WaterLook`, `WaterRings`, `WaterPoint`, `Sea`, `SeaWaves`, `SeaWave`, `River`, `RiverPoint`, `RiverPlace`, `RiverRock` |
| Materials | `Material`, `MaterialPattern`, `Surroundings` |
| Wind and plants | `Wind`, `Sway`, `MeshCopies`, `MeshCopy`, `CopiedMesh`, `Grass`, `GrassField`, `GrassPlan`, `GrassLook`, `GrassPush`, `Flag` |
| Weather | `Weather`, `FallingKind`, `PuddleArea` |
| Ground that remembers | `GroundMemory`, `GroundPress`, `GroundMark`, `GroundMarks` |
| Flat games | `WaterLine`, `SideWater`, `SideWaterLook`, `FlatWeather`, `Ledge`, `FogBank`, `Slime`, `SlimeDrop`, `Jelly`, `JellyWobble` |
| The whole picture | `PictureLooks`, `PictureChanger`, `ChangeLook`, `ChangeForm`, `BackgroundBlur`, `Bend`, and one type for each look, such as `OldFilm`, `NightVision` and `RainOnLens` |

A game gives most of them to the `Frame` each time it draws, with a method that begins with `Use`, such as `UseLight` or `UseSky`.

## Decisions that hold

**For all of it**

- **A game pays only for what it asks for.** One that asks for nothing is drawn by the same shaders as before, and its pictures stay the same byte for byte.
- **Games cannot add shaders.** So a new look has to be in the engine.
- **Calm effects are the game's switch.** Nothing flashes more than three times in a second, also without it.

**Light and shadows**

- **One light with a direction, a soft one from everywhere, and up to 32 lamps.** When there are more, the least important one fades out softly.
- **Light is calculated in real amounts of light, and mixing stays in the stored colors.** Otherwise every older game would change.
- **Shadows are steady while the camera moves.** The area of the shadow picture has a fixed size and moves by whole pixels.
- **The camera decides whether a lamp is flat or in 3D.** `UseLight` says how dark the world is.
- **Light above white makes a glare.** Colors up to 203 of 255 stay exactly as they were. How far eyes have adapted is measured on the graphics card, and the rules of a game never get it.

**Water**

- **The mirror is the world drawn again,** for one height of water. So a picture can mirror only one height. The sea mirrors only the sky.
- **Waves are computed twice, in C# and in the shader.** Change both together. A test compares them. That is how something can float on what one sees.
- **`River` and `Roads` share no code,** because they only look alike.

**Sky and weather**

- **The hour gives every color,** from the height of the sun, without a jump. Give the hour or the colors, not both. The light goes from the sun to the moon while neither lights.
- **There is one wind for everything.** Its speed does not depend on the height.
- **How wet and how white the world is are two numbers,** `Wetness` and `SnowCover`. A game saves no more. Roofs are found by looking from above.
- **Footprints are kept in C#,** in tiles that are fixed to the world, and not only on the graphics card. So a game can ask for them.

**The whole picture**

- **Looks have one fixed order,** and all of them are one pass. Texts stay easy to read unless a file says `coversTexts`.
- **All parts keep to whole pixels in pixel art.**

## What is still weak

- **Lamps shine through walls and throw no shadows,** in flat games and in 3D.
- **Water:** no breaking waves, no haze below the surface, and the marks of effects are not mirrored. It looks realistic in every style.
- **Metal and glass** show six pictures of their surroundings, taken from one place, and never themselves. Glass throws no shadow. None of it works in flat games.
- **Sky:** a day has 12 hours of light all year. Clouds are painted and throw no shadows.
- **Wind and weather:** hills do not stop the wind, and waves do not follow it. Rain never comes in from the side. Glass, sprites and flat games do not get wet.
- **Footprints** change light and shadow, not the shape of the ground. They are not saved.
- **Slime** does not know walls.
- The Metal shaders for all of this have never been seen on a Mac. Nothing was tried on a weak graphics card.

## Read next

- [The space Light and weather](../../../games/Spaces/src/LightAndWeather/README.md) in the new Common Ground, to see lamps at night, a day with rain and snow, a lake with a river, and materials, all on plain blocks
- In the guide: [Light and shadows](../../man/AI-Guide.md#light-and-shadows), [Sun, moon, clouds and the time of day](../../man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day), [Water](../../man/AI-Guide.md#water-that-mirrors-the-world), [Rain and snow](../../man/AI-Guide.md#rain-snow-and-thunderstorms), [Lamps in a world with depth](../../man/AI-Guide.md#lamps-in-a-world-with-depth), and [2D](../../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)
- [The rules for changing it](../../../.github/agents/SHVLCHCK-Effects.agent.md), and [how to change a shader](../DEVELOPMENT.md#change-a-shader)

**History:** steps 15, 50, 60b, 80, 81, 86, 88 to 95, in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
