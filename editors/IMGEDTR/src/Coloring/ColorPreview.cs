// 270101_code
// 270101_documentation
using System.Diagnostics;
using Shvlchck.Core;
using Shvlchck.PictureLibrary.Coloring;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>
/// Draws a picture again whenever its colors change, beside the program. While one drawing is made, others wait, and then only the newest colors
/// count.
/// </summary>
/// <param name="shown">The large picture, which gets what was drawn.</param>
internal sealed class ColorPreview(ChosenPicture shown)
{
    /// <summary>A picture that takes longer is drawn only when somebody lets go of the mouse.</summary>
    private static readonly TimeSpan MostWhileDragging = TimeSpan.FromSeconds(0.25);

    private BackgroundWork<PictureContents>? drawing;
    private long startTime;
    private TimeSpan lastDuration;

    /// <summary>The files of the library, which show the first colors without drawing anything.</summary>
    private PictureContents? first;

    /// <summary>The colors that show now, and those that are drawn now.</summary>
    private RecipeColors? shownColors;
    private RecipeColors? drawnColors;

    /// <summary>What is wrong with the colors, or null.</summary>
    public string? Problem { get; private set; }

    public bool IsDrawing => drawing is not null;

    /// <summary>Begins with another picture, which shows the colors of the library.</summary>
    public void Restart()
    {
        drawing = null;
        first = null;
        shownColors = null;
        lastDuration = TimeSpan.Zero;
        Problem = null;
    }

    /// <summary>Says whether the large picture has other colors than these.</summary>
    public bool IsBehind(RecipeColors colors)
    {
        return shownColors is null ? colors.IsChanged : !shownColors.Equals(colors);
    }

    /// <summary>Takes over what was drawn. Call it before the page is described.</summary>
    public void TakeOver()
    {
        first ??= shown.Contents;

        if (drawing is not { IsFinished: true })
        {
            return;
        }

        PictureContents? contents = drawing.Take(out string? problem);
        Problem = problem;
        drawing = null;
        shownColors = drawnColors;
        lastDuration = Stopwatch.GetElapsedTime(startTime);

        if (contents is not null)
        {
            shown.ShowAgain(contents);
        }
    }

    /// <summary>Begins to draw when the colors are not those that show.</summary>
    /// <param name="draft">The new colors.</param>
    /// <param name="isDragging">Whether somebody still drags through the colors.</param>
    public void Step(ColorDraft draft, bool isDragging)
    {
        RecipeColors colors = draft.Colors;

        if (first is null || drawing is not null || !IsBehind(colors) || (isDragging && lastDuration > MostWhileDragging))
        {
            return;
        }

        if (!colors.IsChanged)
        {
            shownColors = colors;
            Problem = null;
            shown.ShowAgain(first);
            return;
        }

        drawnColors = colors;
        startTime = Stopwatch.GetTimestamp();
        drawing = new BackgroundWork<PictureContents>(() =>
        {
            using GameData drawn = draft.Recolor.DrawData(colors);
            return PictureContents.Read(drawn, draft.Picture);
        });
    }

    public void Wait()
    {
        drawing?.Wait();
    }
}
