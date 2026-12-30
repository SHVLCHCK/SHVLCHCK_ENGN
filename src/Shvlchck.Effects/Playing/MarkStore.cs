// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Effects;

/// <summary>One mark on the ground or a wall. It does not need its effect any more.</summary>
internal struct EffectMark
{
    public ReadyMark Part;
    public ArtStyle Style;
    public Vector3 Place;

    /// <summary>Which way the ground or the wall looks.</summary>
    public Vector3 Direction;
    public float Size;
    public float Opacity;

    /// <summary>How far it is turned, in radians.</summary>
    public float Turned;
    public float Chance;
    public float Age;

    /// <summary>For how long it has been going away because there were too many, in seconds.</summary>
    public float SecondsOfGoing;

    /// <summary>Whether it goes away because there were too many.</summary>
    public bool IsGoing;
}

/// <summary>Keeps marks in the order in which they came. When there are too many, the oldest ones fade.</summary>
/// <param name="mostMarks">The most marks at once. A few more can be there while they fade.</param>
internal sealed class MarkStore(int mostMarks)
{
    /// <summary>How long a mark takes to go away when there are too many, in seconds.</summary>
    public const float SecondsToGo = 0.6f;

    private const int PlacesForGoing = 16;

    private readonly EffectMark[] marks = new EffectMark[mostMarks + PlacesForGoing];
    private int count;

    /// <summary>The marks, from the oldest to the newest.</summary>
    public ReadOnlySpan<EffectMark> Marks => marks.AsSpan(0, count);

    public void Add(in EffectMark mark)
    {
        if (count == marks.Length)
        {
            RemoveAt(0);
        }

        marks[count] = mark;
        count++;
        LetOldestGo();
    }

    public void Step(float seconds)
    {
        int kept = 0;

        for (int index = 0; index < count; index++)
        {
            ref EffectMark mark = ref marks[index];
            mark.Age += seconds;
            mark.SecondsOfGoing += mark.IsGoing ? seconds : 0f;

            if (mark.Age < mark.Part.Seconds && mark.SecondsOfGoing < SecondsToGo)
            {
                marks[kept] = mark;
                kept++;
            }
        }

        count = kept;
    }

    public void Clear()
    {
        count = 0;
    }

    private void LetOldestGo()
    {
        int staying = 0;

        for (int index = count - 1; index >= 0; index--)
        {
            staying += marks[index].IsGoing ? 0 : 1;
            marks[index].IsGoing |= staying > mostMarks;
        }
    }

    private void RemoveAt(int index)
    {
        Array.Copy(marks, index + 1, marks, index, count - index - 1);
        count--;
    }
}
