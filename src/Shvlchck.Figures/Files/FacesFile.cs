// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Figures;

/// <summary>How large people look with each feeling. It comes from a file such as <c>faces.json</c>.</summary>
/// <remarks>
/// A face is a list of numbers. That of a feeling is the usual one with the numbers of the feeling in it, and then with those that only this
/// person has. So a new feeling needs only the numbers that differ.
/// </remarks>
public sealed record FacesFile
{
    /// <summary>Gets the format, for <see cref="GameData.Read"/>. Its schema is schemas/faces.schema.json.</summary>
    public static DataFormat<FacesFile> Format { get; } = new(
        "faces", version: 1, "How people look with each feeling.", FiguresJson.Default.FacesFile);

    /// <summary>
    /// Gets the face without a feeling, for everybody. A number that is left out is 1 for lids, mouthWidth and attention, 4 for
    /// breathSeconds, and 0 for the others.
    /// </summary>
    [DataValue("The face without a feeling, for everybody. A number that is left out is 1 for lids, mouthWidth and attention, 4 for breathSeconds, and 0 for the others.")]
    public required FaceNumbers Usual { get; init; }

    /// <summary>
    /// Gets the feelings by their names. Each needs only the numbers that differ from the usual face. A feeling with the same name in the
    /// file with the feelings of voices changes the voice too.
    /// </summary>
    [DataValue(
        "The feelings by their names. Each needs only the numbers that differ from the usual face. A feeling with the same name in the file "
            + "with the feelings of voices changes the voice too.")]
    public required IReadOnlyDictionary<string, FaceNumbers> Feelings { get; init; }

    /// <summary>Gets what is different for somebody, by their names.</summary>
    [DataValue("What is different for somebody, by their names.")]
    public required IReadOnlyDictionary<string, PersonFaces> People { get; init; }
}

/// <summary>What is different in the faces of one person.</summary>
public sealed record PersonFaces
{
    /// <summary>Gets the numbers of their usual face that differ from that of everybody, or null.</summary>
    [DataValue("The numbers of their usual face that differ from that of everybody.")]
    public FaceNumbers? Usual { get; init; }

    /// <summary>Gets the feelings that they show in another way, or null. Only the numbers count that are here.</summary>
    [DataValue("The feelings that they show in another way. Only the numbers count that are here.")]
    public IReadOnlyDictionary<string, FaceNumbers>? Feelings { get; init; }
}

/// <summary>A face and a posture as numbers. A number that is missing stays as it is in the face below it.</summary>
public sealed record FaceNumbers
{
    /// <summary>Gets how open the eyes are. 0 is closed, 1 is as usual, and more is wide open.</summary>
    [DataValue("How open the eyes are. 0 is closed, 1 is as usual, and more is wide open.", Minimum = 0, Maximum = 1.2)]
    public float? Lids { get; init; }

    /// <summary>Gets how far the lower lids are up, as in a smile.</summary>
    [DataValue("How far the lower lids are up, as in a smile.", Minimum = 0, Maximum = 1)]
    public float? EyeSmile { get; init; }

    /// <summary>Gets how the brows are tilted. Above 0 is worried, and below 0 is angry.</summary>
    [DataValue("How the brows are tilted. Above 0 is worried, and below 0 is angry.", Minimum = -3, Maximum = 3)]
    public float? BrowTilt { get; init; }

    /// <summary>Gets how far the brows are up, in pixels.</summary>
    [DataValue("How far the brows are up, in pixels.", Minimum = -6, Maximum = 6)]
    public float? BrowLift { get; init; }

    /// <summary>Gets the corners of the mouth, from -1 for down to 1 for up.</summary>
    [DataValue("The corners of the mouth, from -1 for down to 1 for up.", Minimum = -1, Maximum = 1)]
    public float? MouthCurve { get; init; }

    /// <summary>Gets how wide the mouth is. 1 is as usual.</summary>
    [DataValue("How wide the mouth is. 1 is as usual.", Minimum = 0.6, Maximum = 1.2)]
    public float? MouthWidth { get; init; }

    /// <summary>
    /// Gets the arm on the left side of the picture: -1 is a hand on the hip, 0 is hanging, and 1 is a hand in front of the chest.
    /// </summary>
    [DataValue(
        "The arm on the left side of the picture: -1 is a hand on the hip, 0 is hanging, and 1 is a hand in front of the chest.",
        Minimum = -1,
        Maximum = 1)]
    public float? LeftArm { get; init; }

    /// <summary>Gets the same for the arm on the right side of the picture.</summary>
    [DataValue("The same for the arm on the right side of the picture.", Minimum = -1, Maximum = 1)]
    public float? RightArm { get; init; }

    /// <summary>Gets the ears that can move, such as those of an animal, from -1 for laid back to 1 for up.</summary>
    [DataValue("Ears that can move, such as those of an animal, from -1 for laid back to 1 for up.", Minimum = -1, Maximum = 1)]
    public float? Ears { get; init; }

    /// <summary>Gets how far the face is up, in pixels. Below 0 the chin is on the chest.</summary>
    [DataValue("How far the face is up, in pixels. Below 0 the chin is on the chest.", Minimum = -8, Maximum = 8)]
    public float? Chin { get; init; }

    /// <summary>Gets how far the head tilts toward whom they look at, in pixels at its top. Below 0 it tilts away.</summary>
    [DataValue("How far the head tilts toward whom they look at, in pixels at its top. Below 0 it tilts away.", Minimum = -10, Maximum = 10)]
    public float? HeadTilt { get; init; }

    /// <summary>Gets how far the head is in front of the shoulders, toward whom they look at, in pixels.</summary>
    [DataValue("How far the head is in front of the shoulders, toward whom they look at, in pixels.", Minimum = -10, Maximum = 10)]
    public float? HeadForward { get; init; }

    /// <summary>Gets how far they lean toward whom they look at, in pixels at the shoulders. Below 0 they lean away.</summary>
    [DataValue("How far they lean toward whom they look at, in pixels at the shoulders. Below 0 they lean away.", Minimum = -16, Maximum = 16)]
    public float? Lean { get; init; }

    /// <summary>Gets how far the shoulders are up, in pixels.</summary>
    [DataValue("How far the shoulders are up, in pixels.", Minimum = -8, Maximum = 8)]
    public float? Shoulders { get; init; }

    /// <summary>Gets how much they turn to whom they look at. 1 is as usual, and with 0 they look straight ahead.</summary>
    [DataValue("How much they turn to whom they look at. 1 is as usual, and with 0 they look straight ahead.", Minimum = 0, Maximum = 1.5)]
    public float? Attention { get; init; }

    /// <summary>Gets how far they look up, or down below 0.</summary>
    [DataValue("How far they look up, or down below 0.", Minimum = -1, Maximum = 1)]
    public float? LookUp { get; init; }

    /// <summary>Gets how far a breath lifts the shoulders, in pixels.</summary>
    [DataValue("How far a breath lifts the shoulders, in pixels.", Minimum = 0, Maximum = 8)]
    public float? BreathHeight { get; init; }

    /// <summary>Gets how long one breath takes, in seconds.</summary>
    [DataValue("How long one breath takes, in seconds.", Minimum = 0.3, Maximum = 20)]
    public float? BreathSeconds { get; init; }

    /// <summary>Gives the numbers with those of another face in place of the ones that it has.</summary>
    internal FaceNumbers With(FaceNumbers? other)
    {
        return other is null ? this : new FaceNumbers
        {
            Lids = other.Lids ?? Lids,
            EyeSmile = other.EyeSmile ?? EyeSmile,
            BrowTilt = other.BrowTilt ?? BrowTilt,
            BrowLift = other.BrowLift ?? BrowLift,
            MouthCurve = other.MouthCurve ?? MouthCurve,
            MouthWidth = other.MouthWidth ?? MouthWidth,
            LeftArm = other.LeftArm ?? LeftArm,
            RightArm = other.RightArm ?? RightArm,
            Ears = other.Ears ?? Ears,
            Chin = other.Chin ?? Chin,
            HeadTilt = other.HeadTilt ?? HeadTilt,
            HeadForward = other.HeadForward ?? HeadForward,
            Lean = other.Lean ?? Lean,
            Shoulders = other.Shoulders ?? Shoulders,
            Attention = other.Attention ?? Attention,
            LookUp = other.LookUp ?? LookUp,
            BreathHeight = other.BreathHeight ?? BreathHeight,
            BreathSeconds = other.BreathSeconds ?? BreathSeconds,
        };
    }
}
