// 270102_code
// 270102_documentation
using Shvlchck.Graphics.Fonts;

namespace Shvlchck.Graphics.Tests;

public sealed class EdgeDistancesTests
{
    private const int Size = 24;
    private const int Reach = 8;

    /// <summary>A square whose edge lies exactly between two pixels. No pixel is half covered there, so the edge is found half a pixel too far away on both sides.</summary>
    [Fact]
    public void ADistanceSaysHowFarTheEdgeIsOnBothSides()
    {
        byte[] distances = EdgeDistances.Find(CreateSquare(byte.MaxValue), Size, Size, Reach);

        // The square goes from 8 to 15, and 255 stands for 16 pixels.
        Assert.Equal(1f, Read(distances, 8, 12), 0.1f);
        Assert.Equal(-1f, Read(distances, 7, 12), 0.1f);
        Assert.Equal(3f, Read(distances, 10, 12), 0.1f);
        Assert.Equal(-5f, Read(distances, 3, 12), 0.1f);

        // At a corner the way is slanted.
        Assert.Equal(-3f * MathF.Sqrt(2f), Read(distances, 5, 5), 0.1f);
    }

    [Fact]
    public void AHalfCoveredPixelMovesTheEdgeByHalfAPixel()
    {
        byte[] coverage = CreateSquare(byte.MaxValue);

        for (int y = 8; y < 16; y++)
        {
            coverage[(y * Size) + 7] = 128;
        }

        byte[] distances = EdgeDistances.Find(coverage, Size, Size, Reach);

        Assert.Equal(0f, Read(distances, 7, 12), 0.1f);
        Assert.Equal(1f, Read(distances, 8, 12), 0.1f);
    }

    [Fact]
    public void WhatIsFartherThanTheReachIsAllTheSame()
    {
        byte[] distances = EdgeDistances.Find(new byte[Size * Size], Size, Size, Reach);

        Assert.All(distances, distance => Assert.Equal(0, distance));
    }

    private static float Read(byte[] distances, int x, int y)
    {
        return ((distances[(y * Size) + x] / 255f) - 0.5f) * 2f * Reach;
    }

    private static byte[] CreateSquare(byte coverage)
    {
        byte[] pixels = new byte[Size * Size];

        for (int y = 8; y < 16; y++)
        {
            pixels.AsSpan((y * Size) + 8, 8).Fill(coverage);
        }

        return pixels;
    }
}
