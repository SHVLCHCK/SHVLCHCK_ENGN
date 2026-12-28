// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>The place of one playing effect in an <see cref="EffectPlayer"/>. It is used again for the next effect.</summary>
internal sealed class PlayingSlot
{
    private float pictureClock;

    /// <summary>Where it was at the last step. The game can move it several times until the next one.</summary>
    private Vector3 placeAtLastStep;

    /// <summary>The effect, or null while the place is free.</summary>
    public Effect? Effect { get; set; }

    /// <summary>Changes with each effect, so that a game cannot move the wrong one by mistake.</summary>
    public long Number { get; private set; }

    public int Chance { get; private set; }

    public Vector3 Place { get; set; }

    public Vector3 PreviousPlace { get; private set; }

    public Vector3 Direction { get; set; }

    public float Size { get; set; }

    public float Speed { get; set; }

    public float Strength { get; set; }

    /// <summary>How long it has been playing, in its own time.</summary>
    public float Seconds { get; private set; }

    /// <summary>When the game ended it softly, in its own time, or null.</summary>
    public float? EndedAt { get; private set; }

    /// <summary>Whether particles change in this step. A style can have fewer pictures than the game.</summary>
    public bool ShowsNewPicture { get; private set; }

    public PartProgress[] Progress { get; } =
        [.. Enumerable.Range(0, EffectChecker.MostParts).Select(_ => new PartProgress { Random = new RandomNumbers(0) })];

    public bool IsEnding => EndedAt is not null;

    public float TotalSize => Size * Effect!.Size;

    public float TotalSpeed => Speed * Effect!.Speed;

    public float TotalStrength => Strength * Effect!.Strength;

    public void Begin(Effect effect, Vector3 place, int chance)
    {
        Effect = effect;
        Number++;
        Chance = chance;
        Place = place;
        PreviousPlace = place;
        placeAtLastStep = place;
        Direction = Vector3.UnitX;
        Size = 1f;
        Speed = 1f;
        Strength = 1f;
        Seconds = 0f;
        EndedAt = null;
        pictureClock = 0f;

        for (int index = 0; index < effect.Parts.Length; index++)
        {
            ref PartProgress progress = ref Progress[index];
            ReadyPart part = effect.Parts[index];

            // Each part has a chance of its own. Then more smoke does not send the sparks somewhere else.
            progress.Random.Restart(unchecked((chance * 397) ^ (index * 7919)));
            progress.Start = part.Start.Choose(progress.Random);
            progress.Number = ChooseNumber(part, progress.Random);
            progress.OtherNumber = part.Lamp?.Reach.Choose(progress.Random) ?? part.Bend?.Size.Choose(progress.Random) ?? 0f;
            progress.HasBegun = false;
            progress.Made = 0;
            progress.EndsWithEffect = true;

            // A whole one is waiting, so that a stream begins with the part and not a moment later.
            progress.Waiting = part.Particles is { IsStream: true } ? 1f : 0f;
        }

        FindBegins();
    }

    /// <summary>Lets time go on. Nothing happens while the place is free.</summary>
    public void GoOn(float seconds)
    {
        if (Effect is null)
        {
            return;
        }

        Seconds += seconds * TotalSpeed;
        PreviousPlace = placeAtLastStep;
        placeAtLastStep = Place;
        pictureClock += seconds * (Effect.Style.PicturesPerSecond ?? 0f);
        ShowsNewPicture = pictureClock >= 1f;
        pictureClock -= MathF.Floor(pictureClock);
    }

    /// <summary>Ends it softly: nothing new begins, except for what waits for the end of a part that would never end by itself.</summary>
    public void End()
    {
        if (EndedAt is null)
        {
            EndedAt = Seconds;
            FindBegins();
        }
    }

    public Vector3 GetOffset(ReadyPart part)
    {
        return new Vector3(part.Part.Right ?? 0f, part.Part.Up ?? 0f, 0f) * TotalSize;
    }

    public Vector3 GetPlace(ReadyPart part, float blend)
    {
        return Vector3.Lerp(PreviousPlace, Place, blend) + GetOffset(part);
    }

    /// <summary>Gives when a part ends, in the time of the effect.</summary>
    /// <param name="index">The part.</param>
    /// <param name="secondsToGoOut">How long it takes until a lamp or a bend without an end is gone.</param>
    public float GetEnd(int index, float secondsToGoOut)
    {
        ReadyPart part = Effect!.Parts[index];

        if (float.IsFinite(part.Length))
        {
            return Progress[index].Begin + part.Length;
        }

        if (EndedAt is not float ended)
        {
            return float.PositiveInfinity;
        }

        return MathF.Max(ended, Progress[index].Begin) + (part.Particles?.Life.To ?? secondsToGoOut);
    }

    /// <summary>Whether the game ended the effect before a part began, which then never does.</summary>
    public bool WillNeverBegin(int index)
    {
        ref readonly PartProgress progress = ref Progress[index];
        return !progress.HasBegun && IsEnding && (progress.EndsWithEffect || float.IsInfinity(progress.Begin));
    }

    private static float ChooseNumber(ReadyPart part, RandomNumbers random)
    {
        return part.Particles?.Number.Choose(random)
            ?? part.Lamp?.Strength.Choose(random)
            ?? part.Bend?.Strength.Choose(random)
            ?? 0f;
    }

    private void FindBegins()
    {
        foreach (int index in Effect!.Order)
        {
            ref PartProgress progress = ref Progress[index];
            ReadyPart part = Effect.Parts[index];

            if (progress.HasBegun)
            {
                continue;
            }

            float moment = 0f;

            if (part.Awaited >= 0)
            {
                ref readonly PartProgress awaited = ref Progress[part.Awaited];
                bool neverBegan = IsEnding && !awaited.HasBegun && awaited.EndsWithEffect;
                moment = neverBegan ? float.PositiveInfinity : part.WaitsForEnd ? GetEnd(part.Awaited, 0f) : awaited.Begin;

                // Only the end of the effect lets it begin, so the end does not stop it.
                bool isWokenByEnd = part.WaitsForEnd && float.IsInfinity(Effect.Parts[part.Awaited].Length);
                progress.EndsWithEffect = !isWokenByEnd && awaited.EndsWithEffect;
            }

            progress.Begin = moment + progress.Start;
        }
    }
}

/// <summary>How far one part of a playing effect is.</summary>
internal struct PartProgress
{
    /// <summary>The random numbers of this part alone.</summary>
    public RandomNumbers Random;

    /// <summary>The seconds that were chosen for the wait before it.</summary>
    public float Start;

    /// <summary>When it begins, in the time of the effect. It is infinite while it waits for the end of the effect.</summary>
    public float Begin;

    public bool HasBegun;

    /// <summary>Whether it stops when the game ends the effect. A part that waits for that end does not.</summary>
    public bool EndsWithEffect;

    /// <summary>What was chosen for how many particles there are, or for the strength of a lamp or a bend.</summary>
    public float Number;

    /// <summary>What was chosen for the reach of a lamp or the size of a bend.</summary>
    public float OtherNumber;

    /// <summary>How many particles began so far.</summary>
    public int Made;

    /// <summary>How many should begin now. The rest below 1 waits for the next step.</summary>
    public float Waiting;
}
