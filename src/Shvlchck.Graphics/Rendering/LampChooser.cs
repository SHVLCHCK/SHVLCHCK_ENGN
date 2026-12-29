// 261229_code
// 261229_documentation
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
        if (lamps.IsEmpty)
        {
            return 0;
        }

        (Vector3 toRight, Vector3 toTop) = camera.GetWaysToEdges(aspectRatio);
        Vector2 slopes = new(toRight.Length(), toTop.Length());
        StartMeasuring(lamps.Length);

        for (int index = 0; index < lamps.Length; index++)
        {
            importances[index] = Measure(lamps[index], camera.Eye!.Value) * FindShareInView(lamps[index], camera, slopes);
            Remember(importances[index]);
        }

        return FillPlaces(lamps, places);
    }

    /// <summary>Fills the places for a view from one place to all sides.</summary>
    /// <param name="lamps">All lamps that the game drew.</param>
    /// <param name="viewer">Where that is.</param>
    /// <param name="places">The places.</param>
    /// <returns>How many places are used.</returns>
    public int ChooseAround(ReadOnlySpan<Lamp> lamps, Vector3 viewer, Span<LampLight> places)
    {
        StartMeasuring(lamps.Length);

        for (int index = 0; index < lamps.Length; index++)
        {
            importances[index] = Measure(lamps[index], viewer);
            Remember(importances[index]);
        }

        return FillPlaces(lamps, places);
    }

    /// <summary>Gives a place to each lamp that matters more than the first one without a place.</summary>
    private int FillPlaces(ReadOnlySpan<Lamp> lamps, Span<LampLight> places)
    {
        float limit = highest[^1];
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

    /// <summary>Finds how much a lamp matters for a viewer: how bright it is, and how large its light looks.</summary>
    private static float Measure(in Lamp lamp, Vector3 viewer)
    {
        Vector3 fromEye = lamp.Position - viewer;
        float brightness = Vector3.Dot(ColorScale.ToLinear(lamp.Color), EyeWeights) * lamp.Strength;
        return brightness * (lamp.Reach / (lamp.Reach + fromEye.Length()));
    }

    /// <summary>Finds how much of the light of a lamp is in view, from 0 to 1.</summary>
    private static float FindShareInView(in Lamp lamp, in CameraPose camera, Vector2 slopes)
    {
        Vector3 fromEye = lamp.Position - camera.Eye!.Value;

        // How far the middle of the lamp is inside the nearest edge of the view, or outside when it is below 0.
        float ahead = Vector3.Dot(fromEye, camera.Forward);
        float inside = MathF.Min(
            FindWayToEdge(ahead, Vector3.Dot(fromEye, camera.Right), slopes.X),
            FindWayToEdge(ahead, Vector3.Dot(fromEye, camera.Up), slopes.Y));
        return Math.Clamp((inside + lamp.Reach) / lamp.Reach, 0f, 1f);
    }

    private static float FindWayToEdge(float ahead, float aside, float slope)
    {
        return ((ahead * slope) - MathF.Abs(aside)) / MathF.Sqrt(1f + (slope * slope));
    }

    private void StartMeasuring(int lampCount)
    {
        if (importances.Length < lampCount)
        {
            importances = new float[Math.Max(lampCount, importances.Length * 2)];
        }

        Array.Clear(highest);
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
