❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Cars</h1>

</div>

This library simulates a four-wheeled car with suspension, tires, gears and steering. It applies driver input to a physics body and reports what the wheels and body touch. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/) and [Shvlchck.Physics](../../src/Shvlchck.Physics/).

| Type | What it does |
| --- | --- |
| [Car](#car) | Simulates one car and exposes its physics body. |
| [CarControls](#carcontrols) | Carries the driver’s pedal and steering inputs. |
| [Wheel](#wheel) | Reports one wheel’s ground contact and drawing pose. |
| [StandingPlace](#standingplace) | Specifies a ground point and a rotation for placing a car. |
| [HardestHits](#hardesthits) | Keeps the strongest collision of each kind in a game step. |
| [Hit](#hit) | Describes the strength and direction of a collision. |
| [HitKind](#hitkind) | Groups contacts by what the car hit. |
| [CarSettings](#carsettings) | Holds all the settings for a car. |
| [BalanceSettings](#balancesettings) | Sets how the car tends to return upright and stops turning. |
| [BrakeSettings](#brakesettings) | Sets braking, coasting and air resistance. |
| [CarEngineSettings](#carenginesettings) | Sets the gears, shifting and drive distribution. |
| [ChassisBall](#chassisball) | Places a collision sphere on the chassis. |
| [ChassisBar](#chassisbar) | Joins two chassis points with a rounded collision bar. |
| [ChassisPoint](#chassispoint) | Locates a point relative to the car. |
| [ChassisSettings](#chassissettings) | Describes the car’s mass, size and collision shape. |
| [GearSettings](#gearsettings) | Sets the speed and pull of one gear. |
| [SpringSettings](#springsettings) | Sets the suspension springs. |
| [SteeringSettings](#steeringsettings) | Sets the range and speed of steering. |
| [TireSettings](#tiresettings) | Sets grip, slip and how far the car leans. |
| [WheelSettings](#wheelsettings) | Sets the wheel size and suspension locations. |

Distances are in meters, speeds in meters per second and elapsed times in seconds unless stated otherwise. The settings records use init-only properties. Supply all required properties in an initializer when creating settings in code. The records have no default settings. The constructors that use them check the listed numeric ranges, including both endpoints.

## Car

[Source](../../src/Shvlchck.Cars/Car.cs) · [AI guide](../man/AI-Guide.md#a-car)

Create a car with `Car(CarSettings settings, PhysicsWorld world)`. This adds its body to `world` at the origin. Use a world with gravity and place the car before driving. Wheels find ground on world surfaces. Other cars touch its body. Null arguments throw `ArgumentNullException`. Invalid settings throw `ArgumentException`.

| Property | Meaning |
| --- | --- |
| `Body Body { get; }` | Physics body for position, velocity and contacts. |
| `IReadOnlyList<Wheel> Wheels { get; }` | Front left, front right, rear left and rear right in that order. |
| `Vector3 PreviousPosition { get; }` | Position saved for drawing between game steps. Starts at the origin. |
| `Quaternion PreviousRotation { get; }` | Rotation saved for drawing. A quaternion represents a 3D rotation. Starts at the identity rotation. |
| `Vector3 Forward { get; }` | Unit direction in which the front points. Faces negative Z at identity rotation. |
| `float ForwardSpeed { get; }` | Velocity along the car’s forward direction. Negative means moving backward. |
| `int Gear { get; }` | Forward gear starting at 1, or 0 in reverse. Starts in first gear. |
| `bool IsPulling { get; }` | Whether the transmission currently supplies nonzero pull. It can be true in the air. An upshift briefly cuts the pull. |
| `float Steering { get; }` | Steering position from −1 (left) to 1 (right). Starts at 0. |
| `int WheelsOnGround { get; }` | Count from 0 to 4, updated during `Drive`. |

| Method | Meaning |
| --- | --- |
| `float GetStandingHeight()` | Returns the height of the center of mass above level ground at rest using this car’s springs and the world’s gravity. |
| `void PlaceAt(Vector3 position, Quaternion rotation)` | Teleports the center of mass to `position`. Clears velocity, spin, steering, gear and wheel state and updates the previous pose. Supply a finite position and valid rotation. Invalid pose values can throw `ArgumentException`. |
| `void StandAt(StandingPlace place)` | Positions the car one standing height above `place.Ground`, in the up direction of `place.Rotation`. Applies the same reset and pose checks as `PlaceAt`. |
| `void ContinueFrom(Car other)` | Copies pose, velocity and spin from another car. The new car keeps its settings and resets other driving state. Null `other` throws `ArgumentNullException`. |
| `void BeginStep()` | Saves the current pose. Call once at the start of a game step. |
| `void Drive(in CarControls controls, float stepSeconds)` | Applies the controls, steering and wheel forces. Call before each physics step and pass that step’s duration. Throws `ArgumentException` for controls outside their ranges or a duration outside 0.00001 to 1 second, including `NaN`. |

The guide uses four physics steps per game step for the springs and tires.

*Not compiled.*

```csharp
Car car = new(settings, world);
car.StandAt(new StandingPlace(ground, Quaternion.Identity));
car.BeginStep();
for (int substep = 0; substep < 4; substep++)
{
    car.Drive(new CarControls(1f, 0f, steering), stepSeconds / 4f);
    world.Step(stepSeconds / 4f);
}
```

## CarControls

[Source](../../src/Shvlchck.Cars/CarControls.cs) · [AI guide](../man/AI-Guide.md#a-car)

Create this value for each driver input. `CarControls(float Throttle, float Brake, float Steering)` takes throttle and brake from 0 to 1, and steering from −1 for left to 1 for right. Throttle acts as a brake below −0.5 m/s of forward speed. Pressing brake with zero throttle engages reverse when forward speed is below 0.5 m/s. The parameters are also init-only properties. Default values are all 0. `Drive` checks the ranges. The generated `Deconstruct` returns the three values in constructor order.

*Not compiled.*

```csharp
CarControls controls = new(Throttle: 0.5f, Brake: 0f, Steering: -0.25f);
```

| Member | What it does |
| --- | --- |
| `static CarControls Read(InputState input, string throttle, string brake, string left, string right)` | Reads what the player does with a car, from keys, buttons or a stick. `input` — What the player does. `throttle` — The name of the action in `input.json` that drives forward. `brake` — The same for braking and driving backward. `left` — The same for steering to the left. `right` — The same for steering to the right. `ShvlchckException` — Thrown when there is no action with one of the names. **Returns** What the driver does. `ArgumentNullException` if `input` is null. |

## Wheel

[Source](../../src/Shvlchck.Cars/Wheel.cs) · [AI guide](../man/AI-Guide.md#a-car)

Read the wheels from `Car.Wheels`. The car updates them as it drives.

| Property | Meaning |
| --- | --- |
| `bool IsFront { get; }` | Whether the wheel is one of the two that steer. |
| `bool IsOnGround { get; }` | Whether the wheel found a surface. |
| `SurfaceMaterial? Ground { get; }` | Material of that surface, or `null` in the air. |
| `float Compression { get; }` | How far the suspension spring is compressed, in meters. |
| `float Slip { get; }` | Absolute sideways speed divided by the larger of absolute forward speed and the tire’s slow-speed setting. Zero in the air. |
| `Vector3 PlaceInCar { get; }` | Wheel center in coordinates relative to the car’s center of mass. |
| `Quaternion RotationInCar { get; }` | Wheel rotation relative to the car, including steering and rolling, for drawing. |

*Not compiled.*

```csharp
Wheel frontLeft = car.Wheels[0];
Vector3 wheelCenter = car.Body.GetPlace(frontLeft.PlaceInCar);
```

## StandingPlace

[Source](../../src/Shvlchck.Cars/StandingPlace.cs) · [AI guide](../man/AI-Guide.md#a-car)

Construct `StandingPlace(Vector3 Ground, Quaternion Rotation)` to give `Car.StandAt` the point below the car center and its orientation. Both values become init-only properties. Identity rotation faces negative Z. The generated `Deconstruct` outputs ground and rotation. Supply a valid rotation. The zero-initialized rotation is not usable.

## HardestHits

[Source](../../src/Shvlchck.Cars/HardestHits.cs) · [AI guide](../man/AI-Guide.md#a-car)

Create an empty tracker with `HardestHits()`. Clear it at the start of the game step and add contacts after each physics step. The physics body’s contacts describe the most recent physics step.

| Method | Meaning |
| --- | --- |
| `Hit Get(HitKind kind)` | Returns the largest hit of that kind seen since clearing, or a zero hit. An undefined enum value throws `IndexOutOfRangeException`. |
| `void Clear()` | Resets all stored hits. |
| `void Add(IReadOnlyList<Contact> contacts)` | Sums the push vectors for each kind in that physics step. Replaces the previous hit if the combined push is stronger. Null contacts throw `ArgumentNullException`. |

*Not compiled.*

```csharp
HardestHits hits = new();
hits.Clear();
// Call after each physics step.
hits.Add(car.Body.Contacts);
Hit wall = hits.Get(HitKind.Wall);
```

## Hit

[Source](../../src/Shvlchck.Cars/Hit.cs) · [AI guide](../man/AI-Guide.md#a-car)

Read it from `HardestHits.Get`, or construct `Hit(float Strength, Vector3 Push)`. `Strength` is the magnitude of the combined change of velocity in meters per second. `Push` is its unit direction. Both are init-only properties. When there is no hit, both are zero. The constructor stores the arguments. The generated `Deconstruct` returns strength and direction.

## HitKind

[Source](../../src/Shvlchck.Cars/HitKind.cs) · [AI guide](../man/AI-Guide.md#a-car)

Supply one of these values to `HardestHits.Get`.

| Value | Meaning |
| --- | --- |
| `OtherBody = 0` | The contact has another physics body. |
| `Wall = 1` | A world contact with upward normal component below 0.5. |
| `Ground = 2` | A world contact with upward normal component at least 0.5. |

## CarSettings

[Source](../../src/Shvlchck.Cars/CarSettings.cs) · [AI guide](../man/AI-Guide.md#a-car)

Load a [car file](../../schemas/car.schema.json) or create a settings record. Its eight required properties are init-only.

| Property | Meaning |
| --- | --- |
| `ChassisSettings Chassis` | Mass, size and collision shape. |
| `WheelSettings Wheels` | Wheel size and position. |
| `SpringSettings Springs` | Suspension. |
| `TireSettings Tires` | Tire grip, slip and lean. |
| `CarEngineSettings Engine` | Pull and gears. |
| `BrakeSettings Brakes` | Braking, coasting and drag. |
| `SteeringSettings Steering` | Steering angle and timing. |
| `BalanceSettings Balance` | Upright correction and turning resistance. |

`static CarSettings Load(GameData data, string fileName)` reads the named game-data file and returns checked settings. Null data or file name throws `ArgumentNullException`. Bad or missing data throws `ShvlchckException`. Cross-field mistakes throw it with code `SHV12001`, including empty ball or forward gear lists, unordered forward gear top speeds, sliding slip at or below best slip, and a downshift threshold at or above the upshift threshold. File access errors can propagate from game data.

*Not compiled.*

```csharp
CarSettings settings = CarSettings.Load(data, "car.json");
```

## BalanceSettings

[Source](../../src/Shvlchck.Cars/BalanceSettings.cs) · [AI guide](../man/AI-Guide.md#a-car)

Sets how the car tends to return upright and stops turning. Read it as part of a car file or supply it in an initializer.

| Property | Meaning |
| --- | --- |
| `float MostDegrees` | Above this lean in degrees, the car adds spin to turn upright. A collision can push the car past this angle. Range 10 to 80. |
| `float Leveling` | Strength of the leveling correction with at most one wheel grounded. Zero disables this correction. The separate excessive-lean correction still applies. Range 0 to 20. |
| `float Steadiness` | How strongly the car stops turning by itself on the ground. More makes a slide slower and easier to catch. Range 0 to 20. |

## BrakeSettings

[Source](../../src/Shvlchck.Cars/BrakeSettings.cs) · [AI guide](../man/AI-Guide.md#a-car)

Sets braking, coasting and air resistance. Read it as part of a car file or supply it in an initializer.

| Property | Meaning |
| --- | --- |
| `float Slowing` | How much slower the brakes make the car in one second, in meters per second. The grip of the tires is the limit. Range 0 to 1000. |
| `float FrontShare` | The part of the braking at the front wheels. Too little of it makes the rear slide when the car brakes in a corner. Range 0 to 1. |
| `float Coasting` | Deceleration in meters per second squared when neither pedal is pressed, subject to grip. Below 0.5 m/s of body speed, the car also applies parking braking. Range 0 to 1000. |
| `float AirDrag` | Drag coefficient in inverse meters. Deceleration grows with speed squared and cannot reverse motion in one step. Range 0 to 1. |

## CarEngineSettings

[Source](../../src/Shvlchck.Cars/CarEngineSettings.cs) · [AI guide](../man/AI-Guide.md#a-car)

Sets the gears, shifting and drive distribution. Read it as part of a car file or supply it in an initializer.

| Property | Meaning |
| --- | --- |
| `IReadOnlyList<GearSettings> Gears` | At least one forward gear, with strictly increasing top speeds. |
| `GearSettings Reverse` | The gear for driving backward. |
| `float ShiftUpAt` | The next gear comes at this part of a gear's top speed. Range 0.1 to 1. |
| `float ShiftDownAt` | Share of the lower gear’s top speed for shifting down. Must be below ShiftUpAt. Range 0.05 to 1. |
| `float ShiftSeconds` | Time in seconds with no pull after an upshift. Downshifts do not start this timer. Range 0 to 5. |
| `float FrontShare` | The part of the pull that goes to the front wheels. 0 pulls only at the rear, and 1 only at the front. Range 0 to 1. |

## ChassisBall

[Source](../../src/Shvlchck.Cars/ChassisBall.cs) · [AI guide](../man/AI-Guide.md#a-car)

Places a collision sphere on the chassis. Read it as part of a car file or supply it in an initializer.

| Property | Meaning |
| --- | --- |
| `float Right` | How far it is to the right. Below 0, it is to the left. Range −20 to 20. |
| `float Up` | How far it is up. Below 0, it is down. Range −20 to 20. |
| `float Back` | How far it is to the back. Below 0, it is to the front. Range −20 to 20. |
| `float Radius` | Its radius. Range 0.05 to 10. |

## ChassisBar

[Source](../../src/Shvlchck.Cars/ChassisBar.cs) · [AI guide](../man/AI-Guide.md#a-car)

Joins two chassis points with a rounded collision bar. Read it as part of a car file or supply it in an initializer.

| Property | Meaning |
| --- | --- |
| `ChassisPoint Start` | Where the middle of one end is. |
| `ChassisPoint End` | Where the middle of the other end is. |
| `float Radius` | Radius of the rounded bar, in meters. Range 0.05 to 10. |

## ChassisPoint

[Source](../../src/Shvlchck.Cars/ChassisPoint.cs) · [AI guide](../man/AI-Guide.md#a-car)

Locates a point relative to the car. Read it as part of a car file or supply it in an initializer.

| Property | Meaning |
| --- | --- |
| `float Right` | How far it is to the right. Below 0, it is to the left. Range −20 to 20. |
| `float Up` | How far it is up. Below 0, it is down. Range −20 to 20. |
| `float Back` | How far it is to the back. Below 0, it is to the front. Range −20 to 20. |

## ChassisSettings

[Source](../../src/Shvlchck.Cars/ChassisSettings.cs) · [AI guide](../man/AI-Guide.md#a-car)

Describes the car’s mass, size and collision shape. Read it as part of a car file or supply it in an initializer.

| Property | Meaning |
| --- | --- |
| `float Mass` | The weight of the car in kilograms. The other values are made so that it changes only how cars push each other. Range 1 to 100000. |
| `float Width` | The width of the car's weight. A wider and longer weight is slower to turn. Range 0.1 to 20. |
| `float Height` | The height of the car's weight. Range 0.1 to 20. |
| `float Length` | The length of the car's weight. More makes the car calmer in corners. Range 0.1 to 20. |
| `float Roughness` | How strongly the car rubs along walls and the ground. 0 slides along them freely, and 1 rubs as much as they say. Range 0 to 10. |
| `float Springiness` | How much the car bounces off walls. 0 does not bounce, and 1 bounces as much as they say. Range 0 to 1. |
| `float HighestSpeed` | Limit for body speed in meters per second. Range 1 to 1000. |
| `IReadOnlyList<ChassisBall> Balls` | Collision spheres. Supply at least one. |
| `IReadOnlyList<ChassisBar> Bars` | Rounded collision bars between points. Supply an empty list if none. |

## GearSettings

[Source](../../src/Shvlchck.Cars/GearSettings.cs) · [AI guide](../man/AI-Guide.md#a-car)

Sets the speed and pull of one gear. Read it as part of a car file or supply it in an initializer.

| Property | Meaning |
| --- | --- |
| `float TopSpeed` | The speed in meters per second at which the gear pulls no more. Range 0.5 to 1000. |
| `float Pull` | How much faster the car gets in one second at the low end of the gear, in meters per second. Range 0.1 to 1000. |

## SpringSettings

[Source](../../src/Shvlchck.Cars/SpringSettings.cs) · [AI guide](../man/AI-Guide.md#a-car)

Sets the suspension springs. Read it as part of a car file or supply it in an initializer.

| Property | Meaning |
| --- | --- |
| `float Length` | The length of a spring that carries nothing, from its upper end to the middle of the wheel. Range 0.05 to 5. |
| `float SwingsPerSecond` | How often the car would swing up and down in one second. Less is softer, and more is harder. Range 0.2 to 10. |
| `float Calming` | How quickly the swinging stops. 0 never stops, and with 1 it stops without going past its place. Range 0 to 2. |

## SteeringSettings

[Source](../../src/Shvlchck.Cars/SteeringSettings.cs) · [AI guide](../man/AI-Guide.md#a-car)

Sets the range and speed of steering. Read it as part of a car file or supply it in an initializer.

| Property | Meaning |
| --- | --- |
| `float SlowDegrees` | How many degrees the front wheels turn when the car is slow. Range 1 to 60. |
| `float FastDegrees` | How many degrees the front wheels turn when the car is fast. Range 0.5 to 60. |
| `float FastSpeed` | The speed in meters per second from which the car counts as fast. Below it, the wheels turn further bit by bit. Range 1 to 1000. |
| `float SecondsToSide` | How long the wheels need from straight ahead to the side. It makes steering with keys softer. Range 0 to 5. |
| `float SecondsToMiddle` | How long the wheels need from the side back to straight ahead. Range 0 to 5. |

## TireSettings

[Source](../../src/Shvlchck.Cars/TireSettings.cs) · [AI guide](../man/AI-Guide.md#a-car)

Sets grip, slip and how far the car leans. Read it as part of a car file or supply it in an initializer.

| Property | Meaning |
| --- | --- |
| `float FrontGrip` | How well the front tires hold. More makes the car turn in better. Range 0 to 10. |
| `float RearGrip` | How well the rear tires hold. When it is less than at the front, the rear slides first in a fast corner. Range 0 to 10. |
| `float BestSlip` | The sideways slip at which a tire holds best, as a part of the speed. Less makes the car answer faster, and more makes it softer. Range 0.01 to 1. |
| `float SlidingSlip` | Sideways slip ratio at which sliding grip takes over. Must be above BestSlip. Range 0.02 to 5. |
| `float SlidingGrip` | The part of the grip that is left while a tire slides. More makes a slide easier to catch. Range 0 to 1. |
| `float SlowSpeed` | Speed in meters per second used as the minimum denominator for slip. It also sets a grip floor that decreases from full at rest to zero at this speed. Range 0.1 to 50. |
| `float Lean` | How much the car leans in corners and when it brakes. 0 does not lean, and 1 leans like a real car. Range 0 to 1. |

## WheelSettings

[Source](../../src/Shvlchck.Cars/WheelSettings.cs) · [AI guide](../man/AI-Guide.md#a-car)

Sets the wheel size and suspension locations. Read it as part of a car file or supply it in an initializer.

| Property | Meaning |
| --- | --- |
| `float Radius` | The radius of a wheel. Range 0.05 to 5. |
| `float ToSide` | How far each wheel is to the side. Range 0.1 to 10. |
| `float ToFront` | How far the front wheels are to the front. Range 0.1 to 10. |
| `float ToBack` | How far the rear wheels are to the back. Range 0.1 to 10. |
| `float SpringTop` | How high the upper ends of the springs are. The wheels look down for the ground from there. Range −5 to 5. |

***

❰ [Back to the API reference](README.md)
