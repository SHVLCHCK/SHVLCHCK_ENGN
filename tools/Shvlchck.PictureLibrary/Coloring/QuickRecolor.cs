// 270101_code
// 270101_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.PictureLibrary.Coloring;

/// <summary>
/// Changes the colors of a finished picture at once, without its recipe. Each of its pixels has one tone, or lies between two of them, as at a
/// smooth edge. It comes close to what <see cref="PictureRecolor"/> draws, and shows a new color while that is still drawn.
/// </summary>
internal sealed class QuickRecolor
{
    private readonly int width;
    private readonly int height;

    /// <summary>Every color of the picture once, and for each pixel the number of its color.</summary>
    private readonly Color[] palette;
    private readonly int[] pixels;
    private readonly ToneMixture[] mixtures;

    /// <summary>Looks at every color of a picture. It takes a moment, and changing the colors afterward does not.</summary>
    /// <param name="picture">The picture, or a part of it, with the first colors.</param>
    /// <param name="first">The colors that it has.</param>
    public QuickRecolor(Image picture, RecipeColors first)
    {
        (width, height) = (picture.Width, picture.Height);
        Dictionary<Color, int> numbers = [];
        pixels = new int[width * height];

        for (int pixel = 0; pixel < pixels.Length; pixel++)
        {
            ref int number = ref CollectionsMarshal.GetValueRefOrAddDefault(numbers, picture.GetPixel(pixel % width, pixel / width), out bool isKnown);
            number = isKnown ? number : numbers.Count - 1;
            pixels[pixel] = number;
        }

        palette = [.. numbers.Keys];
        mixtures = new ToneMixture[palette.Length];
        Vector3[] tones = ListTones(first);
        int[] materials = [.. first.ListAll().Select(color => color.Material)];
        Parallel.For(0, palette.Length, number => mixtures[number] = ToneMixture.Find(GetParts(palette[number]), tones, materials));
    }

    /// <summary>Gives the picture other colors.</summary>
    /// <param name="colors">The new colors, in the same order as the first ones.</param>
    public Image Draw(RecipeColors colors)
    {
        Vector3[] tones = ListTones(colors);
        Color[] changed = [.. palette.Zip(mixtures, (old, mixture) => Change(old, mixture, tones))];
        Image result = new(width, height);

        for (int pixel = 0; pixel < pixels.Length; pixel++)
        {
            result.SetPixel(pixel % width, pixel / width, changed[pixels[pixel]]);
        }

        return result;
    }

    /// <summary>A new color changes nothing at how see-through a pixel is, and nothing at all where there is none.</summary>
    private static Color Change(Color old, ToneMixture mixture, Vector3[] tones)
    {
        if (old.Alpha == 0f)
        {
            return old;
        }

        Vector3 parts = mixture.Mix(tones);
        return new Color(parts.X, parts.Y, parts.Z, old.Alpha);
    }

    private static Vector3[] ListTones(RecipeColors colors)
    {
        return [.. colors.ListAll().Select(color => GetParts(color.Color))];
    }

    private static Vector3 GetParts(Color color)
    {
        return new Vector3(color.Red, color.Green, color.Blue);
    }
}
