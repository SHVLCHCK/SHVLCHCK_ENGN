// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>Finds the place and the size of a picture in the room that there is, and draws it there.</summary>
/// <param name="file">The colors, and how much larger a picture can get.</param>
internal sealed class PicturePainter(EditorFile file)
{
    /// <summary>The empty room around a picture, in units.</summary>
    private const float Margin = 6f;

    /// <summary>The room between a picture and the person beside it, in pixels of the picture.</summary>
    private const float GapToPerson = 8f;

    /// <summary>Draws the picture of a card.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="card">What is known about the picture.</param>
    /// <param name="shown">The picture, or null while it is read.</param>
    /// <param name="place">The room for it, in pixels.</param>
    public void PaintOnCard(ToolScreen screen, PictureCard card, ShownPicture? shown, ScreenArea place)
    {
        Paint(screen, card, shown, person: null, place, file.MostTimesOnCard);
    }

    /// <summary>Draws the large picture.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="card">What is known about the picture.</param>
    /// <param name="shown">The picture, or null while it is read.</param>
    /// <param name="person">Who stands beside it, or null for nobody.</param>
    /// <param name="place">The room for it, in pixels.</param>
    public void PaintLarge(ToolScreen screen, PictureCard card, ShownPicture? shown, ShownPicture? person, ScreenArea place)
    {
        Paint(screen, card, shown, person, place, file.MostTimesChosen);
    }

    /// <summary>Shows the large picture in the middle of a page that has fields and buttons below it.</summary>
    /// <param name="screen">The screen, in the area for the picture.</param>
    /// <param name="card">What is known about the picture.</param>
    /// <param name="shown">The picture, or null while it is read.</param>
    /// <param name="person">Who stands beside it, or null for nobody.</param>
    public void ShowLarge(ToolScreen screen, PictureCard card, ShownPicture? shown, ShownPicture? person)
    {
        float width = screen.GetFreeWidth();

        if (width > 0f)
        {
            // A wide window has room for more, but what is below has to stay in sight.
            float most = MathF.Max(file.LeastAreaWidth, screen.GetFreeHeight() - file.SavingHeight);
            float height = MathF.Min(most, width * file.ChosenPictureShape);
            OwnControl place = screen.AddOwnControl("large picture", height / file.ChosenPictureShape, height);
            PaintLarge(screen, card, shown, person, place.Area);
        }
    }

    /// <summary>Finds how many pixels of the screen one pixel of a picture gets.</summary>
    /// <param name="size">The size of the picture.</param>
    /// <param name="room">The room for it, in pixels of the screen.</param>
    /// <param name="isPixelArt">Whether it is enlarged only by whole numbers.</param>
    /// <param name="most">The most that it may be.</param>
    public static float FindScale(Vector2 size, Vector2 room, bool isPixelArt, float most)
    {
        float scale = MathF.Min(most, MathF.Min(room.X / size.X, room.Y / size.Y));
        return isPixelArt && scale >= 1f ? MathF.Floor(scale) : scale;
    }

    private void Paint(ToolScreen screen, PictureCard card, ShownPicture? shown, ShownPicture? person, ScreenArea place, int mostTimes)
    {
        screen.PaintBox(place, file.FindBackground(card));

        if (shown is null)
        {
            return;
        }

        if (shown.FillsPlace)
        {
            PaintSprite(screen, shown, 1f, new Vector2(place.Left, place.Top), new Vector2(place.Width, place.Height));
            return;
        }

        ScreenArea room = place.Shrink(Margin * screen.Scale);

        if (room.IsEmpty)
        {
            return;
        }

        float personTimes = person is null ? 0f : (shown.PixelsPerTile ?? 1f) / (person.PixelsPerTile ?? 1f);
        Vector2 personSize = person is null ? Vector2.Zero : person.Size * personTimes;
        float personGround = person is null ? 0f : person.Ground * personTimes;
        float above = MathF.Max(shown.Ground, personGround);
        float below = MathF.Max(shown.Size.Y - shown.Ground, personSize.Y - personGround);
        Vector2 whole = new(shown.Size.X + (person is null ? 0f : GapToPerson + personSize.X), above + below);

        float most = shown.IsPixelArt ? MathF.Max(1f, MathF.Round(mostTimes * screen.Scale)) : file.MostTimesSmooth * screen.Scale;
        float scale = FindScale(whole, new Vector2(room.Width, room.Height), shown.IsPixelArt, most);

        // Whole pixels of the screen, or the dots of pixel art would get different sizes.
        Vector2 corner = Round(room.Center - (whole * scale / 2f));
        PaintSprite(screen, shown, scale, corner + Round(new Vector2(0f, (above - shown.Ground) * scale)), shown.Size * scale);

        if (person is not null)
        {
            Vector2 way = new Vector2(shown.Size.X + GapToPerson, above - personGround) * scale;
            PaintSprite(screen, person, scale * personTimes, corner + Round(way), personSize * scale);
        }
    }

    private static void PaintSprite(ToolScreen screen, ShownPicture shown, float scale, Vector2 corner, Vector2 size)
    {
        screen.PaintSprite(shown.GetSprite(scale) with { Position = new Vector3(corner + (size / 2f), 0f), Size = size });
    }

    private static Vector2 Round(Vector2 place)
    {
        return new Vector2(MathF.Round(place.X), MathF.Round(place.Y));
    }
}
