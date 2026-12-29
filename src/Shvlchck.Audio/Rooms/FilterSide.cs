// 261229_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>Takes tones away from one side of a sound, and lets it scratch.</summary>
internal struct FilterSide
{
    /// <summary>How much louder a sound goes into the scratching at the most.</summary>
    private const float MostDrive = 12f;

    /// <summary>Scratching makes the loud parts quieter, so all of it is raised a little.</summary>
    private const float RaisedByDrive = 0.3f;

    private ToneFilter lowEdge;
    private ToneFilter highEdge;
    private float drive;
    private float raised;
    private bool cutsLow;

    /// <summary>Gets ready for the next samples.</summary>
    /// <param name="shape">What the filter does now.</param>
    /// <param name="highHertz">The highest tone that stays, which distance can make lower than the filter alone.</param>
    public void Set(in FilterShape shape, float highHertz)
    {
        cutsLow = shape.Low > 0f;

        if (cutsLow)
        {
            lowEdge.Set(shape.LowHertz, ToneFilter.Even);
        }

        highEdge.Set(highHertz, ToneFilter.Even);
        drive = shape.Grit * MostDrive;
        raised = 1f + (drive * RaisedByDrive);
    }

    /// <summary>Uses the same numbers as the other side, but keeps what this side remembers.</summary>
    public void SetLike(in FilterSide other)
    {
        cutsLow = other.cutsLow;
        lowEdge.SetLike(other.lowEdge);
        highEdge.SetLike(other.highEdge);
        drive = other.drive;
        raised = other.raised;
    }

    public void Settle()
    {
        lowEdge.Settle();
        highEdge.Settle();
    }

    public float Take(float sample)
    {
        float rest = cutsLow ? lowEdge.TakeHigh(sample) : sample;

        if (drive > 0f)
        {
            rest = MathF.Tanh(rest * drive) / drive * raised;
        }

        return highEdge.TakeLow(rest);
    }
}
