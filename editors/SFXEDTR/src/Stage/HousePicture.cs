// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Paints the house for flat worlds, from the same numbers as the one with depth.</summary>
internal static class HousePicture
{
    private static readonly Color OpeningColor = new(0.23f, 0.16f, 0.12f);

    /// <summary>Paints it with its chimney. The middle of the house is in the middle of the picture.</summary>
    public static Image Paint(PropsEntry props, int pixelsPerUnit)
    {
        const float WallPart = 0.58f;
        const float RoofOverhang = 0.09f;
        SolidEntry house = props.House;
        SolidEntry chimney = props.Chimney;
        float width = house.Width * (1f + (2f * RoofOverhang));
        float height = MathF.Max(house.Height, (chimney.Bottom ?? 0f) + chimney.Height);
        Image image = new((int)MathF.Ceiling(width * pixelsPerUnit), (int)MathF.Ceiling(height * pixelsPerUnit));

        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                float right = (x + 0.5f - (image.Width / 2f)) / pixelsPerUnit;
                float up = (image.Height - y - 0.5f) / pixelsPerUnit;
                image.SetPixel(x, y, FindColor(right, up));
            }
        }

        return image;

        Color FindColor(float right, float up)
        {
            float across = right / house.Width;
            float share = up / house.Height;

            if (share is >= WallPart and <= 1f && MathF.Abs(across) <= 0.5f + RoofOverhang)
            {
                bool isEdge = (int)(up * pixelsPerUnit) % 6 == 0;
                return Darken(house.RoofColor ?? house.Color, isEdge ? 0.8f : 1f);
            }

            if (share < WallPart && MathF.Abs(across) <= 0.5f)
            {
                bool isDoor = MathF.Abs(across + 0.2f) <= 0.1f && share < 0.32f;
                bool isWindow = MathF.Abs(across - 0.2f) <= 0.1f && MathF.Abs(share - 0.26f) <= 0.08f;
                return isDoor || isWindow ? OpeningColor : Darken(house.Color, (int)(up * pixelsPerUnit) % 9 == 0 ? 0.9f : 1f);
            }

            bool isChimney = MathF.Abs(right - (chimney.X - house.X)) <= chimney.Width / 2f && share > 1f;
            return isChimney ? chimney.Color : Color.White with { Alpha = 0f };
        }
    }

    private static Color Darken(Color color, float share)
    {
        return new Color(color.Red * share, color.Green * share, color.Blue * share);
    }
}
