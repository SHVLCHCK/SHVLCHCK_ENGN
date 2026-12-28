// 261227_code
// 261227_documentation
namespace Shvlchck.Voices.Making;

/// <summary>Where the mouth is on its way from one sound to the next.</summary>
internal struct MouthPosition
{
    public MouthPosition()
    {
    }

    public float First { get; private set; } = 500;

    public float Second { get; private set; } = 1500;

    public float Third { get; private set; } = 2500;

    public float HissHertz { get; private set; } = 3000;

    public float Voicing { get; private set; }

    public float Hiss { get; private set; }

    public float Loudness { get; private set; }

    /// <summary>In a pause, the mouth stays where it is and gets silent.</summary>
    public readonly SoundTarget CreatePauseTarget()
    {
        return new SoundTarget(First, Second, Third, 0, 0, HissHertz, 0, 0, 0.01f, 0);
    }

    /// <summary>Goes a part of the way to a sound.</summary>
    /// <param name="target">The sound.</param>
    /// <param name="next">The one after it.</param>
    /// <param name="lean">How far the mouth already gets ready for the next sound, from 0 to 1.</param>
    /// <param name="isSilent">Whether it is the silent beginning of a sound such as p.</param>
    /// <param name="share">Which part of the way it goes.</param>
    public void MoveTo(in SoundTarget target, in SoundTarget next, float lean, bool isSilent, float share)
    {
        First += (VoiceMath.Mix(target.First, next.First, lean) - First) * share;
        Second += (VoiceMath.Mix(target.Second, next.Second, lean) - Second) * share;
        Third += (VoiceMath.Mix(target.Third, next.Third, lean) - Third) * share;
        HissHertz += (target.HissHertz - HissHertz) * share;
        Voicing += ((isSilent ? 0 : target.Voicing) - Voicing) * share;
        Hiss += ((isSilent ? 0 : target.Hiss) - Hiss) * share;
        Loudness += ((isSilent ? 0 : target.Loudness) - Loudness) * share;
    }
}
