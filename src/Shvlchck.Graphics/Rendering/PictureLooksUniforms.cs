// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What the looks of a picture were like when the game gave them to the frame, for PictureLooks.frag.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct PictureLooksUniforms
{
    /// <summary>The width of the picture for a height of 1, the seconds, a number for chance, and the height in pixels.</summary>
    public Vector4 Moment;
    public Vector4 Rain;
    public Vector4 Frost;
    public Vector4 FrostColor;
    public Vector4 Lens;
    public Vector4 Pixels;
    public Vector4 Night;
    public Vector4 NightMore;
    public Vector4 Danger;
    public Vector4 DangerMore;
    public Vector4 Film;
    public Vector4 FilmMore;
    public Vector4 Signal;
    public Vector4 Tv;
    public Vector4 TvMore;

    /// <summary>Whether anything can be seen of the looks.</summary>
    public readonly bool ChangesSomething => Rain.X > 0f || Frost.X > 0f || Lens.X > 0f || Lens.Y > 0f || Pixels.X > 0f || Night.W > 0f
        || Danger.W > 0f || Film.W > 0f || Signal.X > 0f || Tv.X > 0f;

    /// <param name="looks">The looks.</param>
    /// <param name="size">How large the picture is.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of the numbers is not possible.
    /// </exception>
    public static PictureLooksUniforms From(PictureLooks looks, ScreenSize size)
    {
        PictureLooksUniforms uniforms = new()
        {
            Moment = new Vector4(size.AspectRatio, looks.Seconds, looks.Chance, size.Height),
        };

        uniforms.AddLens(looks);
        uniforms.AddColors(looks, size);
        uniforms.AddScreen(looks);
        return uniforms;
    }

    private void AddLens(PictureLooks looks)
    {
        if (looks.Rain is RainOnLens rain)
        {
            rain.ThrowIfImpossible();
            Rain = new Vector4(rain.Strength, rain.Size, rain.Speed, rain.Mist);
        }

        if (looks.Frost is FrostOnLens frost)
        {
            frost.ThrowIfImpossible();
            Frost = new Vector4(frost.Strength, frost.Needles, frost.Thickness, 0f);
            FrostColor = AddStrength(frost.Color, 1f);
        }

        if (looks.Fisheye is FisheyeLens fisheye)
        {
            fisheye.ThrowIfImpossible();
            Lens.X = fisheye.Strength;
        }

        if (looks.Fringes is ColorFringes fringes)
        {
            fringes.ThrowIfImpossible();
            Lens.Y = fringes.Strength;
            Lens.Z = fringes.InMiddle;
        }
    }

    private void AddColors(PictureLooks looks, ScreenSize size)
    {
        if (looks.BigPixels is BigPixels pixels)
        {
            pixels.ThrowIfImpossible();

            // Each step makes them larger by the same factor, which looks like steady growing.
            float height = MathF.Round(size.Height * MathF.Pow(MathF.Min((float)pixels.Height / size.Height, 1f), pixels.Strength));
            bool isLarger = height < size.Height;
            Pixels = isLarger || (pixels.Strength > 0f && pixels.ColorSteps > 0) ? new Vector4(height, pixels.ColorSteps, 0f, 0f) : default;
        }

        if (looks.NightVision is NightVision night)
        {
            night.ThrowIfImpossible();
            Night = AddStrength(night.Color, night.Strength);
            NightMore = new Vector4(night.Grain, night.Boost, night.Glasses, 0f);
        }

        if (looks.Danger is DangerAtEdges danger)
        {
            danger.ThrowIfImpossible();
            float beat = 0.5f - (0.5f * MathF.Cos(looks.Seconds * danger.Beats * MathF.Tau));
            Danger = AddStrength(danger.Color, danger.Strength);
            DangerMore = new Vector4(danger.Reach, danger.Roughness, beat * beat, danger.BeatStrength);
        }
    }

    private void AddScreen(PictureLooks looks)
    {
        if (looks.Film is OldFilm film)
        {
            film.ThrowIfImpossible();
            Film = AddStrength(film.Color, film.Strength);
            FilmMore = new Vector4(film.Grain, film.Scratches, film.Unrest, film.DarkEdge);
        }

        if (looks.Signal is BrokenSignal signal)
        {
            signal.ThrowIfImpossible();
            Signal = new Vector4(signal.Strength, signal.Slip, signal.Fringes, signal.Blocks);
        }

        if (looks.Tv is OldTv tv)
        {
            tv.ThrowIfImpossible();
            Tv = new Vector4(tv.Strength, tv.Curve, tv.Lines, tv.LineCount);
            TvMore = new Vector4(tv.Softness, tv.Stripes, tv.DarkEdge, tv.Band);
        }
    }

    private static Vector4 AddStrength(Color color, float strength)
    {
        return new Vector4(color.Red, color.Green, color.Blue, strength);
    }
}
