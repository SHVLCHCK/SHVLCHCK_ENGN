// 270102_code
// 261228_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One sprite in the form that Sprite.vert.hlsl reads. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct SpriteInstance
{
    public Vector3 Center;

    /// <summary>In radians, counterclockwise.</summary>
    public float Rotation;

    /// <summary>In world units. A negative width or height mirrors the picture.</summary>
    public Vector2 Size;

    /// <summary>The left, top, right and bottom of the region, where the whole texture is from 0 to 1.</summary>
    public Vector4 TextureArea;

    public PackedColor Tint;

    /// <summary>A number for the shader, which has a place for each way that a sprite can face.</summary>
    public SpriteFacing Facing;

    public PartOfFigure Part;

    /// <summary>Checks a sprite and works out the values that it leaves open.</summary>
    public static SpriteInstance Create(in Sprite sprite)
    {
        if (sprite.Sheet is null)
        {
            throw new ArgumentException("The sprite has no sheet. Create it with new Sprite(sheet).", nameof(sprite));
        }

        ThrowIfFree(sprite);
        Texture texture = sprite.Sheet.Texture;
        PixelRegion region = sprite.Region ?? new PixelRegion(0, 0, texture.Width, texture.Height);
        CheckRegion(region, texture);

        Vector2 size = sprite.Size ?? new Vector2(region.Width, region.Height) / sprite.Sheet.PixelsPerUnit;
        NumberCheck.ThrowIfNotFinite(sprite.Position, nameof(sprite.Position));
        NumberCheck.ThrowIfNotFinite(size, nameof(sprite.Size));
        NumberCheck.ThrowIfNotFinite(sprite.Rotation, nameof(sprite.Rotation));

        CheckFacing(sprite.Facing);
        sprite.PartOf?.ThrowIfImpossible();

        return new SpriteInstance
        {
            Center = sprite.Position,
            Rotation = sprite.Rotation,
            Size = size,
            TextureArea = new Vector4(
                (float)region.X / texture.Width,
                (float)region.Y / texture.Height,
                (float)(region.X + region.Width) / texture.Width,
                (float)(region.Y + region.Height) / texture.Height),
            Tint = PackedColor.From(sprite.Tint),
            Facing = sprite.Facing,
            Part = sprite.PartOf is SpriteFigure figure ? PartOfFigure.From(figure, sprite.Position) : default,
        };
    }

    /// <summary>Cuts off what is outside an area, for a sprite on the screen whose Y still points down.</summary>
    /// <returns>False when nothing is left.</returns>
    public bool TryClip(ScreenArea clip)
    {
        ScreenArea whole = new(Center.X - (Size.X / 2f), Center.Y - (Size.Y / 2f), Size.X, Size.Y);
        ScreenArea visible = whole.Intersect(clip);

        if (visible.IsEmpty)
        {
            return false;
        }

        if (visible.Width < whole.Width || visible.Height < whole.Height)
        {
            Vector2 textureStart = new(TextureArea.X, TextureArea.Y);
            Vector2 texturePerPixel = (new Vector2(TextureArea.Z, TextureArea.W) - textureStart) / Size;
            Vector2 start = textureStart + ((new Vector2(visible.Left, visible.Top) - new Vector2(whole.Left, whole.Top)) * texturePerPixel);
            Vector2 end = start + (new Vector2(visible.Width, visible.Height) * texturePerPixel);
            TextureArea = new Vector4(start, end.X, end.Y);
            Center = new Vector3(visible.Center, Center.Z);
            Size = new Vector2(visible.Width, visible.Height);
        }

        return true;
    }

    /// <summary>The shader would look outside its list with any other number.</summary>
    /// <summary>Silhouettes, guises and pieces know only ordinary sprites. A free sprite comes here without its turn and its outline.</summary>
    private static void ThrowIfFree(in Sprite sprite)
    {
        if (sprite.Turn is not null || sprite.Outline is not null)
        {
            throw new ArgumentException("A sprite with a Turn or an Outline can only be drawn by itself, with Frame.Draw(sprite).", nameof(sprite));
        }
    }

    private static void CheckFacing(SpriteFacing facing)
    {
        if (facing is not (SpriteFacing.Front or SpriteFacing.Camera or SpriteFacing.Upright))
        {
            throw new ArgumentException($"The facing is {facing}, but it must be Front, Camera or Upright.", nameof(facing));
        }
    }

    private static void CheckRegion(in PixelRegion region, Texture texture)
    {
        if (!region.IsInside(texture.Width, texture.Height))
        {
            throw new ArgumentException(
                $"The region starts at ({region.X}, {region.Y}) and is {region.Width} by {region.Height} pixels, which is "
                    + $"not a part of the {texture.Width} by {texture.Height} texture.",
                nameof(region));
        }
    }
}
