// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.RaceViews;

/// <summary>How a <see cref="SpeedDial"/> looks, for data files. The sizes are for a window of 1280 by 720, and grow with it.</summary>
public sealed record SpeedDialLook
{
    /// <summary>Gets the radius.</summary>
    [DataValue("The radius of the dial.", Minimum = 10, Maximum = 1000)]
    public required float Radius { get; init; }

    /// <summary>Gets how far it is from the right and the lower edge of the window.</summary>
    [DataValue("How far the dial is from the right and the lower edge of the window.", Minimum = 0, Maximum = 1000)]
    public required float Margin { get; init; }

    /// <summary>Gets how much the number shows for one meter per second.</summary>
    [DataValue("How much the number shows for one meter per second. 3.6 shows kilometers per hour, and 2.23694 miles per hour.", Minimum = 0.001, Maximum = 1000)]
    public required float SpeedPerMeter { get; init; }

    /// <summary>Gets the text below the number.</summary>
    [DataValue("The text below the number, such as \"km/h\".")]
    public required string Unit { get; init; }

    /// <summary>Gets the text for the gear.</summary>
    [DataValue("The text for the gear, where {gear} is its number. It can be empty.")]
    public required string GearText { get; init; }

    /// <summary>Gets the text for driving backward.</summary>
    [DataValue("The text for the gear while the car drives backward. It can be empty.")]
    public required string ReverseText { get; init; }

    /// <summary>Gets the number at the last mark.</summary>
    [DataValue("The number at the last mark. Above it, the needle stays there.", Minimum = 1, Maximum = 100000)]
    public required float MostSpeed { get; init; }

    /// <summary>Gets the step from one long mark to the next.</summary>
    [DataValue("The step from one long mark to the next. There is a short one in the middle between them.", Minimum = 1, Maximum = 100000)]
    public required float MarkStep { get; init; }

    /// <summary>Gets the number from which the marks have the other color.</summary>
    [DataValue("The number from which the marks have the color \"highMarks\".", Minimum = 0, Maximum = 100000)]
    public required float HighSpeed { get; init; }

    /// <summary>Gets the height of the number.</summary>
    [DataValue("The height of the line with the number.", Minimum = 1, Maximum = 1000)]
    public required float NumberHeight { get; init; }

    /// <summary>Gets the height of the unit and the gear.</summary>
    [DataValue("The height of the lines with the unit and the gear.", Minimum = 1, Maximum = 1000)]
    public required float SmallHeight { get; init; }

    /// <summary>Gets the color of the disc.</summary>
    [DataValue("The color of the disc behind everything.")]
    public required Color Face { get; init; }

    /// <summary>Gets the color of the marks.</summary>
    [DataValue("The color of the marks.")]
    public required Color Marks { get; init; }

    /// <summary>Gets the color of the marks for a high speed.</summary>
    [DataValue("The color of the marks for a high speed.")]
    public required Color HighMarks { get; init; }

    /// <summary>Gets the color of the needle.</summary>
    [DataValue("The color of the needle.")]
    public required Color Needle { get; init; }

    /// <summary>Gets the color of the texts.</summary>
    [DataValue("The color of the number and the texts.")]
    public required Color Text { get; init; }

    /// <summary>A file was checked by its schema already, but a look can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Radius, 10f, 1000f, nameof(Radius));
        NumberCheck.ThrowIfOutside(Margin, 0f, 1000f, nameof(Margin));
        NumberCheck.ThrowIfOutside(SpeedPerMeter, 0.001f, 1000f, nameof(SpeedPerMeter));
        NumberCheck.ThrowIfOutside(MostSpeed, 1f, 100000f, nameof(MostSpeed));
        NumberCheck.ThrowIfOutside(MarkStep, 1f, 100000f, nameof(MarkStep));
        NumberCheck.ThrowIfOutside(HighSpeed, 0f, 100000f, nameof(HighSpeed));
        NumberCheck.ThrowIfOutside(NumberHeight, 1f, 1000f, nameof(NumberHeight));
        NumberCheck.ThrowIfOutside(SmallHeight, 1f, 1000f, nameof(SmallHeight));
    }
}
