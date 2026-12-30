// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>The place of one playing effect in an <see cref="EffectPlayer"/>. It is used again for the next effect.</summary>
internal sealed class PlayingSlot
{
    private float pictureClock;

    /// <summary>Where it was at the last step. The game can move it several times until the next one.</summary>
    private Vector3 placeAtLastStep;

    /// <summary>The places to which its beam goes, one after the other: now, at the last step, and when the last step began.</summary>
    private readonly Vector3[] reached = new Vector3[BeamPart.MostJumps];
    private readonly Vector3[] reachedAtLastStep = new Vector3[BeamPart.MostJumps];
    private readonly Vector3[] previouslyReached = new Vector3[BeamPart.MostJumps];

    /// <summary>Where it was hit, seen from its place, and when. The oldest hit is replaced first.</summary>
    private readonly (Vector3 Way, float Moment)[] hits = new (Vector3, float)[PatternHits.Most];
    private int nextHit;

    /// <summary>The effect, or null while the place is free.</summary>
    public Effect? Effect { get; set; }

    /// <summary>Changes with each effect, so that a game cannot move the wrong one by mistake.</summary>
    public long Number { get; private set; }

    public int Chance { get; private set; }

    public Vector3 Place { get; set; }

    public Vector3 PreviousPlace { get; private set; }

    /// <summary>Where the handle of a weapon is that swings, or null when nothing swings.</summary>
    public Vector3? Handle { get; set; }

    /// <summary>What its words say, or null for what the file says.</summary>
    public string? Said { get; set; }

    /// <summary>How many places the game gave for its beam. Without one, the beam goes in the direction of the effect.</summary>
    public int ReachedCount { get; private set; }

    /// <summary>Where it was hit, seen from its place, and when. A hit that never was is infinitely long ago.</summary>
    public ReadOnlySpan<(Vector3 Way, float Moment)> Hits => hits;

    /// <summary>The figure that it changes, or null.</summary>
    public FigureLook? Figure { get; set; }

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
        [.. Enumerable.Range(0, EffectChecker.MostParts).Select(_ => new PartProgress { Random = new RandomNumbers(0), MoreRandom = new RandomNumbers(0) })];

    /// <summary>Whether its style shows a new picture as often as the game.</summary>
    public bool HasSmoothPictures => Effect!.Style.PicturesPerSecond is null;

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
        Handle = null;
        Said = null;
        Figure = null;
        ReachedCount = 0;
        nextHit = 0;
        Array.Fill(hits, (Vector3.Zero, float.NegativeInfinity));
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
            ChooseNumbers(part, progress.Random, out progress.Number, out progress.OtherNumber, out progress.Turned, out progress.TurnSpeed);
            progress.MoreRandom.Restart(unchecked((chance * 6151) ^ (index * 12289) ^ 0x5F3759));
            progress.Trail = -1;
            progress.IsHeldBack = false;
            progress.HasBegun = false;
            progress.Made = 0;
            progress.EndsWithEffect = true;

            // A whole one is waiting, so that a stream begins with the part and not a moment later.
            progress.Waiting = part.Flying is { IsStream: true } ? 1f : 0f;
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
        reachedAtLastStep.CopyTo(previouslyReached, 0);
        reached.CopyTo(reachedAtLastStep, 0);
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

    /// <summary>Says to which places its beam goes. More than <see cref="BeamPart.MostJumps"/> are too many, and the last ones do not count.</summary>
    public void Reach(ReadOnlySpan<Vector3> places)
    {
        int count = Math.Min(places.Length, reached.Length);
        places[..count].CopyTo(reached);

        // A new beam does not come from somewhere else.
        if (count != ReachedCount)
        {
            reached.CopyTo(reachedAtLastStep, 0);
            reached.CopyTo(previouslyReached, 0);
        }

        ReachedCount = count;
    }

    /// <summary>Gives one of the places to which its beam goes.</summary>
    /// <param name="index">Which one of them.</param>
    /// <param name="blend">How far the wanted moment is between the last two steps.</param>
    public Vector3 GetReached(int index, float blend)
    {
        return Vector3.Lerp(previouslyReached[index], reached[index], blend);
    }

    /// <summary>Gives where its beam ends.</summary>
    /// <param name="blend">How far the wanted moment is between the last two steps.</param>
    public Vector3 GetBeamEnd(float blend)
    {
        return ReachedCount > 0
            ? GetReached(ReachedCount - 1, blend)
            : Vector3.Lerp(PreviousPlace, Place, blend) + (Direction * (Effect!.BeamReach * TotalSize));
    }

    /// <summary>Remembers a hit.</summary>
    /// <param name="place">Where it is in the world.</param>
    public void Hit(Vector3 place)
    {
        hits[nextHit] = (place - Place, Seconds);
        nextHit = (nextHit + 1) % hits.Length;
    }

    /// <summary>Gives where it was hit last, or null when nothing hit it.</summary>
    public Vector3? FindLastHit()
    {
        (Vector3 way, float moment) = hits[(nextHit + hits.Length - 1) % hits.Length];
        return float.IsFinite(moment) ? Place + way : null;
    }

    /// <summary>Chooses what stays the same for one beginning of a part.</summary>
    /// <param name="part">The part.</param>
    /// <param name="random">The random numbers of the part.</param>
    /// <param name="number">How many there are, how strong a lamp or a bend is, or how solid a shape or a beam.</param>
    /// <param name="otherNumber">The reach of a lamp, the size of a bend or a shape, or the width of a beam.</param>
    /// <param name="turned">How far a shape is turned, in radians.</param>
    /// <param name="turnSpeed">How far it turns each second.</param>
    public static void ChooseNumbers(
        ReadyPart part, RandomNumbers random, out float number, out float otherNumber, out float turned, out float turnSpeed)
    {
        ReadyAmount? first = part.Flying?.Number ?? part.Lamp?.Strength ?? part.Bend?.Strength ?? part.Shape?.Opacity ?? part.Look?.Opacity ?? part.Beam?.Opacity;
        ReadyAmount? second = part.Lamp?.Reach ?? part.Bend?.Size ?? part.Shape?.Size ?? part.Beam?.Width;
        number = first?.Choose(random) ?? 0f;
        otherNumber = second?.Choose(random) ?? 0f;
        turned = float.DegreesToRadians(part.Shape?.TurnedDegrees.Choose(random) ?? 0f);
        turnSpeed = float.DegreesToRadians(part.Shape?.TurnDegrees.Choose(random) ?? 0f);
    }

    public Vector3 GetOffset(ReadyPart part)
    {
        return new Vector3(part.Part.Right ?? 0f, part.Part.Up ?? 0f, 0f) * TotalSize;
    }

    public Vector3 GetPlace(ReadyPart part, float blend)
    {
        return GetOrigin(part.IsAtEnd, blend) + GetOffset(part);
    }

    /// <summary>Gives the place of the effect, or where its beam ends.</summary>
    public Vector3 GetOrigin(bool isAtEnd, float blend)
    {
        return isAtEnd ? GetBeamEnd(blend) : Vector3.Lerp(PreviousPlace, Place, blend);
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

        return MathF.Max(ended, Progress[index].Begin) + (part.Flying?.Life.To ?? secondsToGoOut);
    }

    /// <summary>Whether the game ended the effect before a part began, which then never does.</summary>
    public bool WillNeverBegin(int index)
    {
        ref readonly PartProgress progress = ref Progress[index];
        return !progress.HasBegun && IsEnding && (progress.EndsWithEffect || float.IsInfinity(progress.Begin));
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

    /// <summary>Other random numbers of this part, for what came later. So effects look the same as before.</summary>
    public RandomNumbers MoreRandom;

    /// <summary>The seconds that were chosen for the wait before it.</summary>
    public float Start;

    /// <summary>When it begins, in the time of the effect. It is infinite while it waits for the end of the effect.</summary>
    public float Begin;

    public bool HasBegun;

    /// <summary>Whether it stops when the game ends the effect. A part that waits for that end does not.</summary>
    public bool EndsWithEffect;

    /// <summary>What was chosen for how many things there are, how strong a lamp or a bend is, or how solid a shape.</summary>
    public float Number;

    /// <summary>What was chosen for the reach of a lamp, or for the size of a bend or a shape.</summary>
    public float OtherNumber;

    /// <summary>How far a shape is turned at first, and how far it turns each second, in radians.</summary>
    public float Turned;
    public float TurnSpeed;

    /// <summary>Whether it would be one flash too many, so that nothing of it is seen.</summary>
    public bool IsHeldBack;

    /// <summary>The place of the band behind the effect in <see cref="RibbonTrails"/>, or -1.</summary>
    public int Trail;

    /// <summary>When a sound plays again, in the time of the effect.</summary>
    public float NextTime;

    /// <summary>How many things began so far.</summary>
    public int Made;

    /// <summary>How many should begin now. The rest below 1 waits for the next step.</summary>
    public float Waiting;
}
