// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary.Coloring;

namespace Shvlchck.PictureLibrary.Tests.Coloring;

public sealed class QuickRecolorTests
{
    /// <summary>A file can hold it exactly, so nothing is rounded.</summary>
    private static readonly Color Purple = DataColorConverter.Read("#9933b2")!.Value;

    /// <summary>Pixel art has only the tones themselves, so nothing has to be guessed.</summary>
    [Theory]
    [InlineData("red-house")]
    [InlineData("bush")]
    [InlineData("well")]
    public void PixelArtIsTheSameAsDrawnFromItsRecipe(string name)
    {
        Example example = new(name);

        Assert.Equal(example.DrawExactly().ToPng(), example.Quick.Draw(example.Changed).ToPng());
    }

    [Fact]
    public void ACartoonComesCloseToItsDrawing()
    {
        Example example = new("cartoon-chest");
        Image exact = example.DrawExactly();

        float quick = FindDifference(example.Quick.Draw(example.Changed), exact);

        Assert.True(quick < FindDifference(example.Sheet, exact) / 5f, $"The difference is {quick}.");
    }

    [Theory]
    [InlineData("red-house")]
    [InlineData("cartoon-chest")]
    public void TheFirstColorsChangeNothing(string name)
    {
        Example example = new(name);

        Assert.Equal(example.Sheet.ToPng(), example.Quick.Draw(example.First).ToPng());
    }

    /// <summary>The line around a cartoon is in no color that somebody can change, so it must not get one.</summary>
    [Theory]
    [InlineData("cartoon-rope")]
    [InlineData("side-beetle")]
    public void TheLineAroundAPictureStays(string name)
    {
        Example example = new(name);
        Image quick = example.Quick.Draw(example.Changed);
        Color line = name == "side-beetle" ? example.First.Groups.Single(group => group.Path == "outline").Color : example.First.FixedColors.Single();
        int count = 0;

        for (int pixel = 0; pixel < quick.Width * quick.Height; pixel++)
        {
            (int x, int y) = (pixel % quick.Width, pixel / quick.Width);

            if (example.Sheet.GetPixel(x, y) == line)
            {
                Assert.Equal(line, quick.GetPixel(x, y));
                count++;
            }
        }

        Assert.NotEqual(0, count);
    }

    [Fact]
    public void WhatIsSeeThroughStaysSo()
    {
        Example example = new("cartoon-chest");
        Image quick = example.Quick.Draw(example.Changed);

        for (int y = 0; y < quick.Height; y++)
        {
            for (int x = 0; x < quick.Width; x++)
            {
                Assert.Equal(example.Sheet.GetPixel(x, y).Alpha, quick.GetPixel(x, y).Alpha);
            }
        }
    }

    [Fact]
    public void AColorBetweenTwoTonesStaysBetweenThem()
    {
        Vector3[] tones = [Vector3.Zero, Vector3.UnitX, Vector3.One];

        ToneMixture mixture = ToneMixture.Find(new Vector3(0.25f, 0f, 0f), tones, [0, 0, 1]);
        Vector3 changed = mixture.Mix([Vector3.Zero, Vector3.UnitY, Vector3.One]);

        Assert.Equal(0f, Vector3.Distance(new Vector3(0f, 0.25f, 0f), changed), 0.001f);
    }

    /// <summary>A lighter spot on a material stays as much lighter.</summary>
    [Fact]
    public void WhatIsMissingToAToneIsKept()
    {
        ToneMixture mixture = ToneMixture.Find(new Vector3(0.5f, 0.1f, 0f), [new Vector3(0.5f, 0f, 0f)], [0]);

        Assert.Equal(0f, Vector3.Distance(new Vector3(0f, 0.1f, 0.5f), mixture.Mix([new Vector3(0f, 0f, 0.5f)])), 0.001f);
    }

    /// <summary>Finds how far two pictures of the same size are apart, from 0 to 1 for a pixel.</summary>
    private static float FindDifference(Image one, Image other)
    {
        float sum = 0f;

        for (int y = 0; y < one.Height; y++)
        {
            for (int x = 0; x < one.Width; x++)
            {
                (Color first, Color second) = (one.GetPixel(x, y), other.GetPixel(x, y));
                sum += second.Alpha * (MathF.Abs(first.Red - second.Red) + MathF.Abs(first.Green - second.Green) + MathF.Abs(first.Blue - second.Blue)) / 3f;
            }
        }

        return sum / (one.Width * one.Height);
    }

    /// <summary>A picture of the library whose largest color becomes purple.</summary>
    private sealed class Example
    {
        private readonly string name;
        private readonly PictureRecolor recolor;

        public Example(string name)
        {
            this.name = name;
            using GameData data = GameData.OpenFolder(RealLibrary.Folder);
            recolor = PictureRecolor.Read(data, RealLibrary.Shelf.FindByName(name)!);
            Sheet = Image.Load(data, LibraryPictures.GetPath(name, $"{name}.png"));
            First = recolor.ReadColors().SortBy([Sheet]);
            Changed = First.With(First.Groups[0].WithColor(Purple));
            Quick = new QuickRecolor(Sheet, First);
        }

        public Image Sheet { get; }

        public RecipeColors First { get; }

        public RecipeColors Changed { get; }

        public QuickRecolor Quick { get; }

        public Image DrawExactly()
        {
            return Image.FromPng(recolor.Draw(Changed, name)[$"{name}.png"], name);
        }
    }
}
