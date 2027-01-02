// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Jpg;

namespace Shvlchck.Graphics.Tests;

public sealed class JpgDecoderTests
{
    /// <summary>A picture of 20 by 12 pixels with soft colors, which Windows saved. It keeps the colors in half the size.</summary>
    private const string SavedByWindows =
        "/9j/4AAQSkZJRgABAQEAYABgAAD/2wBDAAQCAwMDAgQDAwMEBAQEBQkGBQUFBQsICAYJDQsNDQ0LDAwOEBQRDg8TDwwMEhgSExUWFxcXDhEZGxkWGhQWFxb/2wBDAQQEBAUFBQoGBgoWDwwPFhYWFhYWFhYWFhYWFhYWFhYWFhYWFhYWFhYWFhYWFhYWFhYWFhYWFhYWFhYWFhYWFhb/wAARCAAMABQDASIAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAECAxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq8vP09fb3+Pn6/9oADAMBAAIRAxEAPwDR0HxP9395+tdroPif7v7z9a+c9B1C6+X567TQdQuvl+erw3COH8jweGuHqPun0JZ+J/3A/efrRXk9nqF15A+eivWXCOHt0P1unw9R5Ef/2Q==";

    /// <summary>The expected colors are those that Windows itself reads from the file.</summary>
    [Theory]
    [InlineData(0, 0, 47, 214, 65)]
    [InlineData(10, 6, 130, 150, 141)]
    [InlineData(19, 11, 198, 97, 201)]
    [InlineData(3, 9, 68, 113, 118)]
    [InlineData(17, 2, 191, 196, 156)]
    public void APictureFromAnotherProgramHasTheSameColorsAsThere(int x, int y, int red, int green, int blue)
    {
        Image image = Image.Read(Convert.FromBase64String(SavedByWindows), "test.jpg");

        Assert.Equal((20, 12), (image.Width, image.Height));
        PackedColor pixel = PackedColor.From(image.GetPixel(x, y));
        Assert.InRange(pixel.Red, red - 3, red + 3);
        Assert.InRange(pixel.Green, green - 3, green + 3);
        Assert.InRange(pixel.Blue, blue - 3, blue + 3);
        Assert.Equal(255, pixel.Alpha);
    }

    [Fact]
    public void AnEvenBlockHasOneBrightness()
    {
        byte[] file = new JpgFileBuilder().AddTables().AddHeader(3, 2, 0x11).StartScan(1).AddBlock(8 * 50).Build();

        Assert.All(ReadPixels(file, 6), pixel => Assert.Equal(new PackedColor(178, 178, 178, 255), pixel));
    }

    /// <summary>The standard says what a block means with one sum. This is that sum, much slower than the engine does it.</summary>
    [Fact]
    public void ABlockIsTheSumOfItsWaves()
    {
        Random random = new(5);

        for (int round = 0; round < 50; round++)
        {
            int first = random.Next(-300, 300);
            int[] others = [.. Enumerable.Range(0, 63).Select(_ => random.Next(3) == 0 ? random.Next(-60, 61) : 0)];
            PackedColor[] pixels = ReadPixels(
                new JpgFileBuilder().AddTables().AddHeader(8, 8, 0x11).StartScan(1).AddBlock(first, others).Build(), 64);

            for (int place = 0; place < 64; place++)
            {
                double expected = Math.Clamp(SumWaves([first, .. others], place % 8, place / 8) + 128, 0, 255);
                Assert.InRange(pixels[place].Red, expected - 1.01, expected + 1.01);
            }
        }
    }

    [Fact]
    public void ThePartsForTheColorAreMixedIntoThePicture()
    {
        // A brightness of 128, with more red and less blue.
        byte[] file = new JpgFileBuilder().AddTables().AddHeader(8, 8, 0x11, 0x11, 0x11).StartScan(1, 2, 3)
            .AddBlock(0).AddBlock(8 * -40).AddBlock(8 * 60)
            .Build();

        Assert.All(ReadPixels(file, 64), pixel => Assert.Equal(new PackedColor(212, 99, 57, 255), pixel));
    }

    [Fact]
    public void AFileCanSayThatItHasRedGreenAndBlue()
    {
        byte[] file = new JpgFileBuilder().AddPart(0xEE, [.. "Adobe"u8, 0, 100, 0, 0, 0, 0, 0])
            .AddTables().AddHeader(8, 8, 0x11, 0x11, 0x11).StartScan(1, 2, 3)
            .AddBlock(0).AddBlock(8 * -40).AddBlock(8 * 60)
            .Build();

        Assert.Equal(new PackedColor(128, 88, 188, 255), ReadPixels(file, 64)[0]);
    }

    [Fact]
    public void ColorsInHalfTheSizeChangeSoftly()
    {
        byte[] file = new JpgFileBuilder().AddTables().AddHeader(32, 16, 0x22, 0x11, 0x11).StartScan(1, 2, 3)
            .AddBlock(0).AddBlock(0).AddBlock(0).AddBlock(0).AddBlock(0).AddBlock(0)
            .AddBlock(0).AddBlock(0).AddBlock(0).AddBlock(0).AddBlock(0).AddBlock(8 * 40)
            .Build();
        PackedColor[] row = ReadPixels(file, 32 * 16)[..32];

        Assert.Equal(128, row[14].Red);
        Assert.Equal(128 + 56, row[17].Red);
        Assert.Equal(128 + 14, row[15].Red);
        Assert.Equal(128 + 42, row[16].Red);
    }

    /// <summary>The middle of each part of the picture is where it belongs, whichever way the file keeps it.</summary>
    [Theory]
    [InlineData(0x11)]
    [InlineData(0x21)]
    [InlineData(0x12)]
    [InlineData(0x22)]
    [InlineData(0x41)]
    public void EverySizeOfTheColorsIsRead(byte sampling)
    {
        int blocks = (sampling >> 4) * (sampling & 0xF);
        int width = (sampling >> 4) * 8;
        int height = (sampling & 0xF) * 8;
        JpgFileBuilder builder = new JpgFileBuilder().AddTables().AddHeader(width * 2, height, sampling, 0x11, 0x11).StartScan(1, 2, 3);

        for (int unit = 0; unit < 2; unit++)
        {
            for (int block = 0; block < blocks; block++)
            {
                builder.AddBlock(0);
            }

            // The second unit adds the same to the one before, so it has twice as much red.
            builder.AddBlock(0).AddBlock(8 * 30);
        }

        Image image = Image.Read(builder.Build(), "test.jpg");

        Assert.Equal((width * 2, height), (image.Width, image.Height));
        Assert.Equal(128 + 42, PackedColor.From(image.GetPixel(0, 0)).Red);
        Assert.Equal(128 + 84, PackedColor.From(image.GetPixel((width * 2) - 1, height - 1)).Red);
    }

    [Fact]
    public void ThePartsOfAPictureCanComeOneAfterTheOther()
    {
        byte[] file = new JpgFileBuilder().AddTables().AddHeader(9, 8, 0x21, 0x11, 0x11)
            .StartScan(1).AddBlock(0).AddBlock(8 * 10).EndScan()
            .StartScan(2).AddBlock(0).EndScan()
            .StartScan(3).AddBlock(8 * 30)
            .Build();
        PackedColor[] pixels = ReadPixels(file, 72);

        Assert.Equal(128 + 42, pixels[0].Red);
        Assert.Equal(138 + 42, pixels[8].Red);
    }

    [Fact]
    public void TheBrightnessBeginsAnewAfterARestart()
    {
        byte[] file = new JpgFileBuilder().AddTables().AddPart(0xDD, 0, 1).AddHeader(24, 8, 0x11).StartScan(1)
            .AddBlock(80).AddRestart(0).AddBlock(160).AddRestart(1).AddBlock(-80)
            .Build();
        PackedColor[] pixels = ReadPixels(file, 192);

        Assert.Equal([138, 148, 118], new[] { pixels[0], pixels[8], pixels[16] }.Select(pixel => (int)pixel.Red));
    }

    [Fact]
    public void WhatIsInTheFileDecidesAndNotItsName()
    {
        Assert.Equal(20, Image.Read(Convert.FromBase64String(SavedByWindows), "test.png").Width);
        Assert.Equal(3, Image.Read(new Image(3, 2).ToPng(), "test.jpg").Width);
    }

    [Theory]
    [InlineData(0xC2, "progressive JPG")]
    [InlineData(0xC3, "rare kind of JPG")]
    [InlineData(0xC9, "rare kind of JPG")]
    public void OtherKindsOfJpgAreRefusedWithAdvice(byte marker, string expected)
    {
        AssertFails(expected, new JpgFileBuilder().AddTables().AddPart(marker, JpgFileBuilder.CreateHeader(8, 8, 0x11)).Build());
    }

    [Fact]
    public void AProgressiveFileSaysWhatToDo()
    {
        AssertFails(
            "save it again as a JPG, with the choice \"progressive\" turned off",
            new JpgFileBuilder().AddPart(0xC2, JpgFileBuilder.CreateHeader(8, 8, 0x11)).Build());
    }

    [Fact]
    public void WrongHeadersAreRefused()
    {
        AssertFails("four colors of a printer", new JpgFileBuilder().AddHeader(8, 8, 0x11, 0x11, 0x11, 0x11).Build());
        AssertFails("2 parts for its colors", new JpgFileBuilder().AddHeader(8, 8, 0x11, 0x11).Build());
        AssertFails("has no size", new JpgFileBuilder().AddHeader(8, 0, 0x11).Build());
        AssertFails("the largest size is 16384", new JpgFileBuilder().AddHeader(20000, 8, 0x11).Build());
        AssertFails("impossible number of samples", new JpgFileBuilder().AddHeader(8, 8, 0x01).Build());
        AssertFails("header is too short", new JpgFileBuilder().AddPart(0xC0, 8, 0, 8).Build());
        AssertFails("two headers", new JpgFileBuilder().AddTables().AddHeader(8, 8, 0x11).AddHeader(8, 8, 0x11).Build());
        AssertFails(
            "12 bits for each color", new JpgFileBuilder().AddPart(0xC1, [12, .. JpgFileBuilder.CreateHeader(8, 8, 0x11)[1..]]).Build());
    }

    [Fact]
    public void WrongTablesAndPixelsAreRefused()
    {
        AssertFails("table in it is not complete", new JpgFileBuilder().AddPart(0xDB, 0, 1, 2).Build());
        AssertFails("table in it is not complete", new JpgFileBuilder().AddPart(0xC4, 0, 200).Build());
        AssertFails("too many codes", new JpgFileBuilder().AddPart(0xC4, [0, 3, .. new byte[15], 1, 2, 3]).Build());
        AssertFails("pixels come before its header", new JpgFileBuilder().AddTables().StartScan(1).Build());
        AssertFails("table that it needs is missing", new JpgFileBuilder().AddHeader(8, 8, 0x11).StartScan(1).AddBits(0, 64).Build());
        AssertFails("the header does not have", new JpgFileBuilder().AddTables().AddHeader(8, 8, 0x11).StartScan(7).AddBlock(0).Build());
        AssertFails("cannot be unpacked", new JpgFileBuilder().AddTables().AddHeader(8, 8, 0x11).StartScan(1).AddBits(0b1110, 4).AddBits(0, 64).Build());
        AssertFails("few pixels", new JpgFileBuilder().AddTables().AddHeader(8, 8, 0x11).Build());
        AssertFails("does not belong there", [0xFF, 0xD8, 0xFF, 0xFE, 0, 2, 7, 7]);
    }

    [Fact]
    public void ABlockWithTooManyNumbersIsRefused()
    {
        JpgFileBuilder builder = new JpgFileBuilder().AddTables().AddHeader(8, 8, 0x11).StartScan(1).AddBits(0, 4);

        for (int zeros = 0; zeros < 5; zeros++)
        {
            // The second code means 16 zeros.
            builder.AddBits(1, 8);
        }

        AssertFails("too long", builder.Build());
    }

    /// <summary>Without this check, a file of a few bytes could take gigabytes of memory.</summary>
    [Fact]
    public void ATinyFileThatClaimsToBeEnormousIsRefused()
    {
        AssertFails("few pixels", new JpgFileBuilder().AddTables().AddHeader(16000, 16000, 0x11).StartScan(1).AddBlock(0).Build());
    }

    [Fact]
    public void AFileThatEndsTooEarlyIsRefusedWhereverItEnds()
    {
        byte[] file = Convert.FromBase64String(SavedByWindows);

        for (int length = 0; length < file.Length; length++)
        {
            byte[] shortFile = file[..length];
            Assert.Throws<ShvlchckException>(() => Image.Read(shortFile, "test.jpg"));
        }
    }

    /// <summary>Whatever is wrong in a file, the engine either reads it or says so. It never ends in another way.</summary>
    [Fact]
    public void ADamagedFileIsReadOrRefused()
    {
        byte[] file = Convert.FromBase64String(SavedByWindows);
        Random random = new(11);

        for (int round = 0; round < 3000; round++)
        {
            byte[] damaged = [.. file];

            for (int change = 0; change < 3; change++)
            {
                damaged[random.Next(damaged.Length)] = (byte)random.Next(256);
            }

            Exception? error = Record.Exception(() => JpgDecoder.Decode(damaged, "test.jpg"));
            Assert.True(error is null or ShvlchckException, $"Round {round}: {error}");
        }
    }

    [Fact]
    public void ErrorsNameTheFileAndHaveACode()
    {
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => JpgDecoder.Decode([1, 2, 3], "hero.jpg"));

        Assert.Equal("SHV2003", error.Code);
        Assert.Contains("'hero.jpg'", error.Message);
        Assert.Contains("not a JPG picture", error.Message);
    }

    private static double SumWaves(int[] numbers, int x, int y)
    {
        double sum = 0;

        for (int index = 0; index < 64; index++)
        {
            int place = JpgFormat.ZigzagOrder[index];
            sum += numbers[index] * GetWave(place % 8, x) * GetWave(place / 8, y) / 4;
        }

        return sum;
    }

    private static double GetWave(int wave, int place)
    {
        return (wave == 0 ? 1 / Math.Sqrt(2) : 1) * Math.Cos(((2 * place) + 1) * wave * Math.PI / 16);
    }

    private static PackedColor[] ReadPixels(byte[] file, int count)
    {
        PackedColor[] pixels = [.. Image.Read(file, "test.jpg").Pixels.ToArray().Chunk(4).Select(pixel => PackedColor.FromBytes(pixel))];
        Assert.Equal(count, pixels.Length);
        return pixels;
    }

    private static void AssertFails(string expectedMessage, byte[] file)
    {
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => Image.Read(file, "test.jpg"));
        Assert.Contains(expectedMessage, error.Message);
    }
}
