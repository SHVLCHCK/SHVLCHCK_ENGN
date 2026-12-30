// 261229_code
// 261229_documentation
using Shvlchck.Editors.SFXEDTR.Manual;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The animations of the manual are small, never end, and do not flash too often. A test also reads back what the program writes.</summary>
public sealed class AnimationTests
{
    private const int MostBytes = 2 * 1024 * 1024;

    /// <summary>More than this many flashes in one second can make people ill.</summary>
    private const int MostFlashes = 3;

    /// <summary>A change of brightness by a tenth of the brightest white counts, when it goes back again.</summary>
    private const float LeastChange = 0.1f;

    private const int FieldsAcross = 4;

    public static TheoryData<string> Animations => [.. ManualPicture.All.Select(picture => picture.File).Where(file => file.EndsWith(".gif", StringComparison.Ordinal))];

    [Theory]
    [MemberData(nameof(Animations))]
    public void ItIsSmallGoesOnAndDoesNotFlash(string file)
    {
        byte[] contents = File.ReadAllBytes(Path.Combine(ManualFiles.Folder, file));

        Assert.True(contents.Length < MostBytes, $"{file} has {contents.Length} bytes.");
        Assert.True(GifFile.Loops(contents), $"{file} ends.");
        int flashes = CountFlashes(GifFile.Read(contents));
        Assert.True(flashes <= MostFlashes, $"{file} flashes {flashes} times in one second.");
    }

    [Theory]
    [InlineData(10, 5)]
    [InlineData(50, 1)]
    public void FlashesAreCounted(int hundredths, int flashes)
    {
        Shot[] shots = [.. Enumerable.Range(0, 20).Select(index => new Shot(CreatePlain(index % 2 == 0 ? (byte)0 : (byte)255), hundredths))];

        Assert.Equal(flashes, CountFlashes(shots));
    }

    [Fact]
    public void AnAnimationIsReadAsItWasWritten()
    {
        Shot[] shots = [.. Enumerable.Range(0, 5).Select(index => new Shot(CreateColorful(index), 4 + index))];

        IReadOnlyList<Shot> read = GifFile.Read(GifFile.Write(shots));

        Assert.Equal(shots.Select(shot => shot.Hundredths), read.Select(shot => shot.Hundredths));
        Assert.All(shots.Zip(read), pair => Assert.Equal(pair.First.Picture.Colors.ToArray(), pair.Second.Picture.Colors.ToArray()));
    }

    private static Pixels CreatePlain(byte brightness)
    {
        Pixels picture = new(16, 16);
        picture.Colors.Fill(new Rgb(brightness, brightness, brightness));
        return picture;
    }

    /// <summary>Many different rows of numbers, so that the codes in the file get long and begin anew.</summary>
    private static Pixels CreateColorful(int moment)
    {
        Pixels picture = new(200, 150);

        for (int index = 0; index < picture.Colors.Length; index++)
        {
            int step = ((index * 7919) + (index / 13) + moment) % 200;
            picture.Colors[index] = new Rgb((byte)(step % 10 * 25), (byte)(step / 10 * 12), 0);
        }

        return picture;
    }

    /// <summary>Counts how often a sixteenth of the picture gets brighter and darker again, in the worst second. The end is followed by the beginning.</summary>
    private static int CountFlashes(IReadOnlyList<Shot> shots)
    {
        Shot[] twice = [.. shots, .. shots];
        float[][] brightness = [.. twice.AsParallel().AsOrdered().Select(shot => MeasureFields(shot.Picture))];
        return Enumerable.Range(0, FieldsAcross * FieldsAcross).Max(field => CountInWorstSecond(twice, [.. brightness.Select(fields => fields[field])]));
    }

    private static int CountInWorstSecond(Shot[] shots, float[] brightness)
    {
        const int Second = 100;
        List<int> turns = [];
        float turningPoint = brightness[0];
        int direction = 0;
        int now = 0;

        for (int index = 1; index < shots.Length; index++)
        {
            now += shots[index - 1].Hundredths;
            float change = brightness[index] - turningPoint;

            if (Math.Sign(change) == direction)
            {
                // It goes on in the same way, so the next turn is counted from here.
                turningPoint = brightness[index];
            }
            else if (MathF.Abs(change) >= LeastChange)
            {
                turns.Add(now);
                turningPoint = brightness[index];
                direction = Math.Sign(change);
            }
        }

        // One flash is a change and the way back.
        return turns.Select(from => turns.Count(turn => turn >= from && turn < from + Second) / 2).DefaultIfEmpty().Max();
    }

    private static float[] MeasureFields(Pixels picture)
    {
        float[] sums = new float[FieldsAcross * FieldsAcross];
        int[] counts = new int[sums.Length];

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                int field = (y * FieldsAcross / picture.Height * FieldsAcross) + (x * FieldsAcross / picture.Width);
                sums[field] += MeasureLight(picture[x, y]);
                counts[field]++;
            }
        }

        return [.. sums.Zip(counts, (sum, count) => sum / count)];
    }

    private static float MeasureLight(Rgb color)
    {
        return (0.2126f * ToLight(color.Red)) + (0.7152f * ToLight(color.Green)) + (0.0722f * ToLight(color.Blue));

        static float ToLight(byte part)
        {
            return MathF.Pow(part / 255f, 2.2f);
        }
    }
}
