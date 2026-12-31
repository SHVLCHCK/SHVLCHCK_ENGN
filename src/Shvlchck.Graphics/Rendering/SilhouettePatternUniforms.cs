// 261230_code
// 261230_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The pattern on one shape, for Silhouette.frag.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct SilhouettePatternUniforms
{
    /// <summary>Red, green and blue, and how much it gives light by itself.</summary>
    public Vector4 HotColor;

    /// <summary>The light of the world on it, on the linear scale. The last one is not used.</summary>
    public Vector4 Light;

    /// <summary>The numbers of both forms, the mix and the growth in one number, and the seconds.</summary>
    public Vector4 Choices;

    /// <summary>How often both patterns come again, the number for chance, and 1 for hard edges.</summary>
    public Vector4 Repeats;
    public Vector4 Motion;

    /// <summary>How much it swings, how much has grown, how much color is between its lines, and the reach.</summary>
    public Vector4 Shape;

    /// <summary>
    /// How far a sprite is from the center of the figure, to the right and up. Then the size of a pixel of the art, or 0, and how much higher a part of
    /// a figure becomes after it was turned.
    /// </summary>
    public Vector4 Start;

    /// <summary>The middle of the figure, for a mesh.</summary>
    public Vector4 Center;

    /// <summary>
    /// The width and height of the sprite, which are below 0 for one that is mirrored. Then the cosine and sine of how far a part of a figure is turned,
    /// so that the pattern goes on from one part to the next. On every other sprite, the pattern turns with it.
    /// </summary>
    public Vector4 SpriteSize;

    /// <param name="silhouette">The shape, which must have a pattern.</param>
    /// <param name="camera">The camera.</param>
    /// <param name="light">The light of a world with depth, or null for none.</param>
    public static SilhouettePatternUniforms From(in SilhouetteInstance silhouette, in CameraPose camera, LightPose? light)
    {
        SilhouettePattern look = silhouette.Look.Pattern!.Value;
        MixedPattern pattern = look.Pattern;
        Vector3 center = look.Center ?? silhouette.Position;
        Vector3 fromCenter = silhouette.Position - center;
        float pixelSize = FindPixelSize(look.Look, silhouette.IsMesh, silhouette.Sprite, silhouette.Texture);

        return new SilhouettePatternUniforms
        {
            HotColor = new Vector4(look.HotColor.Red, look.HotColor.Green, look.HotColor.Blue, look.Heat),
            Light = new Vector4(FindLight(light), 0f),
            Choices = new Vector4(
                (float)pattern.Form,
                (float)pattern.Second,
                PatternInstance.PackChoices(pattern.Mix, (int)PatternMask.Whole, pattern.Growth),
                look.Seconds),
            Repeats = new Vector4(pattern.Repeat, pattern.SecondRepeat, look.Chance, look.Look.HasHardEdges ? 1f : 0f),
            Motion = new Vector4(pattern.Flow, pattern.Spin, pattern.Stretch),
            Shape = new Vector4(pattern.Wobble, pattern.Grown, pattern.Fill, look.Reach),
            Start = FindStart(fromCenter, silhouette.Sprite, pixelSize, camera),
            Center = new Vector4(center, 0f),
            SpriteSize = FindSize(silhouette.IsMesh, silhouette.Sprite),
        };
    }

    /// <summary>Gives the same for a thing in a guise, which uses the light in another way.</summary>
    /// <param name="guise">The thing.</param>
    /// <param name="center">The middle of the figure.</param>
    /// <param name="camera">The camera.</param>
    public static SilhouettePatternUniforms From(in GuiseInstance guise, Vector3 center, in CameraPose camera)
    {
        Guise look = guise.Look;
        MixedPattern pattern = look.Pattern;
        Vector3 fromCenter = guise.Position - center;
        float pixelSize = FindPixelSize(look.Look, guise.IsMesh, guise.Sprite, guise.Texture);

        return new SilhouettePatternUniforms
        {
            HotColor = new Vector4(look.HotColor.Red, look.HotColor.Green, look.HotColor.Blue, look.Heat),
            Choices = new Vector4(
                (float)pattern.Form,
                (float)pattern.Second,
                PatternInstance.PackChoices(pattern.Mix, (int)PatternMask.Whole, pattern.Growth),
                look.Seconds),
            Repeats = new Vector4(pattern.Repeat, pattern.SecondRepeat, look.Chance, look.Look.HasHardEdges ? 1f : 0f),
            Motion = new Vector4(pattern.Flow, pattern.Spin, pattern.Stretch),
            Shape = new Vector4(pattern.Wobble, 1f, pattern.Fill, look.Reach),
            Start = FindStart(fromCenter, guise.Sprite, pixelSize, camera),
            Center = new Vector4(center, 0f),
            SpriteSize = FindSize(guise.IsMesh, guise.Sprite),
        };
    }

    private static Vector4 FindStart(Vector3 fromCenter, in SpriteInstance sprite, float pixelSize, in CameraPose camera)
    {
        if (!sprite.Part.IsPart)
        {
            return new Vector4(Vector3.Dot(fromCenter, camera.Right), Vector3.Dot(fromCenter, camera.Up), pixelSize, 0f);
        }

        ThingFrame figure = ThingFrame.OfSprite(Vector3.Zero, rotation: 0f, sprite.Facing, camera);
        Vector3 onFigure = figure.FindDirection(fromCenter);
        return new Vector4(onFigure.X, onFigure.Y, pixelSize, (float)sprite.Part.ExtraHeight);
    }

    private static Vector4 FindSize(bool isMesh, in SpriteInstance sprite)
    {
        (float sine, float cosine) = MathF.SinCos(sprite.Part.IsPart ? sprite.Rotation : 0f);
        return new Vector4(isMesh ? Vector2.One : sprite.Size, cosine, sine);
    }

    /// <summary>On a pixelated texture, everything has the pixels of that one.</summary>
    private static float FindPixelSize(in PaintingLook look, bool isMesh, in SpriteInstance sprite, Texture texture)
    {
        return isMesh || texture.Filter != TextureFilter.Pixelated
            ? look.PixelSize
            : MathF.Abs(sprite.Size.Y) / MathF.Max(MathF.Abs(sprite.TextureArea.W - sprite.TextureArea.Y) * texture.Height, 1f);
    }

    /// <summary>A shape has no sides, so it gets about as much of the light with a direction as something round.</summary>
    private static Vector3 FindLight(LightPose? light)
    {
        const float ShareOfDirectLight = 0.55f;
        return light is LightPose sun ? sun.AmbientLight + (sun.DirectLight * ShareOfDirectLight) : Vector3.One;
    }
}
