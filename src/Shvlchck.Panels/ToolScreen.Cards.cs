// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Panels;

/// <summary>How cards with pictures stand in the room that there is. <see cref="ToolScreen.MeasureCards"/> finds it.</summary>
/// <param name="Columns">How many cards are beside each other.</param>
/// <param name="Width">The width of a card, in units.</param>
/// <param name="PictureHeight">The height of the picture on it, in units.</param>
public readonly record struct CardSizes(int Columns, float Width, float PictureHeight);

/// <summary>A card that <see cref="ToolScreen.Card"/> put on the screen. The program draws the picture on it.</summary>
/// <param name="Control">What the player does with it, and where it is.</param>
/// <param name="Picture">The room for the picture, in pixels.</param>
/// <param name="Texts">The room for the two lines below it, in pixels.</param>
/// <param name="IsVisible">Whether at least a part of it is in sight. A picture that nobody sees does not have to be drawn.</param>
public readonly record struct ShownCard(OwnControl Control, ScreenArea Picture, ScreenArea Texts, bool IsVisible);

/// <content>Cards with pictures, such as in the library of an editor.</content>
public sealed partial class ToolScreen
{
    /// <summary>The height of the two lines below a picture, in units.</summary>
    private const float CardTextHeight = 56f;

    private const float CardPadding = 8f;

    /// <summary>The thickness of the line around the chosen card, in units.</summary>
    private const float ChosenCardLine = 2f;

    /// <summary>Finds out how many cards fit beside each other, and how large they get. They fill the whole width of the area.</summary>
    /// <param name="leastWidth">How narrow a card can get before there are fewer beside each other, in units.</param>
    /// <param name="pictureShape">The height of a picture as a part of its width.</param>
    /// <returns>The sizes, for <see cref="Card"/>.</returns>
    public CardSizes MeasureCards(float leastWidth, float pictureShape)
    {
        NumberCheck.ThrowIfNotAboveZero(leastWidth, nameof(leastWidth));
        NumberCheck.ThrowIfNotAboveZero(pictureShape, nameof(pictureShape));
        float spacing = Style.Sizes.Spacing;
        float free = GetFreeWidth();
        int columns = Math.Max(1, (int)((free + spacing) / (leastWidth + spacing)));
        float width = MathF.Max(1f, MathF.Floor((free - (spacing * (columns - 1))) / columns));
        return new CardSizes(columns, width, MathF.Max(0f, (width - (2f * CardPadding)) * pictureShape));
    }

    /// <summary>Adds a card with a name and a line below its picture. It works like a button, with the mouse and the keyboard.</summary>
    /// <param name="name">Its name. Everything from <c>##</c> on is not shown.</param>
    /// <param name="note">The second line.</param>
    /// <param name="index">The place of the card among all of them, from 0 on. It decides where a new row begins.</param>
    /// <param name="sizes">The sizes of all cards.</param>
    /// <param name="isChosen">Whether it is the one that the rest of the page is about.</param>
    /// <returns>Where the picture belongs, and what the player does with the card. Draw the picture with <see cref="PaintSprite"/>.</returns>
    public ShownCard Card(string name, string note, int index, CardSizes sizes, bool isChosen = false)
    {
        ArgumentNullException.ThrowIfNull(note);

        if (index % sizes.Columns != 0)
        {
            SameLine();
        }

        OwnControl control = AddOwnControl(name, sizes.Width, sizes.PictureHeight + CardTextHeight + (2f * CardPadding));
        ScreenArea inner = control.Area.Shrink(CardPadding * Scale);

        if (inner.IsEmpty || control.Area.Intersect(painter.Clip).IsEmpty)
        {
            return new ShownCard(control, default, default, IsVisible: false);
        }

        PaintCardBox(control, isChosen);
        float pictureHeight = MathF.Min(inner.Height, sizes.PictureHeight * inner.Width / MathF.Max(1f, sizes.Width - (2f * CardPadding)));
        ScreenArea picture = inner with { Height = pictureHeight };
        ScreenArea texts = ScreenArea.FromSides(inner.Left, MathF.Min(inner.Bottom, picture.Bottom + (CardPadding * Scale)), inner.Right, inner.Bottom);
        Vector2 textPlace = new(texts.Left, texts.Top);
        PaintText(FindShownName(name), textPlace);
        PaintText(note, textPlace + new Vector2(0f, CardTextHeight / 2f * Scale), Style.Colors.FaintText);
        return new ShownCard(control, picture, texts, IsVisible: true);
    }

    private void PaintCardBox(in OwnControl control, bool isChosen)
    {
        PanelColors colors = Style.Colors;
        Color fill = control.IsHeld ? colors.Pressed : control.IsHovered ? colors.Hovered : colors.Button;

        if (isChosen)
        {
            PaintBox(control.Area, colors.On, hasRoundCorners: true);
            PaintBox(control.Area.Shrink(ChosenCardLine * Scale), fill, hasRoundCorners: true);
        }
        else
        {
            PaintBox(control.Area, fill, hasRoundCorners: true);
        }
    }
}
