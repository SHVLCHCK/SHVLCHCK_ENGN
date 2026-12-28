// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Figures;

/// <summary>A face and a posture with all their numbers. <see cref="FaceNumbers"/> says what each one means.</summary>
internal sealed record Face
{
    private Face()
    {
    }

    public required float Lids { get; init; }

    public required float EyeSmile { get; init; }

    public required float BrowTilt { get; init; }

    public required float BrowLift { get; init; }

    public required float MouthCurve { get; init; }

    public required float MouthWidth { get; init; }

    public required float LeftArm { get; init; }

    public required float RightArm { get; init; }

    public required float Ears { get; init; }

    public required float Chin { get; init; }

    public required float HeadTilt { get; init; }

    public required float HeadForward { get; init; }

    public required float Lean { get; init; }

    public required float Shoulders { get; init; }

    public required float Attention { get; init; }

    public required float LookUp { get; init; }

    public required float BreathHeight { get; init; }

    public required float BreathSeconds { get; init; }

    public static Face Create(FaceNumbers numbers)
    {
        return new Face
        {
            Lids = numbers.Lids ?? 1f,
            EyeSmile = numbers.EyeSmile ?? 0f,
            BrowTilt = numbers.BrowTilt ?? 0f,
            BrowLift = numbers.BrowLift ?? 0f,
            MouthCurve = numbers.MouthCurve ?? 0f,
            MouthWidth = numbers.MouthWidth ?? 1f,
            LeftArm = numbers.LeftArm ?? 0f,
            RightArm = numbers.RightArm ?? 0f,
            Ears = numbers.Ears ?? 0f,
            Chin = numbers.Chin ?? 0f,
            HeadTilt = numbers.HeadTilt ?? 0f,
            HeadForward = numbers.HeadForward ?? 0f,
            Lean = numbers.Lean ?? 0f,
            Shoulders = numbers.Shoulders ?? 0f,
            Attention = numbers.Attention ?? 1f,
            LookUp = numbers.LookUp ?? 0f,
            BreathHeight = numbers.BreathHeight ?? 0f,
            BreathSeconds = numbers.BreathSeconds ?? 4f,
        };
    }
}

/// <summary>All faces of one person, made from what counts for everybody and what is different for them.</summary>
internal sealed class FaceBook
{
    private readonly Face usual;
    private readonly Dictionary<string, Face> feelings;

    public FaceBook(FacesFile file, string person)
    {
        PersonFaces? own = file.People.GetValueOrDefault(person);
        FaceNumbers ownUsual = file.Usual.With(own?.Usual);
        usual = Face.Create(ownUsual);
        feelings = file.Feelings.ToDictionary(
            feeling => feeling.Key,
            feeling => Face.Create(ownUsual.With(feeling.Value).With(own?.Feelings?.GetValueOrDefault(feeling.Key))),
            StringComparer.Ordinal);
    }

    /// <summary>Gets the face for a feeling, or the usual one for null.</summary>
    public Face Get(string? feeling)
    {
        if (feeling is null)
        {
            return usual;
        }

        return feelings.TryGetValue(feeling, out Face? face) ? face : throw new ShvlchckException(
            FigureErrorCodes.UnknownFeeling,
            $"There is no face for the feeling '{feeling}'. Correct the name, or add it to 'feelings' in the file with the faces. These exist: "
                + $"{string.Join(", ", feelings.Keys.Order(StringComparer.Ordinal))}.");
    }
}
