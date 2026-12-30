// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>How the editor moves an effect, as a game would move one that belongs to something. No file has it.</summary>
internal enum EffectPathKind
{
    StandsStill,
    ThereAndBack,
    InAnArc,
    Around,
}

/// <summary>Finds where an effect is that moves between two points.</summary>
internal static class EffectPath
{
    private const float LeastSeconds = 0.3f;
    private const float ArcHeight = 0.4f;

    /// <summary>Gives where the effect is.</summary>
    /// <param name="kind">How it moves.</param>
    /// <param name="start">The first point.</param>
    /// <param name="way">The way from there to the second point.</param>
    /// <param name="speed">How fast it is, in units each second.</param>
    /// <param name="seconds">How long it has moved.</param>
    /// <param name="isUpright">Whether it circles in the plane of the view, as in a flat world, and not along the ground.</param>
    public static Vector3 Find(EffectPathKind kind, Vector3 start, Vector3 way, float speed, float seconds, bool isUpright)
    {
        float length = way.Length();

        if (kind == EffectPathKind.StandsStill || length == 0f)
        {
            return start;
        }

        if (kind == EffectPathKind.Around)
        {
            Vector3 axis = isUpright ? Vector3.UnitZ : Vector3.UnitY;
            return start + Vector3.Transform(way, Quaternion.CreateFromAxisAngle(axis, seconds * speed / length));
        }

        float rounds = seconds / MathF.Max(LeastSeconds, length / speed) % 2f;
        float share = rounds <= 1f ? rounds : 2f - rounds;
        float up = kind == EffectPathKind.InAnArc ? 4f * ArcHeight * length * share * (1f - share) : 0f;
        return start + (way * share) + new Vector3(0f, up, 0f);
    }
}
