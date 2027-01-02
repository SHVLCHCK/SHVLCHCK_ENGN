// 270101_code
// 270101_documentation
using System.Collections.Concurrent;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary.Coloring;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>
/// Shows new colors at once, by changing them in the finished picture, which comes very close. Then it draws the picture from its recipe, beside
/// the program, and shows that instead. While one drawing is made, others wait, and then only the newest colors count.
/// </summary>
/// <param name="shown">The large picture, which gets the new colors.</param>
internal sealed class ColorPreview(ChosenPicture shown)
{
    private BackgroundWork<PictureContents>? drawing;

    /// <summary>The files of the library, from which the quick colors are made.</summary>
    private PictureContents? first;

    /// <summary>What is known about the colors of each movement or piece that was shown.</summary>
    private ConcurrentDictionary<string, QuickRecolor> looks = [];

    /// <summary>The colors that show now, or null for those of the library, and those that are drawn now.</summary>
    private RecipeColors? shownColors;
    private RecipeColors? drawnColors;

    /// <summary>What is wrong with the colors, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>Whether the picture with the newest colors still has to be drawn from its recipe.</summary>
    public bool IsDrawing => drawing is not null;

    /// <summary>Whether what shows comes from the recipe, and not only close to it.</summary>
    public bool IsExact { get; private set; } = true;

    /// <summary>Begins with another picture, which shows the colors of the library.</summary>
    public void Restart()
    {
        drawing = null;
        first = null;
        looks = [];
        shownColors = null;
        IsExact = true;
        Problem = null;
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
        drawing = null;

        // Somebody has changed the colors meanwhile, so this drawing is too old.
        if (!drawnColors!.Equals(shownColors))
        {
            return;
        }

        Problem = problem;
        IsExact = true;

        if (contents is not null)
        {
            shown.ShowAgain(contents, recolor: null);
        }
    }

    /// <summary>Shows the newest colors, and begins to draw the picture with them.</summary>
    /// <param name="draft">The new colors.</param>
    /// <param name="isDragging">Whether somebody still drags through the colors.</param>
    public void Step(ColorDraft draft, bool isDragging)
    {
        if (first is null)
        {
            return;
        }

        RecipeColors colors = draft.Colors;

        // While the last colors are on their way, the next ones wait for a step or two.
        if (!shown.IsChangingImage && !colors.Equals(shownColors ?? draft.First))
        {
            ShowQuickly(draft, colors);
        }

        if (!IsExact && !isDragging && drawing is null && colors.Equals(shownColors))
        {
            drawnColors = colors;
            drawing = new BackgroundWork<PictureContents>(() =>
            {
                using GameData drawn = draft.Recolor.DrawData(colors);
                return PictureContents.Read(drawn, draft.Picture);
            });
        }
    }

    public void Wait()
    {
        drawing?.Wait();
    }

    private void ShowQuickly(ColorDraft draft, RecipeColors colors)
    {
        ConcurrentDictionary<string, QuickRecolor> known = looks;
        shownColors = colors;
        IsExact = !colors.IsChanged;
        Problem = null;
        shown.ShowAgain(first!, colors.IsChanged ? Recolor : null);

        Image Recolor(Image image, string? part)
        {
            return known.GetOrAdd(part ?? "", _ => new QuickRecolor(image, draft.First)).Draw(colors);
        }
    }
}
