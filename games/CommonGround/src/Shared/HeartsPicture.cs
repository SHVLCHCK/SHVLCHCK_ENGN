// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Games.CommonGround.Shared.Drawing;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CommonGround.Shared;

/// <summary>The contents of <c>hearts.json</c>: how the hearts look that show how much the player can still take.</summary>
internal sealed record HeartsFile
{
    public const string FileName = "hearts.json";

    public static DataFormat<HeartsFile> Format { get; } = new(
        "hearts", version: 1, "How the hearts look that show how much the player can still take.", FrameJson.Default.HeartsFile);

    [DataValue("The rows of one heart from the top to the bottom. '#' is its edge, 'o' its middle, and '.' is empty.")]
    public required IReadOnlyList<string> Rows { get; init; }

    [DataValue("The color of the edge.")]
    public required Color Edge { get; init; }

    [DataValue("The color of the middle.")]
    public required Color Middle { get; init; }

    [DataValue("The color of all of a heart that is lost.")]
    public required Color Lost { get; init; }

    [DataValue("How high a heart is, as a share of the height of the window.", Minimum = 0.01, Maximum = 0.3)]
    public required float HeightShare { get; init; }

    [DataValue("The space around each heart, as a share of the height of the window.", Minimum = 0, Maximum = 0.2)]
    public required float MarginShare { get; init; }

    [DataValue("How wide a heart is that lies on the ground, in tiles.", Minimum = 0.05, Maximum = 10)]
    public required float TilesWideOnGround { get; init; }
}

/// <summary>Draws a row of hearts in the upper left corner of the screen, and those that enemies left on the ground.</summary>
internal sealed class HeartsPicture : IDisposable
{
    private const char EdgeSign = '#';
    private const char MiddleSign = 'o';

    private readonly HeartsFile look;
    private readonly SpriteSheet full;
    private readonly SpriteSheet lost;

    /// <exception cref="ShvlchckException">Thrown when the rows are not equally long.</exception>
    public HeartsPicture(GameData data, GraphicsDevice graphics)
    {
        look = data.Read(HeartsFile.FileName, HeartsFile.Format);

        if (look.Rows.Count == 0 || look.Rows[0].Length == 0 || look.Rows.Any(row => row.Length != look.Rows[0].Length))
        {
            throw DataMistake.In(HeartsFile.FileName, "All 'rows' of the heart have to be equally long, and there has to be at least one.");
        }

        full = Paint(graphics, look.Edge, look.Middle);
        lost = Paint(graphics, look.Lost, look.Lost);
    }

    /// <param name="frame">The frame.</param>
    /// <param name="left">How many are left.</param>
    /// <param name="most">How many there are at most.</param>
    public void Draw(Frame frame, int left, int most)
    {
        float height = look.HeightShare * frame.ScreenSize.Height;
        float margin = look.MarginShare * frame.ScreenSize.Height;
        Vector2 size = new(height * look.Rows[0].Length / look.Rows.Count, height);

        for (int index = 0; index < most; index++)
        {
            Vector2 corner = new(margin + (index * (size.X + margin)), margin);
            frame.DrawOnScreen(new Sprite(index < left ? full : lost)
            {
                Position = new Vector3(corner + (size / 2f), 0f),
                Size = size,
                Layer = HelpText.TextLayer,
            });
        }
    }

    /// <summary>Draws what enemies left. In a fight where they leave other things too, each name needs its own picture.</summary>
    /// <param name="frame">The frame. It already uses the camera.</param>
    /// <param name="things">The things.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    public void DrawOnGround(Frame frame, ReadOnlySpan<DroppedThing> things, float blend)
    {
        const float ShareWithBlinking = 0.3f;
        const float BlinksInAll = 60f;
        Vector2 size = new(look.TilesWideOnGround, look.TilesWideOnGround * look.Rows.Count / look.Rows[0].Length);

        foreach (DroppedThing thing in things)
        {
            // It blinks before it goes away, so that nobody is surprised.
            bool isPale = !thing.IsFlying && thing.TimeLeft < ShareWithBlinking && (int)(thing.TimeLeft * BlinksInAll) % 2 == 0;
            Vector2 place = Vector2.Lerp(thing.PreviousPlace, thing.Place, blend);
            frame.Draw(new Sprite(full)
            {
                Position = new Vector3(place + new Vector2(0f, size.Y / 2f), 0f),
                Size = size,
                Tint = Color.White with { Alpha = isPale ? 0.35f : 1f },
                Layer = DrawLayer.Flying,
            });
        }
    }

    public void Dispose()
    {
        full.Texture.Dispose();
        lost.Texture.Dispose();
    }

    private SpriteSheet Paint(GraphicsDevice graphics, Color edge, Color middle)
    {
        Image image = new(look.Rows[0].Length, look.Rows.Count);

        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                if (look.Rows[y][x] is EdgeSign or MiddleSign)
                {
                    image.SetPixel(x, y, look.Rows[y][x] == EdgeSign ? edge : middle);
                }
            }
        }

        return new SpriteSheet(graphics.CreateTexture(image, TextureFilter.Pixelated), pixelsPerUnit: 1f);
    }
}
