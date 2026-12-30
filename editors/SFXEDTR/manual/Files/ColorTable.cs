// 261229_code
// 261229_documentation
namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>Up to 256 colors that stand for all colors of some pictures. Files with such a table are several times smaller.</summary>
/// <remarks>
/// The colors are found by cutting: all colors are in one box at first, and the box whose colors differ the most is cut in two, until there
/// are enough boxes. The average of each box is a color of the table.
/// </remarks>
internal sealed class ColorTable
{
    public const int MostColors = 256;

    /// <summary>How many bits of red, green and blue count when colors are looked up. Closer colors look the same.</summary>
    private const int Bits = 6;

    private const int Unknown = -1;

    private readonly int[] nearest = new int[1 << (3 * Bits)];

    private ColorTable(IReadOnlyList<Rgb> colors)
    {
        Colors = colors;
        Array.Fill(nearest, Unknown);
    }

    public IReadOnlyList<Rgb> Colors { get; }

    /// <summary>Finds the colors for pictures.</summary>
    /// <param name="pictures">The pictures. They share one table.</param>
    /// <param name="most">How many colors there can be.</param>
    public static ColorTable Create(IEnumerable<Pixels> pictures, int most)
    {
        long[] counts = new long[1 << (3 * Bits)];
        long[] sums = new long[counts.Length * 3];

        foreach (Pixels picture in pictures)
        {
            foreach (Rgb color in picture.Colors)
            {
                int key = FindKey(color);
                counts[key]++;
                sums[key * 3] += color.Red;
                sums[(key * 3) + 1] += color.Green;
                sums[(key * 3) + 2] += color.Blue;
            }
        }

        List<Counted> all = [];

        for (int key = 0; key < counts.Length; key++)
        {
            if (counts[key] > 0)
            {
                // The weight grows slower than the number, so that a small thing with a color of its own keeps it.
                Rgb average = new(Average(sums[key * 3], counts[key]), Average(sums[(key * 3) + 1], counts[key]), Average(sums[(key * 3) + 2], counts[key]));
                all.Add(new Counted(average, Math.Sqrt(counts[key])));
            }
        }

        return new ColorTable([.. Cut(all, most)]);
    }

    /// <summary>Finds the color of the table that is most like another one.</summary>
    public int Find(Rgb color)
    {
        int key = FindKey(color);

        if (nearest[key] == Unknown)
        {
            int best = 0;

            for (int index = 1; index < Colors.Count; index++)
            {
                best = Rgb.Distance(Colors[index], color) < Rgb.Distance(Colors[best], color) ? index : best;
            }

            nearest[key] = best;
        }

        return nearest[key];
    }

    private static int FindKey(Rgb color)
    {
        const int Rest = 8 - Bits;
        return ((color.Red >> Rest) << (2 * Bits)) | ((color.Green >> Rest) << Bits) | (color.Blue >> Rest);
    }

    private static byte Average(long sum, long count)
    {
        return (byte)((sum + (count / 2)) / count);
    }

    private static IEnumerable<Rgb> Cut(List<Counted> all, int most)
    {
        PriorityQueue<List<Counted>, double> boxes = new();
        boxes.Enqueue(all, -FindSpread(all).Spread);

        while (boxes.Count < most && boxes.TryPeek(out List<Counted>? widest, out double spread) && spread < 0 && widest.Count > 1)
        {
            boxes.Dequeue();
            int part = FindSpread(widest).Part;
            widest.Sort((one, other) => one.Color.GetPart(part).CompareTo(other.Color.GetPart(part)));
            int middle = FindMiddle(widest);
            List<Counted> low = widest[..middle];
            List<Counted> high = widest[middle..];
            boxes.Enqueue(low, -FindSpread(low).Spread);
            boxes.Enqueue(high, -FindSpread(high).Spread);
        }

        return boxes.UnorderedItems.Select(box => FindAverage(box.Element)).Order(Comparer<Rgb>.Create((one, other) => one.Sum.CompareTo(other.Sum)));
    }

    /// <summary>Finds which part of the colors, red, green or blue, differs the most in a box, and how much.</summary>
    private static (int Part, double Spread) FindSpread(List<Counted> box)
    {
        (int Part, double Spread) widest = (0, -1d);
        double weight = box.Sum(color => color.Weight);

        for (int part = 0; part < 3; part++)
        {
            double middle = box.Sum(color => color.Color.GetPart(part) * color.Weight) / weight;
            double spread = box.Sum(color => Math.Pow(color.Color.GetPart(part) - middle, 2) * color.Weight);
            widest = spread > widest.Spread ? (part, spread) : widest;
        }

        return widest;
    }

    /// <summary>Finds where both halves of a box have the same weight. Neither is empty.</summary>
    private static int FindMiddle(List<Counted> sorted)
    {
        double half = sorted.Sum(color => color.Weight) / 2d;
        double weight = 0d;

        for (int index = 0; index < sorted.Count - 1; index++)
        {
            weight += sorted[index].Weight;

            if (weight >= half)
            {
                return index + 1;
            }
        }

        return sorted.Count - 1;
    }

    private static Rgb FindAverage(List<Counted> box)
    {
        double weight = box.Sum(color => color.Weight);
        return new Rgb(FindPart(0), FindPart(1), FindPart(2));

        byte FindPart(int part)
        {
            return (byte)Math.Round(box.Sum(color => color.Color.GetPart(part) * color.Weight) / weight);
        }
    }

    private readonly record struct Counted(Rgb Color, double Weight);
}
