❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Physics</h1>

</div>

The physics moves balls and bodies over surfaces made of triangles, with platforms, bumpers and areas that notice somebody. `Shvlchck.Floating` lets crates, barrels and boats float on water.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Physics` | Balls, bodies, surfaces and what they touch | `Core` |
| `Shvlchck.Floating` | Bodies that float on a lake, a river or the sea, and their splashes | `Core`, `Graphics`, `Physics` |

## Public names

| Name | What it is for |
|---|---|
| `PhysicsWorld` | Holds everything and moves it by one step. `LookAlong` finds the first surface on a line, as a `LineHit` |
| `Ball` | Where a ball is, how it moves, what pushes it and what it touches |
| `Body`, `BodyShape`, `BodyBall`, `BodyBar` | A thing that turns and can be pushed at any place, such as a car, and the balls and bars it touches with |
| `Surface`, `SurfaceBuilder`, `SurfaceMaterial` | Triangles that things touch, with friction, rolling resistance and bounciness. A bumper is a surface with a `KickSpeed` |
| `MovingSurface` | A platform. The game says where it goes |
| `Area`, `AreaEvent` | A box that notices balls and pushes nothing |
| `Contact` | A push in the last step: where, how strong and from what |
| `FloatingBodies`, `FloatShape`, `Splash` | Bodies on water, their shape, and where they fell in |

## Decisions that hold

**How it moves**

- **A step is cut into small moves,** none longer than an eighth of a ball's radius. All balls make their small moves together.
- **A place on a surface pushes a ball only if nothing beside it is nearer.** This one rule covers floors, seams, crests, walls and cliffs.
- **After every move a ball has at most the energy it had before,** plus what gravity and pushes gave it. So nothing speeds up by accident.
- **A slope holds a resting ball** as long as it rises less than the rolling resistance.
- **Bodies touch with balls and bars,** so all rules that keep a ball out of the ground work for them too. `Shove` is a mass times a speed, not a force.

**What it needs**

- **Everything that something rolls across is one `Surface`.** Triangles share whole edges with exactly the same corners, or the seams are felt. They push only from their front.

**Platforms**

- **Lying still on a platform is on purpose not real.** A platform that changes its speed takes a ball along, as far as friction allows. A real ball would roll backward.
- **A platform waits instead of crushing a ball.** `MovedShare` says how much of its way it made, and its timetable waits by the same share.

**The same result everywhere**

- **Numbers have double precision,** in the library's own types `PreciseVector` and `PreciseRotation`. Some methods of .NET give another last digit on another processor.
- **No sine and cosine,** because they come from the operating system. A test keeps it that way. Only the square root is used, which is always rounded exactly.

**Floating**

- **It asks a function for the height of the water** and does not know where the water comes from. The same waves are drawn, as [Light and weather](Light-and-Weather.md) says.
- **A shape is cut into small pieces, and each one is pushed up as far as it is below the water.** So a crate tilts and rights itself.

## What is still weak

- No boxes that tumble, no joints, and platforms cannot turn or tilt.
- A ball never pushes a platform. Bodies ignore balls, platforms and areas, and platforms ignore each other.
- A heap costs a lot and never rests completely. A step with three balls takes about 0.01 milliseconds, and 8 balls in a heap take 0.7.
- Areas stand straight and notice the center of a ball.
- Floating things make no waves, and a boat does not keep water out. 50 crates take 1.2 milliseconds for a step.
- Nobody has compared the results on a Mac.

## Read next

- [The space Physics](../../../games/Spaces/src/Physics/README.md) in the new Common Ground, to see balls on a moving platform, and a block boat on waves
- [Physics](../../man/AI-Guide.md#physics) and [Waves, rivers and things that float](../../man/AI-Guide.md#waves-rivers-and-things-that-float) in the guide
- [The rules for changing the physics](../../../.github/agents/SHVLCHCK-Physics.agent.md)

**History:** steps 13, 14, 19, 47, 49, 89, in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
