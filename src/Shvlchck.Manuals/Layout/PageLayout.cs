// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Manuals;

/// <summary>What a box on the page is for.</summary>
internal enum BoxKind
{
    /// <summary>A line across the page, or between two rows of a table.</summary>
    Line,

    /// <summary>What is behind code.</summary>
    CodeBack,

    /// <summary>The bar beside a quote.</summary>
    QuoteBar,

    /// <summary>The dot of a point in a list. Fonts of games often have no such sign.</summary>
    Dot,
}

/// <summary>A rectangle on the page. Y points down from the top of the page.</summary>
internal readonly record struct PageArea(float Left, float Top, float Width, float Height)
{
    public float Right => Left + Width;

    public float Bottom => Top + Height;

    public bool Contains(Vector2 place)
    {
        return place.X >= Left && place.X < Right && place.Y >= Top && place.Y < Bottom;
    }
}

/// <summary>A piece of a line with one look.</summary>
/// <param name="Content">The words.</param>
/// <param name="Look">How they look.</param>
/// <param name="Area">Where they are.</param>
/// <param name="Link">The number of the link that they belong to, or -1.</param>
internal readonly record struct PageText(string Content, TextLook Look, PageArea Area, int Link);

internal readonly record struct PageBox(BoxKind Kind, PageArea Area);

/// <summary>A picture on the page.</summary>
/// <param name="File">The .md file that has it, from which its path begins.</param>
/// <param name="Picture">The picture.</param>
/// <param name="Area">Where it is.</param>
/// <param name="Link">The number of the link that it belongs to, or -1.</param>
internal readonly record struct PagePicture(ManualPage File, PictureText Picture, PageArea Area, int Link);

/// <summary>A link on the page. It has several areas when it goes on in the next line.</summary>
internal sealed record PageLink(ManualGoal Goal, PageArea[] Areas)
{
    public float Top => Areas[0].Top;

    public float Bottom => Areas[^1].Bottom;
}

/// <summary>A finished page: every piece with its place. It has any height, and what shows it scrolls.</summary>
/// <remarks>The pieces are arrays, because going through an interface makes garbage in each picture.</remarks>
/// <param name="Texts">The texts, from top to bottom.</param>
/// <param name="Boxes">The boxes, which are behind the texts.</param>
/// <param name="Pictures">The pictures.</param>
/// <param name="Links">The links, in the order in which somebody reads them.</param>
/// <param name="HeadingTops">Where each heading is, by its name.</param>
/// <param name="Height">The height of everything.</param>
internal sealed record PageLayout(
    PageText[] Texts,
    PageBox[] Boxes,
    PagePicture[] Pictures,
    PageLink[] Links,
    IReadOnlyDictionary<string, float> HeadingTops,
    float Height);
