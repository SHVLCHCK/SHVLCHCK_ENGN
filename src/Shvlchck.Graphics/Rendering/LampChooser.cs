// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Chooses the lamps in space that a picture shows, when a game draws more than fit into it.</summary>
/// <remarks>
/// It remembers nothing, so the same picture always gets the same lamps. Every step is smooth: a lamp that is about to lose its place has
/// gone out before, and one that gets a place starts dark. So nothing jumps when the camera or a lamp moves.
/// </remarks>
internal sealed class LampChooser
{
    /// <summary>A lamp shines fully when it matters this much more than the first one without a place.</summary>
    private const float FadeShare = 0.25f;

    /// <summary>How bright each color looks to the eye.</summary>
    private static readonly Vector3 EyeWeights = new(0.2126f, 0.7152f, 0.0722f);

    /// <summary>The highest numbers so far, from high to low, with one more than there are places.</summary>
    private readonly float[] highest = new float[Lamp.MostInSpace + 1];
    private float[] importances = [];

    /// <summary>Fills the places of a picture.</summary>
    /// <param name="lamps">All lamps that the game drew.</param>
    /// <param name="camera">The camera, which must have a perspective view.</param>
    /// <param name="aspectRatio">How many times wider than high the picture is.</param>
    /// <param name="places">The places.</param>
    /// <returns>How many places are used.</returns>
    public int Choose(ReadOnlySpan<Lamp> lamps, in CameraPose camera, float aspectRatio, Span<LampLight> places)
    {
        float limit = MeasureAll(lamps, camera, aspectRatio);
        int count = 0;

        for (int index = 0; index < lamps.Length; index++)
        {
            float weight = FindWeight(importances[index], limit);

            if (weight > 0f)
            {
                places[count] = LampLight.From(lamps[index], weight);
                count++;
            }
        }

        return count;
    }

    /// <summary>Gives how much of a lamp the picture shows, from 0 to 1.</summary>
    /// <param name="importance">How much it matters.</param>
    /// <param name="limit">How much the first lamp without a place matters, or 0 when there is a place for all.</param>
    private static float FindWeight(float importance, float limit)
    {
        if (importance <= limit)
        {
            return 0f;
        }

        return limit == 0f ? 1f : MathF.Min(((importance / limit) - 1f) / FadeShare, 1f);
    }

    /// <summary>Finds how much a lamp matters for a picture: how bright it is, how large its light looks, and how much of it is in view.</summary>
    private static float Measure(in Lamp lamp, in CameraPose camera, Vector2 slopes)
    {
        Vector3 fromEye = lamp.Position - camera.Eye!.Value;
        float brightness = Vector3.Dot(ColorScale.ToLinear(lamp.Color), EyeWeights) * lamp.Strength;
        float lookOfSize = lamp.Reach / (lamp.Reach + fromEye.Length());

        // How far the middle of the lamp is inside the nearest edge of the view, or outside when it is below 0.
        float ahead = Vector3.Dot(fromEye, camera.Forward);
        float inside = MathF.Min(
            FindWayToEdge(ahead, Vector3.Dot(fromEye, camera.Right), slopes.X),
            FindWayToEdge(ahead, Vector3.Dot(fromEye, camera.Up), slopes.Y));
        float inView = Math.Clamp((inside + lamp.Reach) / lamp.Reach, 0f, 1f);
        return brightness * lookOfSize * inView;
    }

    private static float FindWayToEdge(float ahead, float aside, float slope)
    {
        return ((ahead * slope) - MathF.Abs(aside)) / MathF.Sqrt(1f + (slope * slope));
    }

    /// <summary>Measures every lamp, and gives how much the first one without a place matters, or 0 when all have one.</summary>
    private float MeasureAll(ReadOnlySpan<Lamp> lamps, in CameraPose camera, float aspectRatio)
    {
        if (importances.Length < lamps.Length)
        {
            importances = new float[Math.Max(lamps.Length, importances.Length * 2)];
        }

        (Vector3 toRight, Vector3 toTop) = camera.GetWaysToEdges(aspectRatio);
        Vector2 slopes = new(toRight.Length(), toTop.Length());
        Array.Clear(highest);

        for (int index = 0; index < lamps.Length; index++)
        {
            importances[index] = Measure(lamps[index], camera, slopes);
            Remember(importances[index]);
        }

        return highest[^1];
    }

    /// <summary>Puts a number where it belongs among the highest ones, and drops the lowest.</summary>
    private void Remember(float importance)
    {
        if (importance <= highest[^1])
        {
            return;
        }

        int place = highest.Length - 1;

        while (place > 0 && highest[place - 1] < importance)
        {
            highest[place] = highest[place - 1];
            place--;
        }

        highest[place] = importance;
    }
}
