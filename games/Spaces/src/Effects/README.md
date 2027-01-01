# Effects

## What it does

Two blocks stand on a dark evening, and effects from the library of SFXEDTR play between them: a campfire, smoke, a blast, sparks, fireworks, magic, lightning from one block to the other, a portal, glass that breaks, and confetti. The bright ones light the blocks and the ground. They also play their own sounds and shake the view.

The left and right keys choose an effect, and one key plays it again. Another key makes all of them calm, for people who get sick from shaking and flashes.

![A blast between a blue and a red block, which lights the ground](../../docs/man/img/effects.png)

## Which files to change

| To change | Data | Code | Engine |
|---|---|---|---|
| The row of effects, and where and how large each one is | [placeholder_effects.json](../data/effects/placeholder_effects.json) | [EffectsSpace.cs](EffectsSpace.cs) | [Shvlchck.Effects](../../../../src/Shvlchck.Effects) |
| One effect | [placeholder_campfire.json](../data/effects/placeholder_campfire.json) and the others beside it, which [SFXEDTR](../../../../editors/SFXEDTR/docs/man/README.md) opens | | The same |
| The sound of an effect | The files in [sounds](../data/sounds), which the effect names | | [Shvlchck.SoundMaking](../../../../src/Shvlchck.SoundMaking) |

To add one from the library, copy its file and its sounds, and add a line to the row.

**From blocks to pictures:** the effects are already the real ones. In the guide, [Play an effect from the library](../../../../docs/man/AI-Guide.md#play-an-effect-from-the-library) has all of them, and [Night, lamps and glow](../../../../docs/man/AI-Guide.md#night-lamps-and-glow) says how they light a flat picture.

## What usually goes wrong

- **The view never shakes, and nothing is heard.** An effect only wishes for it. Give its `Wishes` to `EffectFeel` and `EffectSounds` in each step.
- **Lightning is a short spark.** An effect that goes from one place to another needs `ReachTo`.
- **A fire does not light the blocks.** In a flat picture, lamps are only seen when it is darker. Give the picture a `LightColor`.
- **The first blast of a game stops the picture for a moment.** Call `Prepare` for each effect while the place loads.
- **A fire never ends.** Some effects go on until somebody calls `End`, and `Seconds` is then null.
- **The file of an effect names a sound that is not there.** Copy the sounds too. The command `check` finds what is missing.
