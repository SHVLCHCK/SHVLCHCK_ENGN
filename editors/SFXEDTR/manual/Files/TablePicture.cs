// 261229_code
// 261229_documentation
namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>A picture whose pixels are numbers of a <see cref="ColorTable"/>.</summary>
internal sealed record TablePicture(int Width, int Height, byte[] Numbers)
{
    /// <summary>
    /// Uses the colors of a table, and gives what is missing at a pixel to the pixels beside and below it. From a distance, slow changes of
    /// color stay smooth.
    /// </summary>
    public static TablePicture Spread(Pixels picture, ColorTable table)
    {
        // A little is dropped each time, so that small differences do not wander across plain areas.
        const float Kept = 0.82f;
        byte[] numbers = new byte[picture.Width * picture.Height];
        float[] missing = new float[(picture.Width + 2) * 3];
        float[] missingBelow = new float[missing.Length];

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                Rgb wanted = picture[x, y];
                int place = (x + 1) * 3;
                Rgb asked = new(Add(wanted.Red, missing[place]), Add(wanted.Green, missing[place + 1]), Add(wanted.Blue, missing[place + 2]));
                int number = table.Find(asked);
                numbers[(y * picture.Width) + x] = (byte)number;

                for (int part = 0; part < 3; part++)
                {
                    float rest = (asked.GetPart(part) - table.Colors[number].GetPart(part)) * Kept / 16f;
                    missing[place + 3 + part] += rest * 7f;
                    missingBelow[place - 3 + part] += rest * 3f;
                    missingBelow[place + part] += rest * 5f;
                    missingBelow[place + 3 + part] += rest;
                }
            }

            (missing, missingBelow) = (missingBelow, missing);
            Array.Clear(missingBelow);
        }

        return new TablePicture(picture.Width, picture.Height, numbers);
    }

    /// <summary>
    /// Uses the colors of a table, with a fixed pattern where colors change slowly. The pattern stays where it is from one picture of an
    /// animation to the next, so nothing crawls.
    /// </summary>
    public static TablePicture Pattern(Pixels picture, ColorTable table)
    {
        const float Strength = 10f;
        const int CloseEnough = 20;
        ReadOnlySpan<byte> steps = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];
        byte[] numbers = new byte[picture.Width * picture.Height];

        for (int index = 0; index < numbers.Length; index++)
        {
            Rgb wanted = picture.Colors[index];
            int number = table.Find(wanted);

            if (Rgb.Distance(table.Colors[number], wanted) > CloseEnough)
            {
                float change = (((steps[((index / picture.Width % 4) * 4) + (index % picture.Width % 4)] + 0.5f) / 16f) - 0.5f) * Strength;
                number = table.Find(new Rgb(Add(wanted.Red, change), Add(wanted.Green, change), Add(wanted.Blue, change)));
            }

            numbers[index] = (byte)number;
        }

        return new TablePicture(picture.Width, picture.Height, numbers);
    }

    private static byte Add(byte part, float change)
    {
        return (byte)Math.Clamp(part + change, 0f, 255f);
    }
}
