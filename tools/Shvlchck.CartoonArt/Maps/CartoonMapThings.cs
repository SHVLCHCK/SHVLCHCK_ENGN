// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CartoonArt.Maps;

/// <summary>One finished picture for a map.</summary>
/// <param name="Image">The picture. Its middle is above the middle of the tiles that the thing covers.</param>
/// <param name="Below">How many pixels of it are below these tiles.</param>
/// <param name="Thing">What the file says about it.</param>
internal sealed record CartoonMapPicture(Image Image, int Below, CartoonMapThing Thing);

/// <summary>Draws the things of a <see cref="CartoonMapThingsFile"/>.</summary>
internal static class CartoonMapThings
{
    /// <summary>A shadow of a round thing on the ground is wider than the thing by at most this much.</summary>
    private const float ShadowStretch = 1.3f;

    /// <summary>Draws everything in a file.</summary>
    /// <param name="recipe">The folder with the file and with <c>colors.json</c>.</param>
    /// <returns>The pictures, each under its role.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file has a mistake.</exception>
    public static IReadOnlyDictionary<string, CartoonMapPicture> Draw(GameData recipe)
    {
        CartoonColorsFile colors = recipe.Read(CartoonColorsFile.FileName, CartoonColorsFile.Format);
        CartoonMapThingsFile file = recipe.Read(CartoonMapThingsFile.FileName, CartoonMapThingsFile.Format);

        try
        {
            Dictionary<string, CartoonMapPicture> pictures = (file.Things ?? new Dictionary<string, CartoonMapThing>()).ToDictionary(
                thing => thing.Key, thing => Draw(thing.Value, new CartoonMapParts(file.Parts, colors)));

            foreach ((string role, CartoonMapPicture piece) in file.Row is null ? [] : CartoonMapRows.Draw(file.Row, file.Parts, colors))
            {
                pictures.Add(role, piece);
            }

            return pictures.Count > 0 ? pictures : throw new CartoonFileException("It needs 'things' or 'row'.");
        }
        catch (CartoonFileException exception)
        {
            throw new ShvlchckException(CartoonFigure.ErrorCode, $"{CartoonMapThingsFile.FileName}: {exception.Message}");
        }
    }

    /// <summary>Puts the shadow, the line around a thing and the thing itself over each other, and cuts off what is empty.</summary>
    /// <param name="shadow">The shadow.</param>
    /// <param name="line">The dark shape.</param>
    /// <param name="inside">The thing.</param>
    /// <param name="thing">What the file says about it.</param>
    public static CartoonMapPicture Finish(CartoonPicture shadow, CartoonPicture line, CartoonPicture inside, CartoonMapThing thing)
    {
        CartoonPicture all = shadow.Cover(line).Cover(inside).Crop();

        // The map puts the middle of the picture above the middle of the tiles, and the picture must reach down to their lower side.
        int halfWidth = Math.Max(all.HangsX, all.Image.Width - all.HangsX);
        int belowMiddle = all.Image.Height - all.HangsY;
        int tilesBelowMiddle = (thing.TilesDeep ?? 1) * CartoonMapView.PixelsPerTile / 2;
        int height = all.HangsY + Math.Max(belowMiddle, tilesBelowMiddle);
        Image image = new(2 * halfWidth, height);

        for (int y = 0; y < all.Image.Height; y++)
        {
            for (int x = 0; x < all.Image.Width; x++)
            {
                image.SetPixel(x + halfWidth - all.HangsX, y, all.Image.GetPixel(x, y));
            }
        }

        return new CartoonMapPicture(image, Math.Max(belowMiddle - tilesBelowMiddle, 0), thing);
    }

    private static CartoonMapPicture Draw(CartoonMapThing thing, CartoonMapParts parts)
    {
        SolidCartoonPart[] shapes = [.. parts.Create(thing.Parts, Matrix4x4.Identity)];
        CartoonDrawing drawing = new CartoonPainter(CartoonMapView.Look, CartoonMapView.Sight, shapes).Draw(FindWindow(shapes));
        return Finish(drawing.Shadow!, drawing.Line, drawing.Inside, thing);
    }

    /// <summary>Finds the part of the picture with all shapes and their shadows. A quick drawing in small shows where they are.</summary>
    private static PixelWindow FindWindow(SolidCartoonPart[] shapes)
    {
        const int TimesSmaller = 8;
        CartoonLook small = CartoonMapView.Look with
        {
            PixelsPerUnit = CartoonMapView.PixelsPerUnit / TimesSmaller,
            Lines = CartoonMapView.Look.Lines with { Outside = 1f, Inside = 0f },
        };
        CartoonDrawing drawing = new CartoonPainter(small, CartoonMapView.Sight, shapes).Draw(FindLargeWindow(shapes, small.PixelsPerUnit));
        CartoonPicture all = drawing.Shadow!.Cover(drawing.Line).Crop();
        return new PixelWindow(
            (-all.HangsX - 1) * TimesSmaller, (-all.HangsY - 1) * TimesSmaller, (all.Image.Width + 2) * TimesSmaller, (all.Image.Height + 2) * TimesSmaller);
    }

    /// <summary>Finds a part of the picture that is surely large enough, from the balls around the shapes.</summary>
    private static PixelWindow FindLargeWindow(SolidCartoonPart[] shapes, float pixelsPerUnit)
    {
        const int Margin = 4;
        Vector2 least = Vector2.Zero;
        Vector2 most = Vector2.Zero;
        Vector3 towardSun = CartoonMapView.Sight.Ground!.TowardSun;

        foreach (Sphere ball in shapes.Select(shape => shape.Shape.Bounds))
        {
            Hold(ball.Center, ball.Radius);
            Hold(ball.Center - (towardSun * (ball.Center.Y / towardSun.Y)), ball.Radius * ShadowStretch);
        }

        (int left, int top) = ((int)MathF.Floor(least.X) - Margin, (int)MathF.Floor(least.Y) - Margin);
        return new PixelWindow(left, top, (int)MathF.Ceiling(most.X) + Margin - left, (int)MathF.Ceiling(most.Y) + Margin - top);

        void Hold(Vector3 center, float radius)
        {
            Vector2 middle = CartoonMapView.FindOnPicture(center) * pixelsPerUnit;
            least = Vector2.Min(least, middle - new Vector2(radius * pixelsPerUnit));
            most = Vector2.Max(most, middle + new Vector2(radius * pixelsPerUnit));
        }
    }
}

/// <summary>The shapes of a file, ready to be put on tiles.</summary>
/// <param name="parts">What the file says about them.</param>
/// <param name="colors">The colors.</param>
internal sealed class CartoonMapParts(IReadOnlyDictionary<string, CartoonPart> parts, CartoonColorsFile colors)
{
    private readonly CartoonPartBuilder builder = new(colors, staysWhole: false);

    /// <summary>Creates some shapes.</summary>
    /// <param name="names">Their names.</param>
    /// <param name="move">Where they go.</param>
    /// <param name="tile">The tile on which they are, so that two stones on different tiles have a line between them.</param>
    /// <exception cref="CartoonFileException">Thrown when one is missing or has a mistake.</exception>
    public IEnumerable<SolidCartoonPart> Create(IEnumerable<string> names, Matrix4x4 move, string tile = "")
    {
        foreach (string name in names)
        {
            CartoonPart part = parts.GetValueOrDefault(name) ?? throw new CartoonFileException($"The shape '{name}' is missing in 'parts'.");

            foreach (SolidCartoonPart shape in builder.Create(name, part, place: tile))
            {
                yield return move.IsIdentity ? shape : shape.Move(move);
            }

            if (part.IsOnBothSides == true)
            {
                foreach (SolidCartoonPart shape in builder.Create(name, part, isOnLeft: true, place: tile))
                {
                    yield return move.IsIdentity ? shape : shape.Move(move);
                }
            }
        }
    }
}
