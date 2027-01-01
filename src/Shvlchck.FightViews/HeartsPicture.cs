// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Graphics;
using Shvlchck.MapViews;

namespace Shvlchck.FightViews;

/// <summary>Draws a row of hearts in the upper left corner of the screen, and those that enemies left on the ground. Dispose it to free the pictures.</summary>
public sealed class HeartsPicture : IDisposable
{
    private const int UsualLayer = -1;
    private const char EdgeSign = '#';
    private const char MiddleSign = 'o';

    private readonly HeartsFile look;
    private readonly SpriteSheet full;
    private readonly SpriteSheet lost;

    private HeartsPicture(HeartsFile look, GraphicsDevice graphics)
    {
        this.look = look;
        full = Paint(graphics, look.Edge, look.Middle);
        lost = Paint(graphics, look.Lost, look.Lost);
    }

    /// <summary>Gets or sets the draw layer on the screen. The menus of the engine are on layer 0 and above.</summary>
    public int Layer { get; set; } = UsualLayer;

    /// <summary>
    /// Gets or sets what puts a place of the map into a 3D world, or null for a flat map. In 3D, the hearts on the ground stand upright and turn to
    /// the camera, and walls in front of them hide them.
    /// </summary>
    public Func<Vector2, Vector3>? ToWorld { get; set; }

    /// <summary>Loads the look and paints the hearts.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file with the look, such as <c>hearts.json</c>.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <returns>The hearts.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file is missing or has a mistake, or when its rows are not equally long.</exception>
    public static HeartsPicture Load(GameData data, string fileName, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(graphics);

        HeartsFile look = data.ReadChecked(() =>
        {
            HeartsFile file = data.Read(fileName, HeartsFile.Format);

            return file.Rows.Count == 0 || file.Rows[0].Length == 0 || file.Rows.Any(row => row.Length != file.Rows[0].Length)
                ? throw FightViewErrorCodes.CreateError(
                    fileName, "All 'rows' of the heart have to be equally long, and there has to be at least one.")
                : file;
        });
        return new HeartsPicture(look, graphics);
    }

    /// <summary>Draws the row on the screen.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="left">How many are left.</param>
    /// <param name="most">How many there are at most.</param>
    public void Draw(Frame frame, int left, int most)
    {
        ArgumentNullException.ThrowIfNull(frame);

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
                Layer = Layer,
            });
        }
    }

    /// <summary>Draws what enemies left. In a fight where they leave other things too, each name needs its own picture.</summary>
    /// <param name="frame">The frame. It already uses the camera.</param>
    /// <param name="things">The things.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    public void DrawOnGround(Frame frame, ReadOnlySpan<DroppedThing> things, float blend)
    {
        ArgumentNullException.ThrowIfNull(frame);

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
                Position = (ToWorld?.Invoke(place) ?? new Vector3(place, 0f)) + new Vector3(0f, size.Y / 2f, 0f),
                Size = size,
                Tint = Color.White with { Alpha = isPale ? 0.35f : 1f },
                Layer = ToWorld is null ? MapLayers.Flying : 0,
            });
        }
    }

    /// <summary>Frees the pictures.</summary>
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
