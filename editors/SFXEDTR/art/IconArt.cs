// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.MarbleRun.Art;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR.Art;

/// <summary>Draws the icon of the editor: fireworks above a slider, because it changes effects while they play.</summary>
internal static class IconArt
{
    /// <summary>The export command needs exactly this size.</summary>
    private const int Size = 1024;

    private const float Margin = 64f;
    private const float RoundingRadius = 180f;
    private const float Middle = Size / 2f;

    private const float BurstHeight = 420f;
    private const float RayBegin = 110f;
    private const float RayEnd = 255f;
    private const float RayThickness = 46f;
    private const float SparkDistance = 256f;
    private const float SparkRadius = 27f;

    private const float SliderHeight = 832f;
    private const float SliderReach = 270f;
    private const float SliderThickness = 44f;
    private const float KnobPlace = 110f;
    private const float KnobRadius = 62f;

    private static readonly Color Night = FromBytes(20, 22, 38);
    private static readonly Color Hot = FromBytes(255, 244, 214);
    private static readonly Color Gold = FromBytes(255, 190, 70);
    private static readonly Color Empty = FromBytes(74, 80, 112);

    private static readonly Color[] RayColors = [Gold, FromBytes(255, 96, 60), FromBytes(236, 84, 160), FromBytes(92, 190, 255)];

    public static Image Draw()
    {
        Image image = new(Size, Size);
        Canvas canvas = new(image, 0, 0, Size);
        canvas.Fill(Shapes.RoundedSquare(Margin, Margin, Size - (2f * Margin), RoundingRadius), Night);
        DrawBurst(canvas);
        DrawSlider(canvas);
        return image;
    }

    private static void DrawBurst(Canvas canvas)
    {
        const int RayCount = 8;
        Vector2 center = new(Middle, BurstHeight);

        for (int index = 0; index < RayCount; index++)
        {
            (float sine, float cosine) = MathF.SinCos(index * MathF.Tau / RayCount);
            Vector2 direction = new(sine, cosine);
            Vector2 begin = center + (direction * RayBegin);
            Vector2 end = center + (direction * RayEnd);
            Color color = RayColors[index % RayColors.Length];
            canvas.Fill(Shapes.Line(begin.X, begin.Y, end.X, end.Y, RayThickness), color);

            // The sparks fly between the rays.
            (sine, cosine) = MathF.SinCos((index + 0.5f) * MathF.Tau / RayCount);
            Vector2 spark = center + (new Vector2(sine, cosine) * SparkDistance);
            canvas.Fill(Shapes.Circle(spark.X, spark.Y, SparkRadius), color);
        }

        canvas.Fill(Shapes.Circle(center.X, center.Y, 72f), Hot);
    }

    private static void DrawSlider(Canvas canvas)
    {
        canvas.Fill(Shapes.Line(Middle - SliderReach, SliderHeight, Middle + SliderReach, SliderHeight, SliderThickness), Empty);
        canvas.Fill(Shapes.Line(Middle - SliderReach, SliderHeight, Middle + KnobPlace, SliderHeight, SliderThickness), Gold);
        canvas.Fill(Shapes.Circle(Middle + KnobPlace, SliderHeight, KnobRadius), Hot);
    }

    private static Color FromBytes(byte red, byte green, byte blue)
    {
        return new Color(red / 255f, green / 255f, blue / 255f);
    }
}
