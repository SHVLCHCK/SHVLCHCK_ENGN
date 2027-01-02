❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Effects</h1>

</div>

Effects are fire, blasts, spells, hits, rewards, marks on the ground, breaking things and more. An **effect** is something that the engine can do. A **recipe** is one JSON file with values, such as `torch.json`. The library of [SFXEDTR](Editors.md) has several hundred recipes, and a game copies the ones it needs.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Effects` | Reads a recipe, plays it, and says what the game should do | `Core`, `Graphics`, `Particles` |
| `Shvlchck.Particles` | Dust, sparks and other small pictures that fly | `Core`, `Graphics` |
| `Shvlchck.Graphics` | Painted patterns, bands, pieces, marks, and shapes with a look | `Core`, `Platform` |

`EffectSounds` in [`Shvlchck.SoundMaking`](Sound.md) plays the sounds of a recipe.

## Public names

| Group | Names |
|---|---|
| Playing | `Effect`, `EffectPlayer`, `PlayingEffect`, `EffectBeginning`, `EffectSpot`, `EffectWeapon`, `EffectSurface`, `EffectMarks`, `EffectWorld` |
| What the game should do | `EffectWish`, `EffectWishKind`, `EffectFeel`, `ViewFlash` |
| The file | `EffectFile`, `EffectVariant`, `EffectControl`, `EffectTheme`, `CurvePoint`, `ArtStyle`, `ArtStyleName`, `PartImportance` |
| Parts of an effect | `EffectPart`, and one type for each kind, such as `ParticlesPart`, `PuffsPart`, `BeamPart`, `PiecesPart`, `WordPart` and `SoundPart` |
| Whole families | `EffectMood`, `EffectSky`, `EffectWater`, `EffectWeather`, `EffectMaterial`, `EffectScreen`, `EffectChange` and others, each with a type that ends in `Values` |
| Particles | `Particle`, `ParticleCloud`, `ParticleView`, `ParticleBurst`, `ParticleStream`, `ParticleMaker`, `ParticleHabits`, `ParticleLook`, `ParticleFade` |
| In Graphics | `Painting`, `PatternPainting`, `Ribbon`, `Silhouette`, `Guise`, `BreakPattern`, `BrokenPiece`, `BrokenMesh`, `ViewShake`, `DrawnPicture`, `SoftSpot` |

## The four rules

These are csb's.

| A game needs | What happens |
|---|---|
| A new effect | It is added to the engine. The game and SFXEDTR use it |
| A new recipe | It is added to the game, and to SFXEDTR |
| An effect that exists | The game uses the one in the engine |
| A recipe that exists | The game gets a copy from SFXEDTR. Later changes there never change the game |

## Decisions that hold

- **An effect never changes the game.** It has wishes, such as a shake, a flash, a freeze or a sound. The game reads them after each step, and `EffectFeel` does them for a game that wants that.
- **In a fight, the fight owns the freeze.** Then `CanFreeze` is false.
- **Every file is complete.** There are no files that say only what differs from another one. A game can change single values while it loads one, with `EffectVariant`, such as for each faction of a card game. The result is checked like a file.
- **A value is a number, two numbers to choose from, or a curve.** Colors have names. A color or a control that nothing uses is a mistake.
- **Controls only multiply,** from 0 to 2. All effects have size, speed and strength, and up to four of their own.
- **The same number for chance gives the same effect.** Each part has random numbers of its own, so one more part does not change the others.
- **The number of particles is fixed.** When there is no room, the least important effect goes first.
- **There are 13 kinds of parts, and they stay few. Patterns may grow.** A pattern is a formula and not a picture.
- **Three styles:** realistic, cartoon with 12 to 15 pictures a second, and pixel art with 12 on whole pixels.
- **Nothing flashes more than three times in a second,** also when several effects play. `FlashGuard` watches it. Black and white, and lightning, count too.
- **Whatever breaks is put together exactly at first,** and the game goes on drawing it until then. Pieces are made while loading.
- **Marks and words outlive their effect.** There are at most 64 marks and 48 words, and the oldest go first.
- **A health bar that follows late is not an effect.** It is a `BlendedValue`.

## What is still weak

- Marks in 3D need a camera with perspective and solid shapes below them. Beams go through everything.
- Something that burns and is stone at the same time shows only the fire.
- An effect with words needs a font from the game.
- Shapes with holes or dents cannot be broken.
- Nobody but csb has heard the sounds. Which effects should look or sound better is a list of csb's own.

## Read next

- [The space Effects](../../../games/Spaces/src/Effects/README.md) in Common Ground, to see ten effects between two blocks
- [Play an effect from the library](../../man/AI-Guide.md#play-an-effect-from-the-library) and [what the library has](../../man/AI-Guide.md#what-the-library-has) in the guide, and the command `effects`
- [Adding effects](../Adding-Effects.md), with the prompts for new ones and what the engine cannot do yet
- [The rules for changing effects](../../../.github/agents/SHVLCHCK-Effects.agent.md), and how to [add a pattern](../DEVELOPMENT.md#add-a-painted-pattern), [a look](../DEVELOPMENT.md#add-a-look-of-the-whole-picture) or [a shape](../DEVELOPMENT.md#add-a-painted-shape)

**History:** steps 60c, 79, 82 to 87, 95, 98, in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
