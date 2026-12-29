// 261229_code
// 261229_documentation
using Shvlchck.Audio;
using Shvlchck.Effects;
using Shvlchck.SoundMaking;

namespace Shvlchck.Cli.Sounds;

/// <summary>What the file of an effect says about the way of its sound to the listener: a movement, a filter, or both.</summary>
internal sealed class SoundPath
{
    private const int StepsPerSecond = 60;

    private readonly SoundFilter? filter;
    private readonly SoundMovement? movement;

    private SoundPath(SoundFilter? filter, SoundMovement? movement)
    {
        this.filter = filter;
        this.movement = movement;
    }

    /// <summary>Gets whether the sound comes from one place.</summary>
    public bool Moves => movement is not null;

    /// <summary>Gets how far away the sound begins, in meters, or null when it has no place.</summary>
    public float? StartsAt => movement?.Find(0f).Length();

    /// <summary>Gets how long it takes until the sound is here.</summary>
    public float SecondsUntilHere => (StartsAt ?? 0f) / SoundSpace.MetersPerSecond;

    /// <summary>Gives the way of a sound, or null when the file says nothing about it.</summary>
    public static SoundPath? Create(EffectFile file)
    {
        return file.Filter is null && file.Movement is null
            ? null
            : new SoundPath(
                file.Filter is FilterValues filter ? FilterMaker.Create(filter) : null,
                file.Movement is MovementValues movement ? new SoundMovement(movement) : null);
    }

    /// <summary>Plays the sound to somebody who stands still, as a game would.</summary>
    /// <param name="effect">What makes the sound.</param>
    /// <param name="output">Gets left and right samples in turns.</param>
    public void Play(LiveEffect effect, Span<float> output)
    {
        const int StepLength = SoundMixer.SamplesPerSecond / StepsPerSecond * SoundMixer.ChannelCount;
        SoundMixer mixer = new();
        mixer.Space.ArrivesLate = true;
        PlayingSound sound = mixer.Space.Play(effect, FindPlace() with { Filter = filter });

        for (int step = 0; step * StepLength < output.Length; step++)
        {
            if (movement is not null)
            {
                sound.MoveTo(movement.Find((float)step / StepsPerSecond));
            }

            Span<float> rest = output[(step * StepLength)..];
            mixer.Mix(rest[..Math.Min(StepLength, rest.Length)]);
        }
    }

    private SoundPlace FindPlace()
    {
        return movement is null ? SoundPlace.Everywhere : new SoundPlace(movement.Find(0f), movement.Reach);
    }
}
