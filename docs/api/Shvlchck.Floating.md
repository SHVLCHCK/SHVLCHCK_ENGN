❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Floating</h1>

</div>

Use this library to float rigid bodies in still or moving water. Give it the same surface heights and currents that the game draws. It uses [Core](Shvlchck.Core.md), [Graphics](Shvlchck.Graphics.md) and [Physics](Shvlchck.Physics.md).

| Type | What it does |
| --- | --- |
| [FloatingBodies](#floatingbodies) | Lets bodies of a `PhysicsWorld` float on water. |
| [FloatShape](#floatshape) | Where a body takes up room in the water. |
| [Splash](#splash) | Something that just fell into the water. |

## FloatingBodies

[Source](../../src/Shvlchck.Floating/FloatingBodies.cs) · [AI guide](../man/AI-Guide.md#waves-rivers-and-things-that-float)

Lets bodies of a `PhysicsWorld` float on water. The water lifts them, slows them down, turns them and takes them along. Call `Step(float)` in every step, just before the step of the world. The same steps always give the same result, and nothing here makes garbage. The gravity of the world must point down, against Y.

Use the same step length for the water, the floating bodies and the world. Advance them in that order. Read `Splashes` before the next step.

| Member | Behavior |
| --- | --- |
| `FloatingBodies(PhysicsWorld world, Func<Vector2, WaterPoint?> findWater)` | `world` — The world with the bodies. `findWater` — Gives the water at an X and Z in the world, or null where there is none. `SeaWaves.FindPoint` and `River.FindPoint` work it out. Passing null for `world` or `findWater` throws `ArgumentNullException`. |
| `float Drag { get; set; } = 1.6f` | Gets or sets how strongly the water holds on to what is in it: which part of the difference in speed goes away each second. With more, bodies follow the water at once and hardly bob. Fast bodies are held more strongly. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `IReadOnlyList<Splash> Splashes { get; }` | Gets what fell into the water in the last step, such as to start a ring and an effect there. |
| `void Add(Body body, FloatShape shape, float density)` | Lets a body float. It must be in the world too. `body` — The body. `shape` — Where it takes up room in the water. `density` — How heavy it is compared with the same room full of water. With 0.5, half of it is below the water, and with more than 1 it sinks. Wood has about 0.6 and a ball full of air 0.1. `ArgumentOutOfRangeException` — Thrown when the density is not an ordinary number above 0. `ArgumentException` — Thrown when the body floats already. Passing null for `body` or `shape` throws `ArgumentNullException`. |
| `bool Remove(Body body)` | Lets a body no longer float. Nothing happens when it did not. `body` — The body. Returns whether it floated. Passing null for `body` throws `ArgumentNullException`. |
| `float GetShareInWater(Body body)` | Gets which part of a body was below the water in the last step, from 0 to 1. For a body that does not float, it is 0. `body` — The body. Passing null for `body` throws `ArgumentNullException`. |
| `void Step(float stepSeconds)` | Lets the water act on all bodies. Call it once in every step, before `PhysicsWorld.Step`. `stepSeconds` — The length of the step, the same as for the world. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |

Example from the AI guide

*Not compiled.*

```csharp
floating = new FloatingBodies(world, sea.FindPoint);
floating.Add(crate, FloatShape.CreateBox(new Vector3(CrateSize)), density: 0.5f);
```

## FloatShape

[Source](../../src/Shvlchck.Floating/FloatShape.cs) · [AI guide](../man/AI-Guide.md#waves-rivers-and-things-that-float)

Where a body takes up room in the water. It consists of balls and boxes, which can differ a little from what the body hits with. What is far from the middle turns a body with the waves. A shape whose middle is above the middle of the body keeps it upright, as the heavy keel of a boat does.

Use a factory below. For a composite shape, pass its parts to `Combine`.

| Member | Behavior |
| --- | --- |
| `float Volume { get; }` | Gets how much room it takes, in cubes with sides of one unit. |
| `static FloatShape CreateBall(float radius, Vector3 place = default)` | Makes a ball. `radius` — The distance from its middle to its surface. `place` — Where its middle is, seen from the middle of the body. Returns the shape. `ArgumentException` — Thrown when one of the numbers is not possible. |
| `static FloatShape CreateBox(Vector3 size, Vector3 place = default)` | Makes a box. It is cut into pieces, so that a wave can lift one side of it. `size` — Its width (X), height (Y) and depth (Z). `place` — Where its middle is, seen from the middle of the body. Returns the shape. `ArgumentException` — Thrown when one of the numbers is not possible. |
| `static FloatShape CreateBar(float length, float radius, Vector3 place = default)` | Makes a round bar that lies along X, such as a log. `length` — How long it is. `radius` — The distance from its middle line to its side. `place` — Where its middle is, seen from the middle of the body. Returns the shape. `ArgumentException` — Thrown when one of the numbers is not possible. |
| `static FloatShape Combine(params ReadOnlySpan<FloatShape> shapes)` | Puts several shapes together, such as the two hulls of a raft. `shapes` — The shapes. Where they overlap, the room counts twice. Returns one shape. `ArgumentException` — Thrown when there are none. |

Example from the AI guide

*Not compiled.*

```csharp
floating.Add(crate, FloatShape.CreateBox(new Vector3(CrateSize)), density: 0.5f);
```

## Splash

[Source](../../src/Shvlchck.Floating/FloatingBodies.cs) · [AI guide](../man/AI-Guide.md#waves-rivers-and-things-that-float)

Something that just fell into the water. `Body` — What it was. `Place` — Where it touched the surface. `Speed` — How fast it came down on the water, in units each second.

Construct with `Splash(Body Body, Vector3 Place, float Speed)`. The arguments are init-only properties and deconstruct in that order.

***

❰ [Back to the API reference](README.md)
