// 270101_code
// 270101_documentation
namespace Shvlchck.PixelArt;

/// <summary>How one part of a small figure moves, whether the figure is seen from above or from the side.</summary>
internal interface IFigureTrack
{
    /// <summary>Gets the part that it moves like, or null.</summary>
    string? Like { get; }

    /// <summary>Gets how many pictures later it does the same, or null.</summary>
    int? FramesLater { get; }

    /// <summary>Gets the pictures of its keys, or null when it has none of its own.</summary>
    IReadOnlyList<float>? KeyFrames { get; }
}

/// <summary>Finds the mistakes in the movement of a part that no schema can find.</summary>
internal static class FigureTrackCheck
{
    /// <param name="track">How the part moves.</param>
    /// <param name="tracks">How all parts move in this movement, by name.</param>
    /// <param name="repeats">Whether the movement repeats.</param>
    /// <returns>What is wrong and how to correct it, or null.</returns>
    public static string? FindMistake<TTrack>(TTrack track, IReadOnlyDictionary<string, TTrack> tracks, bool repeats)
        where TTrack : class, IFigureTrack
    {
        if (track.KeyFrames is null == track.Like is null)
        {
            return "It needs either 'keys' or 'like', and not both.";
        }

        if (track.Like is string like && tracks.GetValueOrDefault(like)?.KeyFrames is null)
        {
            return $"It moves like '{like}', which has no keys of its own in this movement.";
        }

        if (track.FramesLater is not null && !repeats)
        {
            return "'framesLater' works only in a movement that repeats.";
        }

        if (track.KeyFrames is not IReadOnlyList<float> frames)
        {
            return null;
        }

        return frames.Count == 0 ? "It has no keys. Add at least one, or remove the part."
            : frames.Zip(frames.Skip(1)).Any(pair => pair.Second <= pair.First) ? "Its keys must be in their order."
            : null;
    }
}
