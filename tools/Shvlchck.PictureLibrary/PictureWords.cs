// 270101_code
// 270101_documentation
namespace Shvlchck.PictureLibrary;

/// <summary>The words for the values on a card, as people read them and as they type them for the command.</summary>
public static class PictureWords
{
    /// <summary>Gives the heading for a kind.</summary>
    public static string DescribeAll(PictureKind kind)
    {
        return kind switch
        {
            PictureKind.Person => "People",
            PictureKind.Animal => "Animals and creatures",
            PictureKind.House => "Houses",
            PictureKind.Plant => "Plants",
            PictureKind.Fence => "Fences",
            PictureKind.Thing => "Things",
            PictureKind.Ground => "Ground and walls",
            _ => "Far away",
        };
    }

    /// <summary>Gives the words for a style.</summary>
    public static string Describe(PictureStyle style)
    {
        return style switch
        {
            PictureStyle.PixelArt => "pixel art",
            PictureStyle.Cartoon => "cartoon",
            _ => "realistic",
        };
    }

    /// <summary>Gives the words for a view.</summary>
    public static string Describe(PictureView view)
    {
        return view switch
        {
            PictureView.FromAbove => "from above",
            PictureView.FromTheSide => "from the side",
            _ => "in 3D",
        };
    }

    /// <summary>Gives the words for a size.</summary>
    public static string Describe(PictureSize size)
    {
        return $"{size.Width} x {size.Height}";
    }

    /// <summary>Gives the one word with which a command asks for a value, such as <c>pixel-art</c> or <c>far-away</c>.</summary>
    /// <param name="value">A kind, a theme, a style or a view.</param>
    public static string GetCommandWord(Enum value)
    {
        return value switch
        {
            PictureView view => Describe(view).Replace(' ', '-').ToLowerInvariant(),
            PictureStyle style => Describe(style).Replace(' ', '-'),
            PictureKind.FarAway => "far-away",
            _ => value.ToString().ToLowerInvariant(),
        };
    }
}
