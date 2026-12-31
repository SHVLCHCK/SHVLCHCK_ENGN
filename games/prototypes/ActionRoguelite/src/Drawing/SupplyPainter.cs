// 261231_code
// 261231_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Graphics;
using Shvlchck.MapRooms;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>
/// Draws how many jars, honey cakes and bricks she has while playing. The jars and cakes are below her hearts, and the bricks below the number of the room.
/// </summary>
/// <param name="look">What it looks like.</param>
/// <param name="jars">The kinds of jars.</param>
/// <param name="cakePicture">The picture of a honey cake.</param>
/// <param name="font">The font.</param>
/// <param name="shapes">Draws boxes.</param>
/// <param name="shelf">The pictures.</param>
internal sealed class SupplyPainter(
    SupplyLook look, IReadOnlyList<JarEntry> jars, string cakePicture, Font font, PlainShapes shapes, PictureShelf shelf)
{
    /// <summary>In parts of the height: how wide the dark field is, with room for two digits.</summary>
    private const float Width = 2.1f;

    /// <summary>In parts of the height: how far below the edge the fields begin, because the hearts and the name of the room are above.</summary>
    private const float Below = 1.45f;

    private readonly SpriteSheet[] jarSheets = [.. jars.Select(jar => new SpriteSheet(shelf.Get(jar.Picture), 1f))];
    private readonly SpriteSheet brick = new(shelf.Get(look.Brick), 1f);
    private readonly SpriteSheet cake = new(shelf.Get(cakePicture), 1f);

    /// <summary>Writing a number makes a new text, so it only happens when the number changes.</summary>
    private (int Number, string Text) jarsShown = (0, "0");
    private (int Number, string Text) bricksShown = (0, "0");
    private (int Number, string Text) cakesShown = (0, "0");

    /// <summary>Draws all three.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="run">The night.</param>
    public void Draw(Frame frame, NightRun run)
    {
        float height = look.Height * frame.ScreenSize.Height;
        float margin = look.Margin * frame.ScreenSize.Height;
        float top = margin + (height * Below);
        RoomVisit visit = run.Visit;
        Color tint = visit.JarsLeft > 0 ? Color.White : look.Empty;

        if (run.Belongings.HasJar)
        {
            DrawOne(frame, new Vector2(margin, top), height, jarSheets[visit.JarNumber], tint, Remember(ref jarsShown, visit.JarsLeft));
        }

        int cakes = run.Belongings.Cakes;
        DrawOne(
            frame, new Vector2(margin + (height * (Width + 0.2f)), top), height, cake, cakes > 0 ? Color.White : look.Empty, Remember(ref cakesShown, cakes));
        DrawOne(
            frame, new Vector2(frame.ScreenSize.Width - margin - (height * Width), top), height, brick, Color.White, Remember(ref bricksShown, run.Bricks));
    }

    private static string Remember(ref (int Number, string Text) shown, int number)
    {
        if (shown.Number != number)
        {
            shown = (number, number.ToString(CultureInfo.InvariantCulture));
        }

        return shown.Text;
    }

    private void DrawOne(Frame frame, Vector2 corner, float height, SpriteSheet sheet, Color tint, string number)
    {
        const float PictureShare = 0.84f;
        Vector2 size = new(height * Width, height);
        shapes.DrawBox(frame, corner + (size / 2f), size, look.Behind);
        Vector2 picture = new(sheet.Texture.Width, sheet.Texture.Height);
        frame.DrawOnScreen(new Sprite(sheet)
        {
            Position = new Vector3(corner + new Vector2(height / 2f), 0f),
            Size = picture * (height * PictureShare / MathF.Max(picture.X, picture.Y)),
            Tint = tint,
        });

        float lineHeight = look.TextHeight * frame.ScreenSize.Height;
        frame.DrawOnScreen(new Text(font, number)
        {
            LineHeight = lineHeight,
            Position = new Vector3(corner.X + (height * 1.5f), corner.Y + ((height - lineHeight) / 2f), 0f),
            Alignment = TextAlignment.Center,
            Color = look.TextColor,
        });
    }
}
