// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Panels;

/// <summary>The fonts, shapes and sizes of a program for one scale, all in whole pixels.</summary>
internal sealed class ToolLook : IDisposable
{
    private readonly PanelStyle style;
    private readonly Font normal;
    private readonly Font bold;
    private readonly Font heading;

    public ToolLook(PanelStyle style, GameData data, GraphicsDevice? graphics, float scale)
    {
        this.style = style;
        Scale = scale;
        TextHeight = ToPixels(style.Sizes.TextHeight);
        HeadingHeight = ToPixels(style.Sizes.HeadingHeight);
        normal = Font.LoadTrueType(data, style.Fonts.Normal, TextHeight, graphics);
        bold = Font.LoadTrueType(data, style.Fonts.Bold, TextHeight, graphics);
        heading = Font.LoadTrueType(data, style.Fonts.Bold, HeadingHeight, graphics);
        ControlHeight = Math.Max(ToPixels(style.Sizes.ControlHeight), TextHeight);
        Shapes = new Shapes(graphics, new ShapeSizes(
            ToPixels(style.Sizes.CornerRadius),
            style.Sizes.LineWidth > 0f ? Math.Max(1, ToPixels(style.Sizes.LineWidth)) : 0,
            Math.Max(1, ToPixels(style.Sizes.FocusWidth)),
            ControlHeight / 2,
            TextHeight * 3 / 4));
    }

    /// <summary>How many pixels one unit of the sizes is.</summary>
    public float Scale { get; }

    public int TextHeight { get; }

    public int HeadingHeight { get; }

    public int ControlHeight { get; }

    public Shapes Shapes { get; }

    public PanelColors Colors => style.Colors;

    public int Padding => ToPixels(style.Sizes.ControlPadding);

    public int Spacing => ToPixels(style.Sizes.Spacing);

    public int AreaPadding => ToPixels(style.Sizes.AreaPadding);

    public int BorderWidth => ToPixels(style.Sizes.BorderWidth);

    public int ScrollBarWidth => ToPixels(style.Sizes.ScrollBarWidth);

    public int NumberWidth => ToPixels(style.Sizes.NumberWidth);

    public int QuestionWidth => ToPixels(style.Sizes.QuestionWidth);

    public float NamePart => style.Sizes.NamePart;

    public int ToPixels(float units)
    {
        return (int)MathF.Round(units * Scale);
    }

    public Font FindFont(Lettering lettering)
    {
        return lettering switch
        {
            Lettering.Bold => bold,
            Lettering.Heading => heading,
            _ => normal,
        };
    }

    public int FindLineHeight(Lettering lettering)
    {
        return lettering == Lettering.Heading ? HeadingHeight : TextHeight;
    }

    public float MeasureWidth(ReadOnlySpan<char> content, Lettering lettering = Lettering.Normal)
    {
        return FindFont(lettering).MeasureWidth(content, FindLineHeight(lettering));
    }

    /// <summary>Finds the size of a text that starts new lines when it is wider than it may be.</summary>
    public Vector2 MeasureWrapped(string content, float width, Lettering lettering = Lettering.Normal)
    {
        return new Text(FindFont(lettering), content) { LineHeight = FindLineHeight(lettering), WrapWidth = Math.Max(1f, width) }.Measure();
    }

    public void Dispose()
    {
        normal.Dispose();
        bold.Dispose();
        heading.Dispose();
        Shapes.Dispose();
    }
}
