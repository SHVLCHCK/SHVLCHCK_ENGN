# Physics

## What it does

**Balls and platforms:** you push the blue ball and bring all three balls over a gap into the yellow field. A platform carries them across, a slope slows them down, and the red block pushes them away. A ball that falls comes back to its place.

![The blue ball on a platform between two pieces of ground](../../docs/man/img/balls-and-platforms.png)

**Floating:** a blue block boat on the waves of a sea. The crates around it have different weights, so they float higher or deeper. One key drops a crate into the water in front of the boat.

![A blue block boat between yellow, brown and red crates on the sea](../../docs/man/img/floating.png)

**Turning obstacles** are not built yet.

## Which files to change

Change the data first. Most ideas need nothing else.

| To change | Data | Code | Engine |
|---|---|---|---|
| **Balls and platforms:** the ground, the walls, the balls, the platform and how everything feels | [placeholder_balls.json](../data/physics/balls-and-platforms/placeholder_balls.json) | [BallsSpace.cs](BallsAndPlatforms/BallsSpace.cs) | [Shvlchck.Physics](../../../../src/Shvlchck.Physics) |
| **Floating:** the crates, the camera and how far you can go | [placeholder_floating.json](../data/physics/floating/placeholder_floating.json) | [FloatingSpace.cs](Floating/FloatingSpace.cs) | [Shvlchck.Floating](../../../../src/Shvlchck.Floating) |
| **Floating:** the boat, its size, weight, motor and rudder | The same, at `boat` | [Boat.cs](Floating/Boat.cs) | The same |
| **Floating:** how high and long the waves are, and the color of the sea | [placeholder_sea.json](../data/physics/floating/placeholder_sea.json), which SFXEDTR can open | The same | [Shvlchck.Effects](../../../../src/Shvlchck.Effects) |
| The sky, the haze and the sun | [placeholder_worlds.json](../data/placeholder_worlds.json) | [WorldPainter.cs](../../../../src/Shvlchck.Placeholders/WorldPainter.cs) | [Shvlchck.Graphics](../../../../src/Shvlchck.Graphics) |

**From blocks to pictures:** in the guide, [Physics](../../../../docs/man/AI-Guide.md#physics) and [Waves, rivers and things that float](../../../../docs/man/AI-Guide.md#waves-rivers-and-things-that-float) have more about the rules, [Metal, glass, wood and ground](../../../../docs/man/AI-Guide.md#metal-glass-wood-and-ground) gives balls, boats and crates a material, and [Play an effect from the library](../../../../docs/man/AI-Guide.md#play-an-effect-from-the-library) adds foam and splashes.

## What usually goes wrong

- **A ball jumps where two pieces of ground meet.** Everything that it rolls across has to be one surface whose triangles share whole edges, as `GroundPiece` in `BallsFile.cs` makes them.
- **Balls slide off the platform.** It has to start and stop gently, as `FindPlace` in the same file does.
- **The platform gets out of time.** It waits when it would crush a ball. Let its timetable go on only by `MovedShare`.
- **Things lie on the water, or sink.** What counts is their density: 1 is as heavy as water. Call the steps in this order: the water, then what floats, then the physics.
- **The boat turns over.** It is too high for its width, or its motor pushes too far below its middle.
