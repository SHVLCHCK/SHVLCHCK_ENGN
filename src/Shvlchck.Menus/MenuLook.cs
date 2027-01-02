// 270102_code
// 270102_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Menus;

/// <summary>
/// A look of its own for the menus of a game: raised panels and rows, a heading of raised letters, a sign beside the line that is chosen, and letters with an
/// outline. It is a part of a <see cref="MenuStyle"/>. Everything that is left out looks as plain as without it.
/// </summary>
/// <remarks>Create the painter with <see cref="MenuPainter.Load"/>, which reads the signs and letters too. All lengths are in the unit of the menus.</remarks>
public sealed record MenuLook
{
    /// <summary>Gets the line around all letters, or null for none.</summary>
    [DataValue("The line around all letters, which makes them readable on a picture.")]
    public MenuOutline? Outline { get; init; }

    /// <summary>Gets the heading of raised letters, or null for the font.</summary>
    [DataValue("The heading of raised letters. A heading with something for which there is no letter is written with the font.")]
    public MenuHeading? Heading { get; init; }

    /// <summary>Gets the panel behind a menu or a page, from the back to the front, or null for none.</summary>
    [DataValue("The panel behind a menu or a page, from the back to the front, such as a shadow, a stone and a rim.")]
    public IReadOnlyList<RaisedPart>? Panel { get; init; }

    /// <summary>Gets how much larger the panel is than what is on it, or null for 24.</summary>
    [DataValue("How much larger the panel is to each side than what is on it. Left out, it is 24.", Minimum = 0, Maximum = 1000)]
    public float? PanelMargin { get; init; }

    /// <summary>Gets what is behind each line of a menu and each button of a page, or null for nothing.</summary>
    [DataValue("What is behind each line of a menu and behind each button of a page. Left out, there is nothing.")]
    public IReadOnlyList<RaisedPart>? Row { get; init; }

    /// <summary>Gets what is behind the chosen line, or null for a box in the color of the style.</summary>
    [DataValue("What is behind the chosen line. Left out, it is a box in 'selectedRowColor'.")]
    public IReadOnlyList<RaisedPart>? SelectedRow { get; init; }

    /// <summary>Gets the sign at the left end of the chosen line, or null for none.</summary>
    [DataValue("The sign at the left end of the chosen line, in the middle of 'rowMargin'.")]
    public MenuMark? Mark { get; init; }

    /// <summary>Gets the part of a slider that is still free, or null for a box.</summary>
    [DataValue("The part of a slider that is still free. Left out, it is a box in the color of the slider.")]
    public IReadOnlyList<RaisedPart>? SliderEmpty { get; init; }

    /// <summary>Gets the part of a slider that shows the value, or null for a box.</summary>
    [DataValue("The part of a slider that shows the value. Left out, it is a box in the color of the slider.")]
    public IReadOnlyList<RaisedPart>? SliderFull { get; init; }
}

/// <summary>The line around the letters of a menu, for data files.</summary>
public sealed record MenuOutline
{
    /// <summary>Gets its color.</summary>
    [DataValue("Its color.")]
    public required Color Color { get; init; }

    /// <summary>Gets how wide it is, as a part of the height of a line.</summary>
    [DataValue("How wide it is, as a part of the height of a line.", Minimum = 0, Maximum = Text.WidestOutline)]
    public required float Width { get; init; }
}

/// <summary>The headings of menus in raised letters, for data files.</summary>
public sealed record MenuHeading
{
    /// <summary>Gets the name of the file with the letters.</summary>
    [DataValue("The file with the letters, in the format of 'raised-letters'.", FileExtension = ".json")]
    public required string Letters { get; init; }

    /// <summary>Gets how the words look.</summary>
    [DataValue("How the words look.")]
    public required RaisedWords Words { get; init; }

    /// <summary>Gets how high a capital letter is, as a part of the height of a line of the heading, or null for 0.7.</summary>
    [DataValue("How high a capital letter is, as a part of the height of a line of the heading. Left out, it is 0.7.", Minimum = 0.1, Maximum = 1)]
    public float? HeightShare { get; init; }
}

/// <summary>The sign beside the chosen line of a menu, for data files.</summary>
public sealed record MenuMark
{
    /// <summary>Gets the name of the file with the sign.</summary>
    [DataValue("The file with the sign, in the format of 'signs'.", FileExtension = ".json")]
    public required string File { get; init; }

    /// <summary>Gets the name of the sign.</summary>
    [DataValue("The name of the sign in the file.")]
    public required string Sign { get; init; }

    /// <summary>Gets how large it is.</summary>
    [DataValue("How wide and high it is.", Minimum = 1, Maximum = 1000)]
    public required float Size { get; init; }

    /// <summary>Gets what it is made of, from the back to the front.</summary>
    [DataValue("What it is made of, from the back to the front. Parts with the shape 'sign' have the form of the sign.")]
    public required IReadOnlyList<RaisedPart> Parts { get; init; }
}
