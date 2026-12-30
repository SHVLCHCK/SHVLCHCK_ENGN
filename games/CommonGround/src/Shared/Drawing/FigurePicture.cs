// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Animation;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CommonGround.Shared.Drawing;

/// <summary>How one kind of figure looks.</summary>
internal sealed record FigureLook
{
    [DataValue("The files with its animations.")]
    public required IReadOnlyList<string> Animations { get; init; }

    [DataValue("How wide its shadow is, in tiles.", Minimum = 0.1, Maximum = 20)]
    public required float ShadowTilesWide { get; init; }

    [DataValue("How far the middle of the shadow is below the middle of its feet, in tiles.", Minimum = -5, Maximum = 5)]
    public required float ShadowTilesDown { get; init; }

    [DataValue(
        "For somebody with movements of its own, such as a boss: for each of its moves, by name, the movement for each part of the move. When "
            + "there are more parts than movements, the last one stays. Leave it out for those who only warn, attack, rest and are dazed.")]
    public IReadOnlyDictionary<string, IReadOnlyList<string>>? Moves { get; init; }

    [DataValue("The movements without a shadow, such as those below the ground. Leave it out when all have one.")]
    public IReadOnlyList<string>? WithoutShadow { get; init; }
}

/// <summary>The pictures of one kind of figure on the graphics card, with the shadow on the ground.</summary>
internal sealed class FigurePicture : IDisposable
{
    private const int ShadowPixels = 24;
    private const float ShadowHeightShare = 0.48f;
    private static readonly Color ShadowColor = new(0f, 0f, 0f, 0.33f);

    private readonly AnimationPicture[] pictures;

    /// <summary>The same pictures in white, for somebody who was just hit.</summary>
    private readonly SpriteSheet[] whitePictures;

    private readonly SpriteSheet shadow;
    private readonly FigureLook look;

    public FigurePicture(FigureAnimations animations, FigureLook look, GraphicsDevice graphics)
    {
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

    /// <param name="frame">The frame.</param>
    /// <param name="motion">Which picture shows.</param>
    /// <param name="ground">The point on the ground between the feet, in tiles.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    /// <param name="isWhite">Whether it shows in white, because it was just hit.</param>
    /// <param name="opacity">How much it covers what is behind it, from 0 to 1.</param>
    public void Draw(Frame frame, FigureMotion motion, Vector2 ground, float blend, bool isWhite = false, float opacity = 1f)
    {
        if (look.WithoutShadow?.Contains(motion.Movement) != true)
        {
            frame.Draw(new Sprite(shadow)
            {
                Position = new Vector3(ground - new Vector2(0f, look.ShadowTilesDown), 0f),
                Size = new Vector2(look.ShadowTilesWide, look.ShadowTilesWide * ShadowHeightShare),
                Tint = Color.White with { Alpha = opacity },
                Layer = DrawLayer.Shadows,
            });
        }

        Sprite sprite = pictures[motion.Sheet].CreateSprite(motion.GetCell(blend), ground) with
        {
            Layer = DrawLayer.Standing,
            Tint = Color.White with { Alpha = opacity },
        };
        frame.Draw(isWhite ? sprite with { Sheet = whitePictures[motion.Sheet] } : sprite);
    }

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
