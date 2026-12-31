// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Animation;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.MapViews;

/// <summary>The pictures of one kind of figure on the graphics card, with the shadow on the ground. Dispose it to free them.</summary>
public sealed class MapFigurePicture : IDisposable
{
    private const int ShadowPixels = 24;
    private const float ShadowHeightShare = 0.48f;
    private static readonly Color ShadowColor = new(0f, 0f, 0f, 0.33f);

    private readonly AnimationPicture[] pictures;

    /// <summary>The same pictures in white, for somebody who was just hit.</summary>
    private readonly SpriteSheet[] whitePictures;

    private readonly SpriteSheet shadow;
    private readonly MapFigureLook look;

    /// <summary>Puts the pictures on the graphics card.</summary>
    /// <param name="animations">The animations.</param>
    /// <param name="look">How it looks.</param>
    /// <param name="graphics">The graphics card.</param>
    public MapFigurePicture(MapFigureAnimations animations, MapFigureLook look, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(animations);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(graphics);

        this.look = look;
        pictures = [.. animations.Sheets.Select(sheet => new AnimationPicture(sheet, graphics))];
        whitePictures =
        [
            .. animations.Sheets.Select((sheet, index) => new SpriteSheet(
                graphics.CreateTexture(PaintWhite(sheet.Picture), TextureFilter.Pixelated),
                pictures[index].CreateSprite(0, Vector2.Zero).Sheet.PixelsPerUnit)),
        ];
        shadow = new SpriteSheet(graphics.CreateTexture(PaintShadow(), TextureFilter.Pixelated), pixelsPerUnit: 1f);
    }

    /// <summary>Draws a figure with its shadow.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="motion">Which picture shows.</param>
    /// <param name="ground">The point on the ground between the feet, in tiles.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    /// <param name="isWhite">Whether it shows in white, because it was just hit.</param>
    /// <param name="opacity">How much it covers what is behind it, from 0 to 1.</param>
    public void Draw(Frame frame, MapFigureMotion motion, Vector2 ground, float blend, bool isWhite = false, float opacity = 1f)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(motion);

        if (look.WithoutShadow?.Contains(motion.Movement) != true)
        {
            frame.Draw(new Sprite(shadow)
            {
                Position = new Vector3(ground - new Vector2(0f, look.ShadowTilesDown), 0f),
                Size = new Vector2(look.ShadowTilesWide, look.ShadowTilesWide * ShadowHeightShare),
                Tint = Color.White with { Alpha = opacity },
                Layer = MapLayers.Shadows,
            });
        }

        Sprite sprite = pictures[motion.Sheet].CreateSprite(motion.GetCell(blend), ground) with
        {
            Layer = MapLayers.Standing,
            Tint = Color.White with { Alpha = opacity },
        };
        frame.Draw(isWhite ? sprite with { Sheet = whitePictures[motion.Sheet] } : sprite);
    }

    /// <summary>Frees the pictures.</summary>
    public void Dispose()
    {
        shadow.Texture.Dispose();

        for (int index = 0; index < pictures.Length; index++)
        {
            pictures[index].Dispose();
            whitePictures[index].Texture.Dispose();
        }
    }

    private static Image PaintWhite(Image image)
    {
        Image painted = new(image.Width, image.Height);

        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                if (image.GetPixel(x, y).Alpha > 0f)
                {
                    painted.SetPixel(x, y, Color.White);
                }
            }
        }

        return painted;
    }

    private static Image PaintShadow()
    {
        int height = (int)(ShadowPixels * ShadowHeightShare);
        Image image = new(ShadowPixels, height);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < ShadowPixels; x++)
            {
                Vector2 fromMiddle = new(((x + 0.5f) / ShadowPixels * 2f) - 1f, ((y + 0.5f) / height * 2f) - 1f);

                if (fromMiddle.LengthSquared() <= 1f)
                {
                    image.SetPixel(x, y, ShadowColor);
                }
            }
        }

        return image;
    }
}
