// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Effects;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Leaves the marks of an effect where somebody drags the mouse over the ground.</summary>
internal sealed class MarkPen
{
    /// <summary>How far it is from one foot to the next, and from the middle to a foot on its side.</summary>
    private const float StepLength = 0.5f;
    private const float FootAside = 0.1f;

    /// <summary>A shorter way would only make more marks at the same place.</summary>
    private const float ShortestWay = 0.03f;
    private const float FastestInFog = 4f;

    private Vector2? last;
    private float rolled;
    private bool isLeft;

    /// <summary>Begins a new line, or ends the last one for null.</summary>
    public void Begin(Vector2? place)
    {
        last = place;
        rolled = 0f;
    }

    /// <summary>Goes on to a place.</summary>
    /// <param name="place">The X and Z.</param>
    /// <param name="marks">The marks of the effect.</param>
    /// <param name="trail">What remembers them.</param>
    /// <param name="seconds">How long the way took.</param>
    public void DrawTo(Vector2 place, EffectMarks marks, MarkTrail trail, float seconds)
    {
        if (last is not Vector2 from)
        {
            Begin(place);
            return;
        }

        if (marks.IsInFog)
        {
            Vector2 velocity = (place - from) / seconds;
            float speed = velocity.Length();
            trail.Stir(place, speed > FastestInFog ? velocity * (FastestInFog / speed) : velocity);
            last = place;
        }
        else if (marks.Shape == MarkShape.Foot)
        {
            WalkTo(place, from, trail);
        }
        else if (Vector2.Distance(from, place) >= ShortestWay)
        {
            trail.Press(from, place, isLeft: false, rolled);
            rolled += Vector2.Distance(from, place);
            last = place;
        }
    }

    /// <summary>Puts one foot after the other on the way.</summary>
    private void WalkTo(Vector2 place, Vector2 from, MarkTrail trail)
    {
        while (Vector2.Distance(from, place) >= StepLength)
        {
            Vector2 direction = Vector2.Normalize(place - from);
            Vector2 aside = new Vector2(direction.Y, -direction.X) * (isLeft ? FootAside : -FootAside);
            from += direction * StepLength;
            trail.Press(from + aside - direction, from + aside, isLeft, rolled: 0f);
            isLeft = !isLeft;
        }

        last = from;
    }
}
