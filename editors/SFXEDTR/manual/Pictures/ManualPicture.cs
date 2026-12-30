// 261229_code
// 261229_documentation
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>A picture or an animation of the manual, and how it is taken.</summary>
/// <param name="File">The name of the file, such as "Library.png".</param>
/// <param name="Take">Takes it with a fresh editor.</param>
internal sealed record ManualPicture(string File, Func<Studio, byte[]> Take)
{
    /// <summary>All of them, apart from those of the walkthroughs.</summary>
    public static IReadOnlyList<ManualPicture> All { get; } = [.. EditorPictures.All, .. PartPictures.All, .. ThemePictures.All];

    public static ManualPicture Still(string name, Func<Studio, Pixels> take)
    {
        return new ManualPicture($"{name}.png", studio => PngFile.Write(take(studio)));
    }

    public static ManualPicture Moving(string name, Func<Studio, IReadOnlyList<Shot>> record)
    {
        return new ManualPicture($"{name}.gif", studio => GifFile.Write(record(studio)));
    }

    /// <summary>Puts the views of several effects side by side.</summary>
    /// <param name="studio">The editor.</param>
    /// <param name="columns">How many are beside each other.</param>
    /// <param name="share">How large each one is compared with the window.</param>
    /// <param name="moments">The effects, and at which moment each one is seen.</param>
    public static Pixels ArrangeViews(Studio studio, int columns, float share, params Moment[] moments)
    {
        List<Pixels> pictures = [];

        foreach (Moment moment in moments)
        {
            studio.Open(moment.Effect);

            if (moment.Backdrop is BackdropKind backdrop)
            {
                studio.ChooseBackdrop(backdrop);
            }

            if (moment.Style is ArtStyleName style)
            {
                studio.ChooseStyle(style);
            }

            studio.PutMouseAway();
            studio.PlayAgain(moment.Steps);
            pictures.Add(studio.Look().Cut(studio.ViewAboveNote).Shrink(share));
        }

        return Sheet.Arrange(pictures, columns);
    }
}

/// <summary>An effect at a moment at which one sees what it does.</summary>
/// <param name="Effect">Its file, such as "sounds/cave".</param>
/// <param name="Steps">How many steps after its beginning. 60 steps are one second.</param>
/// <param name="Backdrop">What is behind it, or null for the usual one.</param>
/// <param name="Style">The art style, or null for its own.</param>
internal sealed record Moment(string Effect, int Steps, BackdropKind? Backdrop = null, ArtStyleName? Style = null);
