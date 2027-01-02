❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.ChaseCameras</h1>

</div>

This library follows a moving object from behind and limits how far the camera moves into surfaces. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/), [Shvlchck.Graphics](../../src/Shvlchck.Graphics/) and [Shvlchck.Physics](../../src/Shvlchck.Physics/).

| Type | What it does |
| --- | --- |
| [ChaseCamera](#chasecamera) | Positions and turns a camera behind a moving target. |
| [ChaseCameraSettings](#chasecamerasettings) | Sets distance, view angle and how quickly the camera follows. |

## ChaseCamera

[Source](../../src/Shvlchck.ChaseCameras/ChaseCamera.cs) · [AI guide](../man/AI-Guide.md#a-camera-behind-the-car)

Construct `ChaseCamera(ChaseCameraSettings settings, Vector3 place, Vector3 heading)` at the starting position of the object being followed. `heading` is its forward vector. The camera uses the horizontal part. If this is too short to use (length at most 0.001), it initially faces negative Z. Null settings throw `ArgumentNullException` and values outside the settings ranges throw `ArgumentException`.

| Property | Meaning |
| --- | --- |
| `Vector3 Target { get; }` | Current world point at the center of the picture. |
| `Vector3 Position { get; }` | Current camera position in world meters. |
| `Vector3 Heading { get; }` | Unit horizontal direction of the view. |
| `Vector3 RightOnScreen { get; }` | Unit horizontal vector pointing toward screen right. |

| Method | Meaning |
| --- | --- |
| `void ChangeView(ChaseCameraSettings newSettings, Vector3 place)` | Installs new settings and snaps the view around `place` using the current heading. Null settings throw `ArgumentNullException`. Invalid settings throw `ArgumentException`. |
| `void JumpTo(Vector3 place, Vector3 heading)` | Snaps the view and resets interpolation. Use after teleporting the target. A short horizontal heading uses negative Z. |
| `void Follow(Vector3 place, Vector3 heading, Vector3 velocity, PhysicsWorld world, float stepSeconds)` | Update once per game step. `place` and `heading` describe the object, and `velocity` is in meters per second. The camera looks along motion only when speed exceeds 5 m/s and its horizontal direction points partly forward. The physics world supplies surfaces for a ray test from the object toward the camera. On a hit, the camera moves within the obstruction distance minus 0.5 meters, with a minimum distance of 0.5 meters from the object. A closer wall can still block the view. Null world throws `ArgumentNullException`. Time outside 0.00001 to 1 second, including `NaN`, throws `ArgumentException`. |
| `Camera GetCamera(float blend)` | Gets the perspective camera for drawing. Use `Frame.Blend`, where 0 is the previous step and 1 is the current step. The method reuses and updates the same camera, so use its result for the current draw. |

*Not compiled.*

```csharp
ChaseCamera chase = new(settings, position, heading);
// During Update.
chase.Follow(position, heading, velocity, world, stepSeconds);
// During Draw.
frame.UseCamera(chase.GetCamera(frame.Blend));
```

## ChaseCameraSettings

[Source](../../src/Shvlchck.ChaseCameras/ChaseCameraSettings.cs) · [AI guide](../man/AI-Guide.md#a-camera-behind-the-car)

Read this record from game data or initialize all eight required properties. The properties are init-only and have no defaults. Distances are in meters. The camera checks the inclusive ranges.

| Property | Meaning |
| --- | --- |
| `float Distance` | How far the camera is behind. Range 0.5 to 1000. |
| `float DistancePerSpeed` | Extra distance in meters per meter per second of speed. Range 0 to 10. |
| `float Height` | How far the camera is above the place that it looks at. Range 0 to 1000. |
| `float LookAbove` | How far above the middle of the car the camera looks. Range −100 to 100. |
| `float DegreesOfView` | The angle between the bottom and the top of the picture. More makes the speed look higher. Range 10 to 120. |
| `float SecondsToTurn` | Turn and distance response time in seconds. Zero applies the requested change immediately. Range 0 to 10. |
| `float SecondsToRise` | Height response time in seconds. Zero applies the requested height immediately. Range 0 to 10. |
| `float LookAlongWay` | 0 looks where the car points, and 1 looks where it really goes in a slide. Range 0 to 1. |

***

❰ [Back to the API reference](README.md)
