❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Particles</h1>

</div>

Store, move and draw small sprites such as dust and sparks. Use a cloud for individual particles and a maker for configured bursts or streams. It uses [Shvlchck.Core](Shvlchck.Core.md) and [Shvlchck.Graphics](Shvlchck.Graphics.md).

| Type | What it does |
| --- | --- |
| [ParticleCloud](#particlecloud) | Moves and draws many little pictures, such as dust, earth and sparks. |
| [ParticleMaker](#particlemaker) | Fills a cloud with what a data file describes. |
| [Particle](#particle) | One little picture that flies for a moment. |
| [ParticleHabits](#particlehabits) | What a `Particle` does besides flying and falling: bounce, circle, follow the wind or burst. |
| [ParticleLook](#particlelook) | What particles look like and how they move, for data files. |
| [ParticleBurst](#particleburst) | Particles that begin all at once, for data files, such as the dust of a jump. |
| [ParticleStream](#particlestream) | Particles that begin one after the other for as long as something goes on, for data files, such as smoke. |
| [ParticleFade](#particlefade) | How a particle becomes see-through while it gets older. |
| [ParticleView](#particleview) | From where a game shows its particles. |

## ParticleCloud

[Source](../../src/Shvlchck.Particles/ParticleCloud.cs) · [AI guide](../man/AI-Guide.md#particles-and-shaking)

Moves and draws many little pictures, such as dust, earth and sparks. It has a fixed number of places and makes no garbage. It uses no random numbers, so it is the same for the same particles. Fill it with a `ParticleMaker` from descriptions in a data file, or add each particle by itself. It is only for the eye: nothing in the rules of a game may depend on it.

Create one with a nonnegative capacity and a particle view. A zero-capacity cloud is immediately full. Treat `Particles` as a view of current storage and read it before the cloud changes again. `CreateSprite` throws `IndexOutOfRangeException` if the index is outside 0 through `Count - 1`. `Add` validates before testing capacity.

| Member | Behavior |
| --- | --- |
| `ParticleCloud(int mostAtOnce, ParticleView view)` | Makes an empty cloud. `mostAtOnce` — The most particles at once. When there are that many, no new ones appear. `view` — From where they are seen. `ArgumentOutOfRangeException` — Thrown when the number is below 0. |
| `ParticleView View { get; }` | Gets from where the particles are seen. |
| `int Count { get; }` | Gets how many there are now. |
| `bool IsFull { get; }` | Gets whether there is no place for another one. |
| `ReadOnlySpan<Particle> Particles { get; }` | Gets all that there are now. The oldest are first. |
| `void UseWind(Vector3 direction, float strength)` | Lets a wind blow from now on. It takes only those with a `ParticleHabits.WindShare`. `direction` — Where it blows to. Its length makes no difference. `strength` — How fast it blows, in units each second. 0 ends it. `ArgumentException` — Thrown when the direction is zero or nonfinite. `ArgumentOutOfRangeException` — Thrown when strength is negative or nonfinite. |
| `static Vector3 GetPlace(Vector2 ground, float height = 0f)` | Gives the place for a particle in `ParticleView.FromAbove`. `ground` — The place on the ground, in the units of the world, with Y pointing up the picture. `height` — How high above the ground it is. Returns the place. |
| `static Vector2 GetGround(Vector3 place)` | Gives the place on the ground below a place in `ParticleView.FromAbove`. It decides what a particle is in front of. `place` — The place, such as `Particle.Position`. Returns the place on the ground, with Y pointing up the picture. |
| `void Add(in Particle particle)` | Lets a particle fly. A full cloud does not take it. `particle` — The particle, checked also when the cloud is full. `ArgumentException` — Thrown when one of its numbers is not possible. |
| `void Clear()` | Removes all at once, for example because the player is suddenly somewhere else. |
| `void Step(float stepSeconds)` | Moves all of them on, and removes those whose time is over. Call it once in every step in which the game goes on. When some of them burst, call `ParticleMaker.Step` instead. `stepSeconds` — The length of the step. `ArgumentOutOfRangeException` — Thrown when the length is below 0 or not a number. |
| `void Draw(Frame frame, SpriteSheet sheet, float blend, int layer = 0)` | Draws all of them on one layer. `frame` — The picture. It already uses the camera. `sheet` — The picture file, such as one white pixel. `blend` — How far the drawn moment is between the last two steps, or 1 while everything stands still. `layer` — The layer. |
| `Sprite CreateSprite(int index, SpriteSheet sheet, float blend)` | Gives the sprite of one particle, for a game that draws each by itself, such as between the people that stand in front of it and behind it. `index` — Which one of `Particles`. `sheet` — The picture file. `blend` — How far the drawn moment is between the last two steps, or 1 while everything stands still. Returns the sprite. |
| `void UseWind(Wind newWind)` | Lets the wind of the world blow from now on, with its gusts. Each particle gets the wind of its own place. It takes only those with a `ParticleHabits.WindShare`. `newWind` — The wind. The game calls its `Wind.Step`, once in each step and before the cloud's. Passing null for `newWind` throws `ArgumentNullException`. |

*Not compiled.*

```csharp
cloud.Draw(frame, sheet, frame.Blend, layer: 1);
```

## ParticleMaker

[Source](../../src/Shvlchck.Particles/ParticleMaker.cs) · [AI guide](../man/AI-Guide.md#particles-and-shaking)

Fills a cloud with what a data file describes. It has random numbers of its own, so that those of the game are the same with and without particles.

Construct it with the cloud it will fill. Null cloud, look, burst and stream arguments throw `ArgumentNullException` when required. Use finite nonnegative seconds and share for streams, with share above 1 allowed. Invalid seconds or share throw `ArgumentOutOfRangeException`. Use a finite nonnegative rate small enough that the number expected per step fits in an `int`.

| Member | Behavior |
| --- | --- |
| `ParticleMaker(ParticleCloud cloud, int seed = 1)` | Gets ready to fill a cloud. `cloud` — The cloud. `seed` — What the random numbers follow from. The same calls give the same particles. |
| `ParticleCloud Cloud { get; }` | Gets the cloud that it fills. |
| `void Step(float stepSeconds)` | Moves the cloud on, and lets those burst whose moment came. Call it instead of `ParticleCloud.Step`, once in every step in which the game goes on. `stepSeconds` — The length of the step. |
| `void AddBurst(ParticleBurst burst, Vector3 place, Vector3 push = default, ParticleHabits habits = default)` | Lets a whole burst begin. `burst` — What it looks like. `place` — Where it begins. In `ParticleView.FromAbove`, `ParticleCloud.GetPlace` makes it. `push` — A speed that all of them get in addition, such as to throw them somewhere. `habits` — What else they do, such as bounce. |
| `void AddStream( ParticleStream stream, Vector3 place, float seconds, float share = 1f, Vector3 push = default, ParticleHabits habits = default)` | Lets a stream go on for one step. Call it in every step in which it flows. `stream` — What it looks like. `place` — Where it begins now. `seconds` — The length of the step. `share` — How much of the stream there is, from 0 for none to 1. More than 1 makes it denser. `push` — A speed that all of them get in addition. `habits` — What else they do, such as follow the wind. |
| `int CountNew(ParticleStream stream, float seconds, float share = 1f)` | Decides how many particles of a stream begin in one step, for a game that gives each a place of its own with `Add`. Over time there are as many as the stream says. `stream` — The stream. `seconds` — The length of the step. `share` — How much of the stream there is: 0 for none, 1 for all of it, and more for more than it says. Returns how many begin. `ArgumentOutOfRangeException` — Thrown when the time or the share is below 0 or not a number. |
| `void Add(ParticleLook look, Vector3 place, Vector3 push = default, ParticleHabits habits = default)` | Lets a single particle begin. `look` — What it looks like. `place` — Where it begins. `push` — A speed that it gets in addition. `habits` — What else it does, such as burst. |

*Not compiled.*

```csharp
maker.AddBurst(sparks, place);
```

## Particle

[Source](../../src/Shvlchck.Particles/Particle.cs) · [AI guide](../man/AI-Guide.md#particles-and-shaking)

One little picture that flies for a moment. Give it to `ParticleCloud.Add`. Lengths are in units of the world. Y is up in every `ParticleView`.

Construct it with a positive, finite lifetime in seconds. `ParticleCloud.Add` checks the motion, timing, sizes and habits. Invalid ranges throw `ArgumentOutOfRangeException`. Nonfinite positions and other unconstrained motion numbers throw `ArgumentException`.

Construct with `Particle(float Seconds)`. The arguments are also init-only properties. `Deconstruct` returns them in the same order.

- `Seconds` — How long it is there, above 0.

| Member | Behavior |
| --- | --- |
| `Vector3 Position { get; init; }` | Gets where its middle is. |
| `Vector3 PreviousPosition { get; }` | Gets where it was one step ago, so that it can be drawn in between. |
| `Vector3 Velocity { get; init; }` | Gets how fast it moves, in units each second. Everything below changes it over time. |
| `Vector3 Drift { get; init; }` | Gets a movement that is added all the time and never gets slower, such as wind or the rising of warm smoke. |
| `float Gravity { get; init; }` | Gets how much faster it falls each second, in units each second. |
| `float Slowing { get; init; }` | Gets which part of its speed it loses each second, such as 2 for smoke that soon stands still. |
| `float Bend { get; init; }` | Gets how far its way along the ground bends each second, in radians, such as for a firefly. |
| `float? Ground { get; init; }` | Gets the height at which it stops and stays, or null when nothing stops it. |
| `ParticleHabits Habits { get; init; }` | Gets what else it does, such as bounce or follow the wind. |
| `float Size { get; init; } = 1f` | Gets how wide and high it is at first. |
| `float? EndSize { get; init; }` | Gets how wide and high it is at the end, or null when it keeps its size. |
| `Color Color { get; init; } = Color.White` | Gets its color at first. The picture is multiplied by it, and an alpha below 1 makes it see-through. |
| `Color? EndColor { get; init; }` | Gets its color at the end, or null when it keeps its color. |
| `ParticleFade Fade { get; init; }` | Gets how it fades. |
| `float AppearShare { get; init; }` | Gets the part of its time in which it appears slowly, from 0 to 1. With 0 it is there at once. |
| `Glow Glow { get; init; }` | Gets how it shines in a dark world. The light becomes less while it fades. |
| `float Turn { get; init; }` | Gets how far it is turned at first, in radians. |
| `float TurnSpeed { get; init; }` | Gets how fast it turns, in radians each second. |
| `PixelRegion? Region { get; init; }` | Gets its part of the picture file, or null for the whole picture. |
| `float Age { get; }` | Gets for how long it has been there, in seconds. |
| `float Share { get; }` | Gets how much of its time is over, from 0 to 1. |

*Not compiled.*

```csharp
cloud.Add(new Particle(0.4f) { Velocity = Vector3.UnitY });
```

## ParticleHabits

[Source](../../src/Shvlchck.Particles/ParticleHabits.cs) · [AI guide](../man/AI-Guide.md#particles-and-shaking)

What a `Particle` does besides flying and falling: bounce, circle, follow the wind or burst. Each can be left out.

Pass it to a maker or assign it to `Particle.Habits`. Bounce is from 0 to 1. Motion values must be finite, and any burst delay must be finite and nonnegative. The cloud checks these values when adding a particle.

Construct with `new ParticleHabits()`.

| Member | Behavior |
| --- | --- |
| `float Bounce { get; init; }` | Gets how much of its speed it keeps when it hits `Particle.Ground`, from 0 for staying there to 1. |
| `Vector3 Center { get; init; }` | Gets the point that `Circling` and `Pull` are about. |
| `Vector3 Circling { get; init; }` | Gets the axis around which it circles. Its length is how fast, in radians each second. |
| `float Pull { get; init; }` | Gets how much faster it flies toward the center each second, in units each second. Below 0, it is pushed away. |
| `float WindShare { get; init; }` | Scales the cloud wind. Use 0 for no wind and 1 for full wind. The cloud accepts any finite multiplier. A negative value reverses the wind. |
| `ParticleBurst? Burst { get; init; }` | Gets what it bursts into, or null. `ParticleMaker.Step` does it. |
| `float? BurstAfter { get; init; }` | Gets after how many seconds it bursts, or null for when its time is over. |
| `float CircleWidening { get; init; }` | Gets how fast its circle gets wider while it circles, in units each second. Below 0, it gets narrower and ends at the axis. |

*Not compiled.*

```csharp
ParticleHabits burstsAtTheTop = new() { Burst = stars, WindShare = 0.5f };
```

## ParticleLook

[Source](../../src/Shvlchck.Particles/ParticleLook.cs) · [AI guide](../man/AI-Guide.md#particles-and-shaking)

What particles look like and how they move, for data files. Lengths are in units of the world. `ParticleBurst` and `ParticleStream` say how many there are.

Set its required properties on a `ParticleBurst` or `ParticleStream`. File ranges describe validated data. Code-created values run through the checks used by each maker operation.

| Member | Behavior |
| --- | --- |
| `required Color Color { get; init; }` | Gets the color. |
| `Color? OtherColor { get; init; }` | Gets the color of about every second one, or null. |
| `Color? EndColor { get; init; }` | Gets the color to which all of them change, or null. |
| `PicturePart? Part { get; init; }` | Gets the part of the picture file, or null for the whole file. |
| `required float Size { get; init; }` | Gets how wide and high each one is at first. File limits: minimum 0, maximum 1000. |
| `float? EndSize { get; init; }` | Gets how wide and high each one is at the end, or null. File limits: minimum 0, maximum 1000. |
| `required float Seconds { get; init; }` | Gets the longest that one is there, in seconds. File limits: minimum 0.05, maximum 60. |
| `required float Spread { get; init; }` | Gets how far from the place they begin. File limits: minimum 0, maximum 1000. |
| `required float Speed { get; init; }` | Gets the fastest that they fly apart along the ground. File limits: minimum 0, maximum 1000. |
| `required float UpwardSpeed { get; init; }` | Gets the fastest that they fly up. File limits: minimum 0, maximum 1000. |
| `required float Gravity { get; init; }` | Gets how much faster they fall each second. File limits: minimum 0, maximum 1000. |
| `float? LeastShare { get; init; }` | Gets the part of the full time and speeds that the shortest and slowest ones have, or null for 0.4. File limits: minimum 0.05, maximum 1. |
| `float? Slowing { get; init; }` | Gets the slowing rate per second, or null for none. Each step uses the multiplier `max(1 - Slowing * stepSeconds, 0)` before gravity. File limits: minimum 0, maximum 100. |
| `float? Rising { get; init; }` | Gets how fast all of them rise all the time, or null when they do not. File limits: minimum -1000, maximum 1000. |
| `float? BendDegrees { get; init; }` | Gets how far their way bends to one side or the other each second at most, in degrees, or null for straight ways. File limits: minimum 0, maximum 3600. |
| `float? TurnDegrees { get; init; }` | Gets how far they turn each second at most, in degrees, or null when they stand straight. File limits: minimum 0, maximum 3600. |
| `ParticleFade? Fade { get; init; }` | Gets how they fade, or null when they do not. |
| `float? AppearShare { get; init; }` | Gets the part of their time in which they appear slowly, or null when they are there at once. File limits: minimum 0, maximum 1. |
| `float? Shine { get; init; }` | Gets how much of their brightness they keep in the dark, or null for none. File limits: minimum 0, maximum 1. |
| `float? Halo { get; init; }` | Gets how strong the soft light around each one is, or null for none. File limits: minimum 0, maximum 1. |

## ParticleBurst

[Source](../../src/Shvlchck.Particles/ParticleLook.cs) · [AI guide](../man/AI-Guide.md#particles-and-shaking)

Particles that begin all at once, for data files, such as the dust of a jump.

It also has the members of [ParticleLook](#particlelook).

Use a `new ParticleBurst { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `required int Count { get; init; }` | Gets how many there are. File limits: minimum 0, maximum 1000. |

*Not compiled.*

```csharp
ParticleBurst sparks = new()
{
    Count = 12, Color = Color.White, Size = 0.1f, Seconds = 0.4f,
    Spread = 0.05f, Speed = 2f, UpwardSpeed = 1f, Gravity = 3f, Fade = ParticleFade.Late,
};
```

## ParticleStream

[Source](../../src/Shvlchck.Particles/ParticleLook.cs) · [AI guide](../man/AI-Guide.md#particles-and-shaking)

Particles that begin one after the other for as long as something goes on, for data files, such as smoke.

It also has the members of [ParticleLook](#particlelook).

Use a `new ParticleStream { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `required float PerSecond { get; init; }` | Gets how many begin in one second. File limits: minimum 0, maximum 10000. |

*Not compiled.*

```csharp
maker.AddStream(stream, place, time.StepSeconds);
```

## ParticleFade

[Source](../../src/Shvlchck.Particles/ParticleFade.cs) · [AI guide](../man/AI-Guide.md#particles-and-shaking)

How a particle becomes see-through while it gets older.

| Member | Behavior |
| --- | --- |
| `None` | It stays as it is, and is gone at the end of its time. |
| `Even` | It fades by the same amount all the time. |
| `Late` | It stays solid for long, and fades mostly at the end, such as a clod of earth. |
| `Early` | It fades mostly at the beginning, such as smoke. |

## ParticleView

[Source](../../src/Shvlchck.Particles/ParticleView.cs) · [AI guide](../man/AI-Guide.md#particles-and-shaking)

From where a game shows its particles. Everywhere, Y is up for a particle: that is where it rises, and from where it falls.

| Member | Behavior |
| --- | --- |
| `Flat` | A flat world seen from the side. X points right and Y up. |
| `FromAbove` | A flat world whose ground is seen from above at a slant. X is the place to the right, Z the place up the picture on the ground, and Y the height above it. A particle is drawn at X and at Z + Y. `ParticleCloud.GetPlace` makes such a place. |
| `Space` | A world with depth and a perspective camera. The particles always face the camera. |
