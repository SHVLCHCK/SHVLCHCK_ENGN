// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.Roadworks.Driving;

/// <summary>Everything that changes how a car drives. One unit is one meter.</summary>
internal sealed record CarSettings
{
    [DataValue("The weight, the size and the touching parts of the car.")]
    public required ChassisSettings Chassis { get; init; }

    [DataValue("Where the wheels are.")]
    public required WheelSettings Wheels { get; init; }

    [DataValue("The springs between the wheels and the car.")]
    public required SpringSettings Springs { get; init; }

    [DataValue("How the tires hold on to the ground.")]
    public required TireSettings Tires { get; init; }

    [DataValue("What makes the car faster.")]
    public required EngineSettings Engine { get; init; }

    [DataValue("What makes the car slower.")]
    public required BrakeSettings Brakes { get; init; }

    [DataValue("How far and how fast the front wheels turn.")]
    public required SteeringSettings Steering { get; init; }

    [DataValue("What keeps the car on its wheels.")]
    public required BalanceSettings Balance { get; init; }
}

/// <summary>The part of the car that the wheels carry.</summary>
internal sealed record ChassisSettings
{
    [DataValue("The weight of the car in kilograms. The other values are made so that it changes only how cars push each other.", Minimum = 1, Maximum = 100000)]
    public required float Mass { get; init; }

    [DataValue("The width of the car's weight. A wider and longer weight is slower to turn.", Minimum = 0.1, Maximum = 20)]
    public required float Width { get; init; }

    [DataValue("The height of the car's weight.", Minimum = 0.1, Maximum = 20)]
    public required float Height { get; init; }

    [DataValue("The length of the car's weight. More makes the car calmer in corners.", Minimum = 0.1, Maximum = 20)]
    public required float Length { get; init; }

    [DataValue("How strongly the car rubs along walls and the ground. 0 slides along them freely, and 1 rubs as much as they say.", Minimum = 0, Maximum = 10)]
    public required float Roughness { get; init; }

    [DataValue("How much the car bounces off walls. 0 does not bounce, and 1 bounces as much as they say.", Minimum = 0, Maximum = 1)]
    public required float Springiness { get; init; }

    [DataValue("The car never gets faster than this, in meters per second, whatever happens.", Minimum = 1, Maximum = 1000)]
    public required float HighestSpeed { get; init; }

    [DataValue("The balls that touch walls and the ground. A thing that is thinner than the space between two of them can get in there.")]
    public required IReadOnlyList<ChassisBall> Balls { get; init; }

    [DataValue(
        "The bars that touch other cars. A bar is a ball that was pulled along a line, so two cars slide along each other without "
            + "catching. Without any, cars touch each other with their balls.")]
    public required IReadOnlyList<ChassisBar> Bars { get; init; }
}

/// <summary>A ball of the car, measured from the middle of its weight.</summary>
internal sealed record ChassisBall
{
    [DataValue("How far it is to the right. Below 0, it is to the left.", Minimum = -20, Maximum = 20)]
    public required float Right { get; init; }

    [DataValue("How far it is up. Below 0, it is down.", Minimum = -20, Maximum = 20)]
    public required float Up { get; init; }

    [DataValue("How far it is to the back. Below 0, it is to the front.", Minimum = -20, Maximum = 20)]
    public required float Back { get; init; }

    [DataValue("Its radius.", Minimum = 0.05, Maximum = 10)]
    public required float Radius { get; init; }
}

/// <summary>A rounded bar of the car.</summary>
internal sealed record ChassisBar
{
    [DataValue("Where the middle of one end is.")]
    public required ChassisPoint Start { get; init; }

    [DataValue("Where the middle of the other end is.")]
    public required ChassisPoint End { get; init; }

    [DataValue("Its radius.", Minimum = 0.05, Maximum = 10)]
    public required float Radius { get; init; }
}

/// <summary>A point of the car, measured from the middle of its weight.</summary>
internal sealed record ChassisPoint
{
    [DataValue("How far it is to the right. Below 0, it is to the left.", Minimum = -20, Maximum = 20)]
    public required float Right { get; init; }

    [DataValue("How far it is up. Below 0, it is down.", Minimum = -20, Maximum = 20)]
    public required float Up { get; init; }

    [DataValue("How far it is to the back. Below 0, it is to the front.", Minimum = -20, Maximum = 20)]
    public required float Back { get; init; }
}

/// <summary>Where the wheels are, measured from the middle of the car's weight.</summary>
internal sealed record WheelSettings
{
    [DataValue("The radius of a wheel.", Minimum = 0.05, Maximum = 5)]
    public required float Radius { get; init; }

    [DataValue("How far each wheel is to the side.", Minimum = 0.1, Maximum = 10)]
    public required float ToSide { get; init; }

    [DataValue("How far the front wheels are to the front.", Minimum = 0.1, Maximum = 10)]
    public required float ToFront { get; init; }

    [DataValue("How far the rear wheels are to the back.", Minimum = 0.1, Maximum = 10)]
    public required float ToBack { get; init; }

    [DataValue("How high the upper ends of the springs are. The wheels look down for the ground from there.", Minimum = -5, Maximum = 5)]
    public required float SpringTop { get; init; }
}

/// <summary>The springs. Their strength does not depend on the weight of the car.</summary>
internal sealed record SpringSettings
{
    [DataValue("The length of a spring that carries nothing, from its upper end to the middle of the wheel.", Minimum = 0.05, Maximum = 5)]
    public required float Length { get; init; }

    [DataValue("How often the car would swing up and down in one second. Less is softer, and more is harder.", Minimum = 0.2, Maximum = 10)]
    public required float SwingsPerSecond { get; init; }

    [DataValue("How quickly the swinging stops. 0 never stops, and with 1 it stops without going past its place.", Minimum = 0, Maximum = 2)]
    public required float Calming { get; init; }
}

/// <summary>How the tires hold on to the ground, times the friction of the ground.</summary>
internal sealed record TireSettings
{
    [DataValue("How well the front tires hold. More makes the car turn in better.", Minimum = 0, Maximum = 10)]
    public required float FrontGrip { get; init; }

    [DataValue("How well the rear tires hold. When it is less than at the front, the rear slides first in a fast corner.", Minimum = 0, Maximum = 10)]
    public required float RearGrip { get; init; }

    [DataValue("The sideways slip at which a tire holds best, as a part of the speed. Less makes the car answer faster, and more makes it softer.", Minimum = 0.01, Maximum = 1)]
    public required float BestSlip { get; init; }

    [DataValue("The sideways slip from which a tire only slides. It is above the best slip.", Minimum = 0.02, Maximum = 5)]
    public required float SlidingSlip { get; init; }

    [DataValue("The part of the grip that is left while a tire slides. More makes a slide easier to catch.", Minimum = 0, Maximum = 1)]
    public required float SlidingGrip { get; init; }

    [DataValue("Below this speed, in meters per second, the tires hold fully, so that a car can stand on a slope.", Minimum = 0.1, Maximum = 50)]
    public required float SlowSpeed { get; init; }

    [DataValue("How much the car leans in corners and when it brakes. 0 does not lean, and 1 leans like a real car.", Minimum = 0, Maximum = 1)]
    public required float Lean { get; init; }
}

/// <summary>The engine and its gears.</summary>
internal sealed record EngineSettings
{
    [DataValue("The gears from the slowest to the fastest. The car changes them itself.")]
    public required IReadOnlyList<GearSettings> Gears { get; init; }

    [DataValue("The gear for driving backward.")]
    public required GearSettings Reverse { get; init; }

    [DataValue("The next gear comes at this part of a gear's top speed.", Minimum = 0.1, Maximum = 1)]
    public required float ShiftUpAt { get; init; }

    [DataValue("The gear below comes back at this part of its top speed. It is less than for shifting up, so that the gears do not flutter.", Minimum = 0.05, Maximum = 1)]
    public required float ShiftDownAt { get; init; }

    [DataValue("How long the engine does not pull while a gear changes.", Minimum = 0, Maximum = 5)]
    public required float ShiftSeconds { get; init; }

    [DataValue("The part of the pull that goes to the front wheels. 0 pulls only at the rear, and 1 only at the front.", Minimum = 0, Maximum = 1)]
    public required float FrontShare { get; init; }
}

/// <summary>One gear.</summary>
internal sealed record GearSettings
{
    [DataValue("The speed in meters per second at which the gear pulls no more.", Minimum = 0.5, Maximum = 1000)]
    public required float TopSpeed { get; init; }

    [DataValue("How much faster the car gets in one second at the low end of the gear, in meters per second.", Minimum = 0.1, Maximum = 1000)]
    public required float Pull { get; init; }
}

/// <summary>Everything that makes the car slower.</summary>
internal sealed record BrakeSettings
{
    [DataValue("How much slower the brakes make the car in one second, in meters per second. The grip of the tires is the limit.", Minimum = 0, Maximum = 1000)]
    public required float Slowing { get; init; }

    [DataValue("The part of the braking at the front wheels. Too little of it makes the rear slide when the car brakes in a corner.", Minimum = 0, Maximum = 1)]
    public required float FrontShare { get; init; }

    [DataValue("How much slower the car gets in one second when no pedal is down, in meters per second.", Minimum = 0, Maximum = 1000)]
    public required float Coasting { get; init; }

    [DataValue("How strongly the air slows the car. The slowing is this times the speed, times the speed again.", Minimum = 0, Maximum = 1)]
    public required float AirDrag { get; init; }
}

/// <summary>How the steering wheel moves the front wheels.</summary>
internal sealed record SteeringSettings
{
    [DataValue("How many degrees the front wheels turn when the car is slow.", Minimum = 1, Maximum = 60)]
    public required float SlowDegrees { get; init; }

    [DataValue("How many degrees the front wheels turn when the car is fast.", Minimum = 0.5, Maximum = 60)]
    public required float FastDegrees { get; init; }

    [DataValue("The speed in meters per second from which the car counts as fast. Below it, the wheels turn further bit by bit.", Minimum = 1, Maximum = 1000)]
    public required float FastSpeed { get; init; }

    [DataValue("How long the wheels need from straight ahead to the side. It makes steering with keys softer.", Minimum = 0, Maximum = 5)]
    public required float SecondsToSide { get; init; }

    [DataValue("How long the wheels need from the side back to straight ahead.", Minimum = 0, Maximum = 5)]
    public required float SecondsToMiddle { get; init; }
}

/// <summary>What keeps the car on its wheels.</summary>
internal sealed record BalanceSettings
{
    [DataValue("The car never leans further than this many degrees.", Minimum = 10, Maximum = 80)]
    public required float MostDegrees { get; init; }

    [DataValue("How quickly the car turns level while no more than one wheel is on the ground. 0 leaves it as it is.", Minimum = 0, Maximum = 20)]
    public required float Leveling { get; init; }

    [DataValue("How strongly the car stops turning by itself on the ground. More makes a slide slower and easier to catch.", Minimum = 0, Maximum = 20)]
    public required float Steadiness { get; init; }
}
