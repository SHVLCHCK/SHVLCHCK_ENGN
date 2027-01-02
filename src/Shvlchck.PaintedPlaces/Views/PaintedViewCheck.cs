// 270102_code
// 270102_documentation
using Shvlchck.Graphics;

namespace Shvlchck.PaintedPlaces;

/// <summary>Finds what does not fit together in a file with one painting, with the names that lead to it in the file.</summary>
/// <param name="file">The file.</param>
/// <param name="sizes">The sizes of all pictures that the file names.</param>
internal sealed class PaintedViewCheck(PaintedViewFile file, IReadOnlyDictionary<string, (int Width, int Height)> sizes)
{
    /// <summary>Each of them draws the whole painting once more.</summary>
    public const int MostDepths = 4;
    private const float Nearly = 0.0001f;

    private readonly float round = file.SecondsOfRound ?? ViewRound.UsualSeconds;

    public IEnumerable<(string Path, string Message)> FindMistakes()
    {
        return CheckArea("focus", file.Focus)
            .Concat(CheckMotion())
            .Concat(CheckLook(file.Look))
            .Concat(CheckDepths())
            .Concat((file.Things ?? []).SelectMany((thing, index) => CheckThing($"things[{index}]", thing)))
            .Concat((file.Air ?? []).SelectMany((air, index) => CheckArea($"air[{index}].from", air.From)));
    }

    private static IEnumerable<(string Path, string Message)> CheckArea(string path, ViewArea area)
    {
        if (area.Right < area.Left)
        {
            yield return ($"{path}.right", "The right side is left of the left one. Exchange them.");
        }

        if (area.Bottom < area.Top)
        {
            yield return ($"{path}.bottom", "The lower side is above the upper one. Exchange them.");
        }
    }

    private static IEnumerable<(string Path, string Message)> CheckLook(DeepPictureLook? look)
    {
        return CheckCount("look.fogs", "fogs", look?.Fogs?.Count ?? 0, DeepPictureLook.MostFogs)
            .Concat(CheckCount("look.lights", "lights", look?.Lights?.Count ?? 0, DeepPictureLook.MostLights))
            .Concat(CheckCount("look.floats", "parts that float", look?.Floats?.Count ?? 0, DeepPictureLook.MostFloats));
    }

    private static IEnumerable<(string Path, string Message)> CheckCount(string path, string what, int count, int most)
    {
        if (count > most)
        {
            yield return (path, $"There are {count} {what}, but a painting can have at most {most}.");
        }
    }

    /// <summary>The view must never show what is beside the painting, and near things are moved farther than the view.</summary>
    private IEnumerable<(string Path, string Message)> CheckMotion()
    {
        ViewMotion motion = file.Motion;
        float room = (1f - (1f / motion.Zoom)) / 2f;
        float needed = ViewAim.FindRoom(motion);

        if (needed > room + Nearly)
        {
            float zoom = 1f / MathF.Max(1f - (2f * needed), 0.01f);
            yield return (
                "motion.zoom",
                FormattableString.Invariant($"The view would move past the edge of the painting. Make 'zoom' at least {MathF.Ceiling(zoom * 1000f) / 1000f:0.###}, or 'way', 'follow' or 'depth' smaller."));
        }

        if ((motion.Way + motion.Follow) * motion.Depth > DeepPicture.MostShift)
        {
            yield return (
                "motion.depth",
                FormattableString.Invariant($"Near things would move too far against far ones. Keep ('way' + 'follow') * 'depth' at {DeepPicture.MostShift:0.###} or less."));
        }
    }

    private IEnumerable<(string Path, string Message)> CheckDepths()
    {
        int count = (file.Things ?? []).Select(thing => thing.Depth).Where(depth => depth < 1f).Distinct().Count();

        if (count > MostDepths)
        {
            yield return ("things", $"The things have {count} different depths, but there can be {MostDepths}. Give some of them the same one.");
        }
    }

    private IEnumerable<(string Path, string Message)> CheckThing(string path, ViewThing thing)
    {
        if (thing.Frames is { Count: 0 })
        {
            yield return ($"{path}.frames", "The thing has no frames. Add one, or leave out 'frames' for the whole file.");
        }

        if (thing.Frames is { Count: > 1 } && thing.Opens is null)
        {
            yield return ($"{path}.frames", "The thing has several frames, which are its way from shut to open. Say with 'opens' when it is open.");
        }

        if (thing.Breaks is not null && thing.Frames is { Count: > 1 })
        {
            yield return ($"{path}.breaks", "A thing that breaks can have only one frame. Put what opens into a thing of its own.");
        }

        foreach ((string Path, string Message) mistake in CheckFrames(path, thing)
            .Concat(CheckMoments($"{path}.opens", thing.Opens))
            .Concat(CheckMoments($"{path}.breaks.whole", thing.Breaks?.Whole)))
        {
            yield return mistake;
        }
    }

    private IEnumerable<(string Path, string Message)> CheckFrames(string path, ViewThing thing)
    {
        IReadOnlyList<PicturePart> frames = thing.Frames ?? [];
        (int width, int height) = sizes[thing.File];

        for (int index = 0; index < frames.Count; index++)
        {
            PicturePart part = frames[index];

            if (part.X + part.Width > width || part.Y + part.Height > height)
            {
                yield return ($"{path}.frames[{index}]", $"This part is not inside '{thing.File}', which is {width} pixels wide and {height} high.");
            }
            else if (part.Width != frames[0].Width || part.Height != frames[0].Height)
            {
                yield return ($"{path}.frames[{index}]", "This part has another size than the first one. Give all of them the same size.");
            }
        }
    }

    private IEnumerable<(string Path, string Message)> CheckMoments(string path, IReadOnlyList<ViewMoment>? moments)
    {
        for (int index = 0; index < (moments?.Count ?? 0); index++)
        {
            ViewMoment moment = moments![index];

            if (moment.Until - moment.From < moment.Seconds * 2f)
            {
                yield return ($"{path}[{index}]", "It has no time to come and to go. 'until' has to be at least twice 'seconds' after 'from'.");
            }
            else if (moment.Until > round)
            {
                yield return ($"{path}[{index}].until", FormattableString.Invariant($"The round is over after {round:0.##} seconds. End before that, or make 'secondsOfRound' longer."));
            }
        }
    }
}
