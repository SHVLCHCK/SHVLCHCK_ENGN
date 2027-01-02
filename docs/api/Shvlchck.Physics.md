❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Physics</h1>

</div>

This library moves balls and rigid bodies through a 3D world of surfaces. It supports moving platforms for balls, entry and exit detection, and line queries against surfaces. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/).

| Type | What it does |
| --- | --- |
| [PhysicsWorld](#physicsworld) | Owns the simulation and advances it in steps. |
| [Ball](#ball) | Represents a rolling sphere that can hit surfaces and other balls. |
| [Body](#body) | Represents a rigid object that can move, rotate and take shoves. |
| [BodyShape](#bodyshape) | Describes a body’s mass, turning resistance and collision shapes. |
| [BodyBall](#bodyball) | Defines a sphere attached to a body for collisions. |
| [BodyBar](#bodybar) | Defines a rounded bar attached to a body. |
| [SurfaceBuilder](#surfacebuilder) | Builds triangle geometry for collisions. |
| [Surface](#surface) | Holds reusable triangle geometry. |
| [SurfaceMaterial](#surfacematerial) | Sets friction, rolling resistance and bounce. |
| [MovingSurface](#movingsurface) | Moves a surface along a straight path during a step. |
| [Area](#area) | Detects ball centers entering or leaving an axis-aligned box. |
| [AreaEvent](#areaevent) | Reports a ball’s entry to or exit from an area. |
| [Contact](#contact) | Describes a collision push from the latest step. |
| [LineHit](#linehit) | Describes where a line query found a surface. |

Use one consistent world unit for distance, such as meters. Time is in seconds and spin is in radians per second. Y is up in the usual game setup. A quaternion represents a 3D rotation. Set up the world and the collision geometry before stepping.

## PhysicsWorld

[Source](../../src/Shvlchck.Physics/PhysicsWorld.cs) · [AI guide](../man/AI-Guide.md#physics)

Create one with `new PhysicsWorld { Gravity = ... }`. Mutable simulation objects belong to one world. A built fixed surface can be shared.

| Property | Meaning |
| --- | --- |
| `required Vector3 Gravity { get; set; }` | Acceleration vector in world units per second squared. Nonfinite components throw `ArgumentException`. |
| `float SlowestBounce { get; set; }` | Minimum impact speed for bounce in units per second. Defaults to 1. |
| `float BallBounciness { get; set; }`, `float BodyBounciness { get; set; }` | Bounce share between balls or between bodies, from 0 to 1. Default 0. |
| `float BallFriction { get; set; }`, `float BodyFriction { get; set; }` | Nonnegative friction between balls or between bodies. Default 0. |
| `IReadOnlyList<Ball> Balls { get; }`, `IReadOnlyList<Body> Bodies { get; }` | Objects in insertion order. |
| `IReadOnlyList<AreaEvent> AreaEvents { get; }` | Entries and exits during the last step, in order. Copy results you need beyond the next step. |

The scalar setters reject out-of-range or nonfinite numbers with `ArgumentOutOfRangeException`.

| Method | Meaning |
| --- | --- |
| `void Add(Surface surface)` | Adds a fixed surface used in ball and body collisions. |
| `void Add(MovingSurface surface)` | Adds a moving surface for ball collisions. |
| `void Add(Ball ball)` | Adds a sphere to the ball simulation. |
| `void Add(Body body)` | Adds an object to the rigid body simulation. |
| `void Add(Area area)` | Adds a region that observes balls. |
| `LineHit? LookAlong(Vector3 start, Vector3 direction, float distance)` | Finds the nearest front-facing surface within `distance` units. Includes moving and fixed surfaces. Starts at `start` and normalizes `direction`. Balls and bodies are ignored. Returns null for a miss. Nonfinite start or direction and zero direction throw `ArgumentException`. Nonpositive or nonfinite distance throws `ArgumentOutOfRangeException`. |
| `void Step(float stepSeconds)` | Advances time and refreshes contacts and area events. Pass the same positive duration each step. A nonpositive or nonfinite duration throws `ArgumentOutOfRangeException`. |

All `Add` overloads throw `ArgumentNullException` for null and `ArgumentException` if the object was already added to the same world. The ball and rigid body simulations have separate collision pairs.

*Not compiled.*

```csharp
PhysicsWorld world = new() { Gravity = new Vector3(0f, -20f, 0f) };
world.Add(floor);
world.Add(ball);
world.Step(stepSeconds);
```

## Ball

[Source](../../src/Shvlchck.Physics/Ball.cs) · [AI guide](../man/AI-Guide.md#physics)

Construct `Ball(float radius, float highestSpeed)` and add it to a world. Radius is in world units and the speed limit is in units per second. Both must be positive and finite or construction throws `ArgumentOutOfRangeException`. The ball starts at rest at the origin. Relative mass is proportional to the cube of the radius.

| Member | Meaning |
| --- | --- |
| `float Radius { get; }`, `float HighestSpeed { get; }` | Collision radius and speed limit during simulation. A direct velocity assignment can exceed the limit until the next step. |
| `Vector3 Position { get; }`, `Vector3 PreviousPosition { get; }` | Center now and before the latest step. |
| `Quaternion Rotation { get; }`, `Quaternion PreviousRotation { get; }` | Rotation now and before the latest step. Initially identity. |
| `Vector3 Velocity { get; set; }` | Velocity in world units per second. |
| `Vector3 Spin { get; set; }` | Axis of rotation, with magnitude in radians per second. |
| `Vector3 Push { get; set; }` | Persistent acceleration in world units per second squared. Defaults to zero. |
| `IReadOnlyList<Contact> Contacts { get; }` | Pushes in the latest step, in order. A surface can appear more than once. The list is reused. |
| `void PlaceAt(Vector3 position)` | Teleports the center, clears contacts, velocity and spin, and resets rotation and previous pose. The acceleration in `Push` continues. Supply a point clear of surfaces. |

Nonfinite vectors supplied to the setters or placement throw `ArgumentException`. Setting velocity can exceed the limit until the world steps.

[Ball example in the guide](../man/AI-Guide.md#a-ball-on-a-floor-with-a-slope)

*Not compiled.*

```csharp
Ball ball = new(radius: 0.5f, highestSpeed: 30f);
ball.PlaceAt(new Vector3(0f, 3f, 0f));
world.Add(ball);
```

## Body

[Source](../../src/Shvlchck.Physics/Body.cs) · [AI guide](../man/AI-Guide.md#physics)

Construct `Body(BodyShape shape, float highestSpeed)` at rest and add it to a world. It collides with fixed surfaces using attached spheres and with other bodies using bars, or its spheres if no bars are supplied. Balls, moving surfaces and areas are outside its collision set. Its unrotated local axes are X right, Y up and Z backward.

Null shape or bars throw `ArgumentNullException`. Missing collision spheres or nonfinite offsets throw `ArgumentException`. Nonpositive dimensions, mass, radii or speed limit, negative roughness and springiness outside 0 to 1 throw `ArgumentOutOfRangeException`. These scalar checks also reject nonfinite input.

| Member | Meaning |
| --- | --- |
| `BodyShape Shape { get; }` | Shape supplied at construction. |
| `float HighestSpeed { get; }` | Speed limit during simulation, in world units per second. A direct velocity assignment can exceed it until the next step. It also limits angular speed based on the shape. |
| `Vector3 Position { get; }`, `Vector3 PreviousPosition { get; }` | Center now and before the latest step. |
| `Quaternion Rotation { get; }`, `Quaternion PreviousRotation { get; }` | Rotation now and before the latest step. Starts at identity. |
| `Vector3 Velocity { get; set; }` | World velocity in units per second. Nonfinite values throw `ArgumentException`. |
| `Vector3 Spin { get; set; }` | World rotation axis, with magnitude in radians per second. Nonfinite values throw `ArgumentException`. |
| `IReadOnlyList<Contact> Contacts { get; }` | Reused list of pushes from the latest step. |
| `void PlaceAt(Vector3 position, Quaternion rotation)` | Teleports, clears velocity and spin and resets the previous pose and contacts. Nonfinite position, zero rotation or nonfinite rotation throws `ArgumentException`. Valid rotations are normalized. |
| `Vector3 GetPlace(Vector3 placeInBody)` | Transforms a local point into world coordinates. |
| `Vector3 GetDirection(Vector3 directionInBody)` | Rotates a local vector into world axes, preserving its length. |
| `Vector3 GetVelocityAt(Vector3 place)` | Velocity in world units per second at a world point, including spin. |
| `float GetMassAt(Vector3 place, Vector3 direction)` | Effective mass at a world point for a shove in that direction. A shove through the center feels the full mass. Zero or nonfinite direction throws `ArgumentException`. |
| `void Shove(Vector3 shove, Vector3 place)` | Applies an impulse at a world point and immediately changes velocity and spin. An impulse is mass times speed. Nonfinite arguments throw `ArgumentException`. |

[Body example in the guide](../man/AI-Guide.md#a-body-and-a-look-along-a-line)

*Not compiled.*

```csharp
Body body = new(shape, highestSpeed: 20f);
body.PlaceAt(position, Quaternion.Identity);
world.Add(body);
body.Shove(impulse, body.Position);
```

## BodyShape

[Source](../../src/Shvlchck.Physics/BodyShape.cs) · [AI guide](../man/AI-Guide.md#physics)

Create it with an initializer for the `Body` constructor. Required fields have no defaults. The body checks the fields before use. Keep the supplied geometry collections stable while the body uses them.

| Init-only property | Meaning |
| --- | --- |
| `required float Mass` | Positive finite mass in a consistent mass unit. |
| `required Vector3 Size` | Positive finite dimensions of a box with the same resistance to turning, in world units. Collision geometry comes from the attached spheres and bars. |
| `required IReadOnlyList<BodyBall> Balls` | At least one sphere for fixed surface collisions. |
| `IReadOnlyList<BodyBar> Bars` | Optional bars for body collisions. Defaults to an empty list, which uses spheres instead. |
| `float Roughness` | Nonnegative finite multiplier on fixed-surface friction. Defaults to 1. |
| `float Springiness` | Multiplier on fixed-surface bounciness, from 0 to 1. Defaults to 1. |

*Not compiled.*

```csharp
BodyShape shape = new()
{
    Mass = 15f,
    Size = new Vector3(2f, 1f, 3f),
    Balls = [new BodyBall(Vector3.Zero, 0.5f)]
};
```

## BodyBall

[Source](../../src/Shvlchck.Physics/BodyBall.cs) · [AI guide](../man/AI-Guide.md#physics)

Construct `BodyBall(Vector3 Position, float Radius)` for `BodyShape.Balls`. Its two init-only properties are the sphere’s body-local center and radius, in world units. The body requires finite offsets and positive finite radii. `Deconstruct` returns center then radius.

## BodyBar

[Source](../../src/Shvlchck.Physics/BodyBar.cs) · [AI guide](../man/AI-Guide.md#physics)

Construct `BodyBar(Vector3 Start, Vector3 End, float Radius)` for `BodyShape.Bars`. The init-only properties are two body-local endpoints and a radius in world units. The body requires finite endpoints and a positive finite radius. `Deconstruct` returns the endpoints and radius in order.

## SurfaceBuilder

[Source](../../src/Shvlchck.Physics/SurfaceBuilder.cs) · [AI guide](../man/AI-Guide.md#physics)

Create an empty builder with `SurfaceBuilder()`. Add triangles counterclockwise as seen from their colliding side. Triangles share a seam only when both endpoints match exactly. Reuse the same coordinates at shared corners.

`void AddTriangle(Vector3 first, Vector3 second, Vector3 third, SurfaceMaterial material)` appends a face with its material. Null material throws `ArgumentNullException`. Nonfinite corners or a degenerate or very thin triangle throw `ArgumentException`. Invalid material values throw `ArgumentOutOfRangeException`.

`Surface Build(float kickSpeed = 0f)` returns a surface from the triangles collected so far. Kick speed is a nonnegative finite bumper speed in world units per second. A positive value pushes a striking ball away, and zero uses normal bounce. Invalid kick speed throws `ArgumentOutOfRangeException`. Building leaves the collected triangles in the builder.

*Not compiled.*

```csharp
SurfaceBuilder builder = new();
builder.AddTriangle(new Vector3(-5f, 0f, 0f), new Vector3(0f, 0f, 5f), new Vector3(5f, 0f, 0f), material);
Surface floor = builder.Build();
```

## Surface

[Source](../../src/Shvlchck.Physics/Surface.cs) · [AI guide](../man/AI-Guide.md#physics)

Get it from `SurfaceBuilder.Build`. Add it directly as a fixed surface, or use it as the shape of a moving surface. Fixed surfaces can be reused in different worlds. `float KickSpeed { get; }` is the configured bumper speed in units per second, or 0 for an ordinary surface.

## SurfaceMaterial

[Source](../../src/Shvlchck.Physics/SurfaceMaterial.cs) · [AI guide](../man/AI-Guide.md#physics)

Create a material with an initializer or read it from game data. All three init-only properties are required. The builder checks the material when adding a triangle.

| Property | Meaning |
| --- | --- |
| `float Friction` | Grip coefficient, with 0 for no grip. Data files accept 0 to 10. The builder accepts any finite nonnegative value. |
| `float RollingResistance` | Slows rolling and determines the slope on which a ball can stay put. The file range is 0 to 1. The builder accepts any finite nonnegative value. |
| `float Bounciness` | The share of speed retained when bouncing, from 0 to 1. |

*Not compiled.*

```csharp
SurfaceMaterial material = new() { Friction = 0.6f, RollingResistance = 0.05f, Bounciness = 0.1f };
```

## MovingSurface

[Source](../../src/Shvlchck.Physics/MovingSurface.cs) · [AI guide](../man/AI-Guide.md#physics)

Construct `MovingSurface(Surface shape, Vector3 position)` and add it to one world. The shape uses its original origin as the moving surface’s position. Null shape throws `ArgumentNullException`. Nonfinite position throws `ArgumentException`. It translates without rotating. It can carry balls or wait when its move would trap a ball.

| Member | Meaning |
| --- | --- |
| `Surface Shape { get; }` | The reusable surface geometry. |
| `Vector3 Position { get; }`, `Vector3 PreviousPosition { get; }` | World position now and before the latest step. |
| `Vector3 NextPosition { get; set; }` | Target for the next physics step. Nonfinite values throw `ArgumentException`. After a step it resets to the position reached. |
| `Vector3 Velocity { get; }` | Velocity in the last internal move, in units per second. Zero when it had to wait in that move. |
| `float MovedShare { get; }` | Fraction of the step’s planned moves completed, from 0 to 1. Starts at 0. After a step a value below 1 means the surface waited for a ball. Advance its timetable by the same fraction. |
| `void PlaceAt(Vector3 position)` | Teleports, resets motion and previous position and leaves balls where they are. Nonfinite values throw `ArgumentException`. |

[Platform example in the guide](../man/AI-Guide.md#pushes-a-moving-platform-and-an-area)

*Not compiled.*

```csharp
MovingSurface platform = new(shape, position);
world.Add(platform);
platform.NextPosition = nextPosition;
world.Step(stepSeconds);
```

## Area

[Source](../../src/Shvlchck.Physics/Area.cs) · [AI guide](../man/AI-Guide.md#physics)

Construct `Area(Vector3 corner, Vector3 oppositeCorner)` using two opposite corners in world units, and add it to the world. The axes of the box follow the world axes. The constructor arranges the bounds independently along each axis. Nonfinite corners throw `ArgumentException`. The center of a ball counts as inside even on a boundary.

`IReadOnlyList<Ball> BallsInside { get; }` is the live list of balls inside after the most recent step, in entry order. An actual move can report both entry and exit in one step. A teleport is evaluated at the new position when the world steps.

*Not compiled.*

```csharp
Area goal = new(lowerCorner, upperCorner);
world.Add(goal);
world.Step(stepSeconds);
bool reached = goal.BallsInside.Contains(ball);
```

## AreaEvent

[Source](../../src/Shvlchck.Physics/Area.cs) · [AI guide](../man/AI-Guide.md#physics)

Read it from `PhysicsWorld.AreaEvents`. `AreaEvent(Area Area, Ball Ball, bool IsEntry)` stores the area, ball and entry flag as init-only properties. False means an exit. `Deconstruct` outputs the three values in order.

## Contact

[Source](../../src/Shvlchck.Physics/Contact.cs) · [AI guide](../man/AI-Guide.md#physics)

Get it from `Ball.Contacts` or `Body.Contacts`. The constructor and deconstruction use the following init-only values in this order.

| Property | Meaning |
| --- | --- |
| `Vector3 Position` | World point of contact. |
| `Vector3 Normal` | Unit direction of the push, toward the object that received it. |
| `float Strength` | Speed change in the normal direction, in world units per second. |
| `Surface? Surface` | Geometry that pushed, or null for contact with a ball or body. |
| `MovingSurface? MovingSurface` | Platform carrying that geometry, or null for a fixed surface or object contact. |
| `Ball? OtherBall` | Other ball, or null. |
| `Body? OtherBody = null` | Other body, or null. The constructor defaults it to null. |

*Not compiled.*

```csharp
bool touchedFloor = ball.Contacts.Any(contact => contact.Surface == floor);
```

## LineHit

[Source](../../src/Shvlchck.Physics/LineHit.cs) · [AI guide](../man/AI-Guide.md#physics)

Get a nullable result from `PhysicsWorld.LookAlong`. The constructor and deconstruction use the following init-only values in this order.

| Property | Meaning |
| --- | --- |
| `Vector3 Position` | World point of the hit. |
| `Vector3 Normal` | Outward unit vector of the triangle. |
| `float Distance` | Distance from the query origin, in world units. |
| `SurfaceMaterial Material` | Material of the hit triangle. |
| `Surface Surface` | Geometry hit by the query. |
| `MovingSurface? MovingSurface` | Platform carrying the geometry, or null for fixed geometry. |

*Not compiled.*

```csharp
LineHit? ground = world.LookAlong(position, -Vector3.UnitY, distance: 5f);
```

***

❰ [Back to the API reference](README.md)
