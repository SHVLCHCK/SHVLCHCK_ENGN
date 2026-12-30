// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Draws the crowd of a flat scene: rows of people who are seen from behind, and those who hold up a lantern on a pole.</summary>
internal sealed class CrowdPicture
{
    private const int PixelsAcross = 96;
    private const int PixelsHigh = 192;

    /// <summary>The crowd stands in front of the rockets that start behind it, but its lanterns shine over it.</summary>
    private const int CrowdLayer = -2;

    private const int Rows = 5;

    /// <summary>Behind this row stand those who hold up a lantern, so that nobody hides them and they hide nobody.</summary>
    private const int RowBeforeCarriers = 2;
    private static readonly Color LanternColor = new(1f, 0.72f, 0.36f);

    private readonly SpriteSheet person;
    private readonly SpriteSheet plain;

    public CrowdPicture(GraphicsDevice graphics, SpriteSheet plain)
    {
        this.plain = plain;
        person = new SpriteSheet(graphics.CreateTexture(PaintPerson(), TextureFilter.Smooth), PixelsAcross);
    }

    /// <summary>Draws all of them.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="crowd">How many there are and what they look like.</param>
    /// <param name="ground">How high the ground is.</param>
    /// <param name="lanterns">Where the lanterns are. Somebody stands below each of them.</param>
    /// <param name="viewWidth">How much is seen from left to right.</param>
    public void Draw(Frame frame, SceneCrowdEntry crowd, float ground, IEnumerable<Vector2> lanterns, float viewWidth)
    {
        const float GroundDepth = 100f;
        DrawBox(frame, new Vector2(0f, ground + (crowd.Height * 0.55f) - (GroundDepth / 2f)), new Vector2(viewWidth * 2f, GroundDepth), crowd.Ground);
        int perRow = Math.Max(crowd.People / Rows, 1);

        for (int row = 0; row < Rows; row++)
        {
            if (row == RowBeforeCarriers)
            {
                foreach (Vector2 lantern in lanterns)
                {
                    DrawCarrier(frame, crowd, lantern, ground - (crowd.Height * 0.3f));
                }
            }

            // Those behind are smaller and stand higher up in the picture.
            float nearness = row / (float)(Rows - 1);
            float feet = ground + (crowd.Height * float.Lerp(0.35f, -1.65f, nearness));

            for (int index = 0; index < perRow; index++)
            {
                float unlike = FindUnlike((row * 100) + index);
                float x = (((index + 0.5f + ((unlike - 0.5f) * 0.7f)) / perRow) - 0.5f) * viewWidth;
                float height = crowd.Height * float.Lerp(0.78f, 1f, nearness) * float.Lerp(0.82f, 1.08f, FindUnlike((row * 100) + index + 50));
                DrawPerson(frame, crowd, new Vector2(x, feet), height, float.Lerp(1.5f, 0.8f, nearness));
            }
        }
    }

    private void DrawCarrier(Frame frame, SceneCrowdEntry crowd, Vector2 lantern, float feet)
    {
        const float Aside = 0.42f;
        const float PoleWidth = 0.07f;
        const float LanternSize = 0.34f;
        float hand = feet + (crowd.Height * 0.62f);
        float top = lantern.Y + (LanternSize * 0.9f);
        DrawPerson(frame, crowd, new Vector2(lantern.X - Aside, feet), crowd.Height, light: 1.2f);
        DrawBox(frame, new Vector2(lantern.X, (hand + top) / 2f), new Vector2(PoleWidth, top - hand), crowd.Color);
        DrawBox(frame, new Vector2(lantern.X - (Aside / 2f), hand), new Vector2(Aside, 0.16f), crowd.Color);
        DrawBox(frame, new Vector2(lantern.X, lantern.Y + (LanternSize * 0.7f)), new Vector2(LanternSize * 1.2f, 0.09f), crowd.Color);
        DrawBox(frame, lantern, new Vector2(LanternSize, LanternSize * 1.25f), LanternColor);
    }

    private void DrawPerson(Frame frame, SceneCrowdEntry crowd, Vector2 feet, float height, float light)
    {
        Color color = new(crowd.Color.Red * light, crowd.Color.Green * light, crowd.Color.Blue * light);

        frame.Draw(new Sprite(person)
        {
            Position = new Vector3(feet.X, feet.Y + (height / 2f), 0f),
            Size = new Vector2(height * PixelsAcross / PixelsHigh, height),
            Tint = color,
            Layer = CrowdLayer,
        });
    }

    private void DrawBox(Frame frame, Vector2 middle, Vector2 size, Color color)
    {
        frame.Draw(new Sprite(plain) { Position = new Vector3(middle, 0f), Size = size, Tint = color, Layer = CrowdLayer });
    }

    /// <summary>Gives a number from 0 to 1 that is always the same for a person, so that nobody jumps around.</summary>
    private static float FindUnlike(int number)
    {
        return MathF.Abs(MathF.Sin((number * 12.9898f) + 1.7f) * 43.7585f) % 1f;
    }

    /// <summary>Paints somebody from behind, all in white: a head, a neck, and shoulders that go down into a coat.</summary>
    private static Image PaintPerson()
    {
        Image image = new(PixelsAcross, PixelsHigh);

        for (int y = 0; y < PixelsHigh; y++)
        {
            for (int x = 0; x < PixelsAcross; x++)
            {
                Vector2 place = new(x + 0.5f - (PixelsAcross / 2f), y + 0.5f);
                float head = Vector2.Distance(place, new Vector2(0f, 24f)) - 21f;
                float neck = FindDistanceToBox(place - new Vector2(0f, 48f), new Vector2(9f, 14f), roundness: 3f);
                float coat = FindDistanceToBox(place - new Vector2(0f, 128f), new Vector2(32f + (place.Y * 0.03f), 74f), roundness: 24f);
                image.SetPixel(x, y, Color.White with { Alpha = Math.Clamp(0.5f - MathF.Min(head, MathF.Min(neck, coat)), 0f, 1f) });
            }
        }

        return image;
    }

    private static float FindDistanceToBox(Vector2 place, Vector2 half, float roundness)
    {
        Vector2 beyond = Vector2.Abs(place) - half + new Vector2(roundness);
        return Vector2.Max(beyond, Vector2.Zero).Length() + MathF.Min(MathF.Max(beyond.X, beyond.Y), 0f) - roundness;
    }
}
