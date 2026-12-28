// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>The contents of <c>movement.json</c>: how much people move, and how fast.</summary>
internal sealed record MovementFile
{
    public const string FileName = "movement.json";

    public static DataFormat<MovementFile> Format { get; } = new(
        "movement", version: 1, "How much people move, and how fast.", WellSpokenJson.Default.MovementFile);

    [DataValue("How far everything is behind its goal, in seconds.")]
    public required SecondsBehind SecondsBehind { get; init; }

    [DataValue("How people turn to each other.")]
    public required TurningNumbers Turning { get; init; }

    [DataValue("How people come in, go away and make room.")]
    public required WalkingNumbers Walking { get; init; }

    [DataValue("How people blink.")]
    public required BlinkingNumbers Blinking { get; init; }

    [DataValue("What people do while nothing happens.")]
    public required WaitingNumbers Waiting { get; init; }

    [DataValue("What people do while they speak.")]
    public required SpeakingNumbers Speaking { get; init; }

    [DataValue("How hair and clothes swing.")]
    public required SwingingNumbers Swinging { get; init; }
}

/// <summary>How far each thing is behind its goal, in seconds. It has almost arrived after three times as long.</summary>
internal sealed record SecondsBehind
{
    [DataValue("The eyes, when they look somewhere else.", Minimum = 0.01, Maximum = 5)]
    public required float Eyes { get; init; }

    [DataValue("The head, when it turns, tilts or nods.", Minimum = 0.01, Maximum = 5)]
    public required float Head { get; init; }

    [DataValue("The body, when it turns or leans.", Minimum = 0.01, Maximum = 5)]
    public required float Body { get; init; }

    [DataValue("Lids, brows and the corners of the mouth, when the feeling changes.", Minimum = 0.01, Maximum = 5)]
    public required float Face { get; init; }

    [DataValue("The arms.", Minimum = 0.01, Maximum = 5)]
    public required float Arms { get; init; }

    [DataValue("The ears.", Minimum = 0.01, Maximum = 5)]
    public required float Ears { get; init; }

    [DataValue("Somebody who walks.", Minimum = 0.01, Maximum = 5)]
    public required float Walking { get; init; }

    [DataValue("The light on somebody who begins or ends to speak.", Minimum = 0.01, Maximum = 5)]
    public required float Light { get; init; }
}

/// <summary>How people turn to each other.</summary>
internal sealed record TurningNumbers
{
    [DataValue("How far the head turns to somebody. 1 is as far as it can.", Minimum = 0, Maximum = 1)]
    public required float Head { get; init; }

    [DataValue("How far the body turns with it.", Minimum = 0, Maximum = 1)]
    public required float Body { get; init; }

    [DataValue("How far the body turns to the middle of the stage, for somebody at its edge.", Minimum = 0, Maximum = 1)]
    public required float BodyToMiddle { get; init; }

    [DataValue("How far the eyes go to the side while the head is not there yet.", Minimum = 0, Maximum = 5)]
    public required float Eyes { get; init; }

    [DataValue(
        "The distance from which on somebody turns as far as they do for anybody, in the unit of stage.json. To somebody nearer they turn less.",
        Minimum = 1,
        Maximum = 10000)]
    public required float FullDistance { get; init; }

    [DataValue("The difference in height for which the eyes look all the way up or down, in pixels.", Minimum = 1, Maximum = 1000)]
    public required float FullHeight { get; init; }
}

/// <summary>How people walk.</summary>
internal sealed record WalkingNumbers
{
    [DataValue("The speed from which on somebody turns all the way to where they walk, in pixels each second.", Minimum = 1, Maximum = 10000)]
    public required float FullSpeed { get; init; }

    [DataValue("How far they sink between two steps, in pixels.", Minimum = 0, Maximum = 20)]
    public required float StepHeight { get; init; }

    [DataValue("How far one step goes, in pixels.", Minimum = 1, Maximum = 1000)]
    public required float StepLength { get; init; }

    [DataValue("How far they lean to where they walk, in pixels.", Minimum = 0, Maximum = 16)]
    public required float Lean { get; init; }

    [DataValue(
        "How near two people come to each other. With 1 each has all the room that cast.json gives them, and with less they stand partly in "
            + "front of each other.",
        Minimum = 0,
        Maximum = 2)]
    public required float Nearness { get; init; }

    [DataValue("How far everybody stays away from the left and right edge, in the unit of stage.json.", Minimum = 0, Maximum = 1000)]
    public required float Margin { get; init; }
}

/// <summary>How people blink.</summary>
internal sealed record BlinkingNumbers
{
    [DataValue("The shortest time between two blinks, in seconds.", Minimum = 0.3, Maximum = 60)]
    public required float LeastSecondsBetween { get; init; }

    [DataValue("The longest time between two blinks, in seconds.", Minimum = 0.3, Maximum = 60)]
    public required float MostSecondsBetween { get; init; }

    [DataValue("How long the eyes take to close, in seconds.", Minimum = 0.01, Maximum = 2)]
    public required float SecondsToClose { get; init; }

    [DataValue("How long they stay closed, in seconds.", Minimum = 0, Maximum = 2)]
    public required float SecondsClosed { get; init; }

    [DataValue("How long they take to open, in seconds.", Minimum = 0.01, Maximum = 2)]
    public required float SecondsToOpen { get; init; }

    [DataValue("How often a second blink follows at once. 0 is never, and 1 is always.", Minimum = 0, Maximum = 1)]
    public required float ChanceOfTwo { get; init; }
}

/// <summary>What people do while nothing happens.</summary>
internal sealed record WaitingNumbers
{
    [DataValue("The shortest time until somebody shifts their weight, in seconds.", Minimum = 0.5, Maximum = 120)]
    public required float LeastSecondsBetweenShifts { get; init; }

    [DataValue("The longest time until somebody shifts their weight, in seconds.", Minimum = 0.5, Maximum = 120)]
    public required float MostSecondsBetweenShifts { get; init; }

    [DataValue("How far the shoulders go to a side then, in pixels.", Minimum = 0, Maximum = 16)]
    public required float Shift { get; init; }

    [DataValue("How far they are behind then, in seconds.", Minimum = 0.01, Maximum = 5)]
    public required float SecondsBehindShift { get; init; }

    [DataValue("The shortest time until the eyes wander, in seconds.", Minimum = 0.5, Maximum = 120)]
    public required float LeastSecondsBetweenGlances { get; init; }

    [DataValue("The longest time until the eyes wander, in seconds.", Minimum = 0.5, Maximum = 120)]
    public required float MostSecondsBetweenGlances { get; init; }

    [DataValue("How long the eyes look somewhere else then, in seconds.", Minimum = 0.05, Maximum = 10)]
    public required float SecondsOfGlance { get; init; }
}

/// <summary>What people do while they speak.</summary>
internal sealed record SpeakingNumbers
{
    [DataValue("How far the head nods with the voice, in pixels.", Minimum = 0, Maximum = 8)]
    public required float Nod { get; init; }

    [DataValue("How much the width of the mouth changes from sound to sound.", Minimum = 0, Maximum = 0.6)]
    public required float MouthWidth { get; init; }

    [DataValue("How long a feeling stays on a face after the line that it belongs to, in seconds.", Minimum = 0, Maximum = 60)]
    public required float SecondsOfFeeling { get; init; }
}

/// <summary>How hair and clothes swing.</summary>
internal sealed record SwingingNumbers
{
    [DataValue("How long one swing takes, there and back, in seconds.", Minimum = 0.1, Maximum = 10)]
    public required float SecondsPerSwing { get; init; }

    [DataValue("How fast the swinging ends. With 1 nothing swings back, and with 0 it never ends.", Minimum = 0, Maximum = 1)]
    public required float Friction { get; init; }

    [DataValue("The speed of the head that swings everything as far as it goes, in pixels each second.", Minimum = 1, Maximum = 10000)]
    public required float FullSpeed { get; init; }

    [DataValue("How many pixels the hair goes to the side when the head turns from the front all the way to the side.", Minimum = 0, Maximum = 200)]
    public required float PixelsPerTurn { get; init; }
}
