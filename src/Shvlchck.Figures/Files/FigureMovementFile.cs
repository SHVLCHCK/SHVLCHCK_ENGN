// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Figures;

/// <summary>How much large people move, and how fast. It comes from a file such as <c>movement.json</c>.</summary>
public sealed record FigureMovementFile
{
    /// <summary>Gets the format, for <see cref="GameData.Read"/>. Its schema is schemas/figure-movement.schema.json.</summary>
    public static DataFormat<FigureMovementFile> Format { get; } = new(
        "figure-movement", version: 1, "How much people move, and how fast.", FiguresJson.Default.FigureMovementFile);

    /// <summary>Gets how far everything is behind its goal, in seconds.</summary>
    [DataValue("How far everything is behind its goal, in seconds.")]
    public required FigureDelays SecondsBehind { get; init; }

    /// <summary>Gets how people turn to each other.</summary>
    [DataValue("How people turn to each other.")]
    public required FigureTurning Turning { get; init; }

    /// <summary>Gets how people come in, go away and make room.</summary>
    [DataValue("How people come in, go away and make room.")]
    public required FigureWalking Walking { get; init; }

    /// <summary>Gets how people blink.</summary>
    [DataValue("How people blink.")]
    public required FigureBlinking Blinking { get; init; }

    /// <summary>Gets what people do while nothing happens.</summary>
    [DataValue("What people do while nothing happens.")]
    public required FigureWaiting Waiting { get; init; }

    /// <summary>Gets what people do while they speak.</summary>
    [DataValue("What people do while they speak.")]
    public required FigureSpeaking Speaking { get; init; }

    /// <summary>Gets how hair and clothes swing.</summary>
    [DataValue("How hair and clothes swing.")]
    public required FigureSwinging Swinging { get; init; }
}

/// <summary>How far each thing is behind its goal, in seconds. It has almost arrived after three times as long.</summary>
public sealed record FigureDelays
{
    /// <summary>Gets the eyes, when they look somewhere else.</summary>
    [DataValue("The eyes, when they look somewhere else.", Minimum = 0.01, Maximum = 5)]
    public required float Eyes { get; init; }

    /// <summary>Gets the head, when it turns, tilts or nods.</summary>
    [DataValue("The head, when it turns, tilts or nods.", Minimum = 0.01, Maximum = 5)]
    public required float Head { get; init; }

    /// <summary>Gets the body, when it turns or leans.</summary>
    [DataValue("The body, when it turns or leans.", Minimum = 0.01, Maximum = 5)]
    public required float Body { get; init; }

    /// <summary>Gets lids, brows and the corners of the mouth, when the feeling changes.</summary>
    [DataValue("Lids, brows and the corners of the mouth, when the feeling changes.", Minimum = 0.01, Maximum = 5)]
    public required float Face { get; init; }

    /// <summary>Gets the arms.</summary>
    [DataValue("The arms.", Minimum = 0.01, Maximum = 5)]
    public required float Arms { get; init; }

    /// <summary>Gets the ears.</summary>
    [DataValue("The ears.", Minimum = 0.01, Maximum = 5)]
    public required float Ears { get; init; }

    /// <summary>Gets somebody who walks.</summary>
    [DataValue("Somebody who walks.", Minimum = 0.01, Maximum = 5)]
    public required float Walking { get; init; }

    /// <summary>Gets the light on somebody who begins or ends to speak.</summary>
    [DataValue("The light on somebody who begins or ends to speak.", Minimum = 0.01, Maximum = 5)]
    public required float Light { get; init; }
}

/// <summary>How people turn to each other.</summary>
public sealed record FigureTurning
{
    /// <summary>Gets how far the head turns to somebody. 1 is as far as it can.</summary>
    [DataValue("How far the head turns to somebody. 1 is as far as it can.", Minimum = 0, Maximum = 1)]
    public required float Head { get; init; }

    /// <summary>Gets how far the body turns with it.</summary>
    [DataValue("How far the body turns with it.", Minimum = 0, Maximum = 1)]
    public required float Body { get; init; }

    /// <summary>Gets how far the body turns to the middle of the stage, for somebody at its edge.</summary>
    [DataValue("How far the body turns to the middle of the stage, for somebody at its edge.", Minimum = 0, Maximum = 1)]
    public required float BodyToMiddle { get; init; }

    /// <summary>Gets how far the eyes go to the side while the head is not there yet.</summary>
    [DataValue("How far the eyes go to the side while the head is not there yet.", Minimum = 0, Maximum = 5)]
    public required float Eyes { get; init; }

    /// <summary>
    /// Gets the distance from which on somebody turns as far as they do for anybody, in the unit of the stage. To somebody nearer they
    /// turn less.
    /// </summary>
    [DataValue(
        "The distance from which on somebody turns as far as they do for anybody, in the unit of the stage. To somebody nearer they turn less.",
        Minimum = 1,
        Maximum = 10000)]
    public required float FullDistance { get; init; }

    /// <summary>Gets the difference in height for which the eyes look all the way up or down, in pixels.</summary>
    [DataValue("The difference in height for which the eyes look all the way up or down, in pixels.", Minimum = 1, Maximum = 1000)]
    public required float FullHeight { get; init; }
}

/// <summary>How people walk.</summary>
public sealed record FigureWalking
{
    /// <summary>Gets the speed from which on somebody turns all the way to where they walk, in pixels each second.</summary>
    [DataValue("The speed from which on somebody turns all the way to where they walk, in pixels each second.", Minimum = 1, Maximum = 10000)]
    public required float FullSpeed { get; init; }

    /// <summary>Gets how far they sink between two steps, in pixels.</summary>
    [DataValue("How far they sink between two steps, in pixels.", Minimum = 0, Maximum = 20)]
    public required float StepHeight { get; init; }

    /// <summary>Gets how far one step goes, in pixels.</summary>
    [DataValue("How far one step goes, in pixels.", Minimum = 1, Maximum = 1000)]
    public required float StepLength { get; init; }

    /// <summary>Gets how far they lean to where they walk, in pixels.</summary>
    [DataValue("How far they lean to where they walk, in pixels.", Minimum = 0, Maximum = 16)]
    public required float Lean { get; init; }

    /// <summary>
    /// Gets how near two people come to each other. With 1 each has all the room that they need, and with less they stand partly
    /// in front of each other.
    /// </summary>
    [DataValue(
        "How near two people come to each other. With 1 each has all the room that they need, and with less they stand partly in "
            + "front of each other.",
        Minimum = 0,
        Maximum = 2)]
    public required float Nearness { get; init; }

    /// <summary>Gets how far everybody stays away from the left and right edge, in the unit of the stage.</summary>
    [DataValue("How far everybody stays away from the left and right edge, in the unit of the stage.", Minimum = 0, Maximum = 1000)]
    public required float Margin { get; init; }
}

/// <summary>How people blink.</summary>
public sealed record FigureBlinking
{
    /// <summary>Gets the shortest time between two blinks, in seconds.</summary>
    [DataValue("The shortest time between two blinks, in seconds.", Minimum = 0.3, Maximum = 60)]
    public required float LeastSecondsBetween { get; init; }

    /// <summary>Gets the longest time between two blinks, in seconds.</summary>
    [DataValue("The longest time between two blinks, in seconds.", Minimum = 0.3, Maximum = 60)]
    public required float MostSecondsBetween { get; init; }

    /// <summary>Gets how long the eyes take to close, in seconds.</summary>
    [DataValue("How long the eyes take to close, in seconds.", Minimum = 0.01, Maximum = 2)]
    public required float SecondsToClose { get; init; }

    /// <summary>Gets how long they stay closed, in seconds.</summary>
    [DataValue("How long they stay closed, in seconds.", Minimum = 0, Maximum = 2)]
    public required float SecondsClosed { get; init; }

    /// <summary>Gets how long they take to open, in seconds.</summary>
    [DataValue("How long they take to open, in seconds.", Minimum = 0.01, Maximum = 2)]
    public required float SecondsToOpen { get; init; }

    /// <summary>Gets how often a second blink follows at once. 0 is never, and 1 is always.</summary>
    [DataValue("How often a second blink follows at once. 0 is never, and 1 is always.", Minimum = 0, Maximum = 1)]
    public required float ChanceOfTwo { get; init; }
}

/// <summary>What people do while nothing happens.</summary>
public sealed record FigureWaiting
{
    /// <summary>Gets the shortest time until somebody shifts their weight, in seconds.</summary>
    [DataValue("The shortest time until somebody shifts their weight, in seconds.", Minimum = 0.5, Maximum = 120)]
    public required float LeastSecondsBetweenShifts { get; init; }

    /// <summary>Gets the longest time until somebody shifts their weight, in seconds.</summary>
    [DataValue("The longest time until somebody shifts their weight, in seconds.", Minimum = 0.5, Maximum = 120)]
    public required float MostSecondsBetweenShifts { get; init; }

    /// <summary>Gets how far the shoulders go to a side then, in pixels.</summary>
    [DataValue("How far the shoulders go to a side then, in pixels.", Minimum = 0, Maximum = 16)]
    public required float Shift { get; init; }

    /// <summary>Gets how far they are behind then, in seconds.</summary>
    [DataValue("How far they are behind then, in seconds.", Minimum = 0.01, Maximum = 5)]
    public required float SecondsBehindShift { get; init; }

    /// <summary>Gets the shortest time until the eyes wander, in seconds.</summary>
    [DataValue("The shortest time until the eyes wander, in seconds.", Minimum = 0.5, Maximum = 120)]
    public required float LeastSecondsBetweenGlances { get; init; }

    /// <summary>Gets the longest time until the eyes wander, in seconds.</summary>
    [DataValue("The longest time until the eyes wander, in seconds.", Minimum = 0.5, Maximum = 120)]
    public required float MostSecondsBetweenGlances { get; init; }

    /// <summary>Gets how long the eyes look somewhere else then, in seconds.</summary>
    [DataValue("How long the eyes look somewhere else then, in seconds.", Minimum = 0.05, Maximum = 10)]
    public required float SecondsOfGlance { get; init; }
}

/// <summary>What people do while they speak.</summary>
public sealed record FigureSpeaking
{
    /// <summary>Gets how far the head nods with the voice, in pixels.</summary>
    [DataValue("How far the head nods with the voice, in pixels.", Minimum = 0, Maximum = 8)]
    public required float Nod { get; init; }

    /// <summary>Gets how much the width of the mouth changes from sound to sound.</summary>
    [DataValue("How much the width of the mouth changes from sound to sound.", Minimum = 0, Maximum = 0.6)]
    public required float MouthWidth { get; init; }

    /// <summary>Gets how long a feeling stays on a face after the line that it belongs to, in seconds.</summary>
    [DataValue("How long a feeling stays on a face after the line that it belongs to, in seconds.", Minimum = 0, Maximum = 60)]
    public required float SecondsOfFeeling { get; init; }
}

/// <summary>How hair and clothes swing.</summary>
public sealed record FigureSwinging
{
    /// <summary>Gets how long one swing takes, there and back, in seconds.</summary>
    [DataValue("How long one swing takes, there and back, in seconds.", Minimum = 0.1, Maximum = 10)]
    public required float SecondsPerSwing { get; init; }

    /// <summary>Gets how fast the swinging ends. With 1 nothing swings back, and with 0 it never ends.</summary>
    [DataValue("How fast the swinging ends. With 1 nothing swings back, and with 0 it never ends.", Minimum = 0, Maximum = 1)]
    public required float Friction { get; init; }

    /// <summary>Gets the speed of the head that swings everything as far as it goes, in pixels each second.</summary>
    [DataValue("The speed of the head that swings everything as far as it goes, in pixels each second.", Minimum = 1, Maximum = 10000)]
    public required float FullSpeed { get; init; }

    /// <summary>Gets how many pixels the hair goes to the side when the head turns from the front all the way to the side.</summary>
    [DataValue("How many pixels the hair goes to the side when the head turns from the front all the way to the side.", Minimum = 0, Maximum = 200)]
    public required float PixelsPerTurn { get; init; }
}
