// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>The contents of <c>faces.json</c>: how people look with each feeling.</summary>
internal sealed record FacesFile
{
    public const string FileName = "faces.json";

    public static DataFormat<FacesFile> Format { get; } = new(
        "faces", version: 1, "How people look with each feeling.", WellSpokenJson.Default.FacesFile);

    [DataValue("The face without a feeling, for everybody. It needs all numbers except 'ears'.")]
    public required FaceNumbers Usual { get; init; }

    [DataValue(
        "The feelings by their names. Each needs only the numbers that differ from the usual face. Those of voices/feelings.json change the "
            + "voice too, and the others only the face.")]
    public required IReadOnlyDictionary<string, FaceNumbers> Feelings { get; init; }

    [DataValue("What is different for somebody, by the names in cast.json.")]
    public required IReadOnlyDictionary<string, OwnFaces> People { get; init; }
}

/// <summary>What is different in the faces of one person.</summary>
internal sealed record OwnFaces
{
    [DataValue("The numbers of their usual face that differ from that of everybody.")]
    public FaceNumbers? Usual { get; init; }

    [DataValue("The feelings that they show in another way. Only the numbers count that are here.")]
    public IReadOnlyDictionary<string, FaceNumbers>? Feelings { get; init; }
}

/// <summary>A face and a posture as numbers. A number that is missing stays as it is in the face below it.</summary>
internal sealed record FaceNumbers
{
    [DataValue("How open the eyes are. 0 is closed, 1 is as usual, and more is wide open.", Minimum = 0, Maximum = 1.2)]
    public float? Lids { get; init; }

    [DataValue("How far the lower lids are up, as in a smile.", Minimum = 0, Maximum = 1)]
    public float? EyeSmile { get; init; }

    [DataValue("How the brows are tilted. Above 0 is worried, and below 0 is angry.", Minimum = -3, Maximum = 3)]
    public float? BrowTilt { get; init; }

    [DataValue("How far the brows are up, in pixels.", Minimum = -6, Maximum = 6)]
    public float? BrowLift { get; init; }

    [DataValue("The corners of the mouth, from -1 for down to 1 for up.", Minimum = -1, Maximum = 1)]
    public float? MouthCurve { get; init; }

    [DataValue("How wide the mouth is. 1 is as usual.", Minimum = 0.6, Maximum = 1.2)]
    public float? MouthWidth { get; init; }

    [DataValue(
        "The arm on the left side of the picture: -1 is a hand on the hip, 0 is hanging, and 1 is a hand in front of the chest.",
        Minimum = -1,
        Maximum = 1)]
    public float? LeftArm { get; init; }

    [DataValue("The same for the arm on the right side of the picture.", Minimum = -1, Maximum = 1)]
    public float? RightArm { get; init; }

    [DataValue("The ears of the badger, from -1 for laid back to 1 for up.", Minimum = -1, Maximum = 1)]
    public float? Ears { get; init; }

    [DataValue("How far the face is up, in pixels. Below 0 the chin is on the chest.", Minimum = -8, Maximum = 8)]
    public float? Chin { get; init; }

    [DataValue("How far the head tilts toward whom they look at, in pixels at its top. Below 0 it tilts away.", Minimum = -10, Maximum = 10)]
    public float? HeadTilt { get; init; }

    [DataValue("How far the head is in front of the shoulders, toward whom they look at, in pixels.", Minimum = -10, Maximum = 10)]
    public float? HeadForward { get; init; }

    [DataValue("How far they lean toward whom they look at, in pixels at the shoulders. Below 0 they lean away.", Minimum = -16, Maximum = 16)]
    public float? Lean { get; init; }

    [DataValue("How far the shoulders are up, in pixels.", Minimum = -8, Maximum = 8)]
    public float? Shoulders { get; init; }

    [DataValue("How much they turn to whom they look at. 1 is as usual, and with 0 they look straight ahead.", Minimum = 0, Maximum = 1.5)]
    public float? Attention { get; init; }

    [DataValue("How far they look up, or down below 0.", Minimum = -1, Maximum = 1)]
    public float? LookUp { get; init; }

    [DataValue("How far a breath lifts the shoulders, in pixels.", Minimum = 0, Maximum = 8)]
    public float? BreathHeight { get; init; }

    [DataValue("How long one breath takes, in seconds.", Minimum = 0.3, Maximum = 20)]
    public float? BreathSeconds { get; init; }

    /// <summary>Gives the numbers with those of another face in place of the ones that it has.</summary>
    public FaceNumbers With(FaceNumbers? other)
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
