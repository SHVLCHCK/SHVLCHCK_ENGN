// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Animation;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>
/// Two figures stand opposite each other. The left one sends a beam or something that flies to the right one, or it has a shield, at which the right
/// one throws light. Somebody can also click on the shield to hit it.
/// </summary>
internal sealed class DuelScene(TrainingGround ground) : IEffectScene
{
    /// <summary>What the right figure throws at a shield.</summary>
    private const string ThrownEffect = "effects/magic-and-energy/magic-missile.json";

    private const float SecondsUntilStart = 0.3f;
    private const float SecondsOfBeam = 2.6f;
    private const float SecondsOfShield = 5f;
    private const float SecondsUntilFirstThrow = 0.7f;
    private const float SecondsBetweenThrows = 1.25f;
    private const float SecondsAfterHit = 0.16f;
    private const float FlightSpeed = 6.5f;
    private const float HalfDistance = 1.9f;
    private const float RoomForShield = 1f;
    private const float HeightOfFigure = 2.1f;
    private const float HeightOfHand = 1.15f;
    private const float HeightOfMiddle = 1.05f;

    /// <summary>How far the hands are in front of a figure.</summary>
    private const float ReachOfHand = 0.42f;

    private static readonly Person[] Pair = [new(-HalfDistance, 0f, LooksRight: true), new(HalfDistance, 0f, LooksRight: false)];

    /// <summary>With a shield, they stand nearer, so that all of it is seen.</summary>
    private static readonly Person[] PairWithShield = [new(-1.15f, 0f, LooksRight: true), new(2.05f, 0f, LooksRight: false)];

    /// <summary>For lightning that jumps on. On a plain wall, all of them stand on one line.</summary>
    private static readonly Person[] Group =
        [new(-2.4f, 0f, LooksRight: true), new(0f, 0.5f, LooksRight: false), new(1.25f, -0.45f, LooksRight: false), new(2.5f, 0.4f, LooksRight: false)];

    private readonly FigureLook look = new() { Height = HeightOfFigure };
    private readonly Vector3[] targets = new Vector3[Group.Length - 1];
    private Person[] people = Pair;
    private EffectPlayer? player;
    private EffectFile? file;
    private Effect? edited;
    private Effect? thrown;
    private PlayingEffect playing;
    private PlayingEffect flying;
    private Vector2 middle;
    private Vector3 flownTo;
    private float seconds;
    private float previousSeconds;
    private float flightBegan;
    private float secondsUntilThrow;
    private float? hitAt;
    private int chance;
    private bool hasBegun;
    private bool hasEnded;

    public bool IsOver => hasEnded;

    public float? Width => people[^1].X - people[0].X + (CanBeHit ? RoomForShield : 0f);

    public bool HasGoodMoment => file!.Spot switch
    {
        EffectSpot.Shield => hitAt is float moment && seconds >= moment + SecondsAfterHit,
        EffectSpot.Missile => hasBegun && seconds - SecondsUntilStart >= SecondsOfFlight * 0.6f,
        _ => hasBegun && seconds - SecondsUntilStart >= FindGoodMomentOfBeam(),
    };

    /// <summary>Whether somebody can hit the effect in the view.</summary>
    public bool CanBeHit => file?.Spot == EffectSpot.Shield;

    private Person Caster => people[0];

    private float SecondsOfFlight => Vector3.Distance(FindHand(Caster), FindMiddle(people[1])) / FlightSpeed;

    /// <summary>Whether an effect goes from one figure to another, or keeps something away from one.</summary>
    public static bool IsFor(EffectFile file)
    {
        return file.Spot is EffectSpot.Beam or EffectSpot.Missile or EffectSpot.Shield;
    }

    /// <inheritdoc/>
    public void SetUp(EffectFile shown, Effect effect, ArtStyle style)
    {
        file = shown;
        edited = effect;
        bool jumps = shown.Parts?.Any(part => part is BeamPart { JumpSeconds: not null } && !EffectTimes.IsOff(part)) ?? false;
        people = jumps ? Group : shown.Spot == EffectSpot.Shield ? PairWithShield : Pair;
        thrown = shown.Spot == EffectSpot.Shield ? ground.FindEffect(ThrownEffect, style) : null;
    }

    /// <inheritdoc/>
    public void Restart(EffectPlayer usedPlayer, int usedChance, Vector2 usedMiddle)
    {
        player = usedPlayer;
        player.WordFont = ground.Words;
        chance = usedChance;
        middle = usedMiddle;
        seconds = 0f;
        previousSeconds = 0f;
        secondsUntilThrow = SecondsUntilFirstThrow;
        hitAt = null;
        hasBegun = false;
        hasEnded = false;
        playing = default;
        flying = default;
    }

    /// <inheritdoc/>
    public void Step(float stepSeconds)
    {
        previousSeconds = seconds;
        seconds += stepSeconds;

        if (!hasBegun && seconds >= SecondsUntilStart)
        {
            Begin();
        }

        if (!hasBegun)
        {
            return;
        }

        switch (file!.Spot)
        {
            case EffectSpot.Missile:
                StepMissile();
                break;

            case EffectSpot.Shield:
                StepShield(stepSeconds);
                break;

            default:
                StepBeam();
                break;
        }
    }

    /// <inheritdoc/>
    public void Draw(Frame frame, Backdrops backdrops, int layer)
    {
        float moment = float.Lerp(previousSeconds, seconds, frame.Blend);

        // In a flat picture, who stands farther back is drawn first.
        for (int index = 0; index < people.Length; index++)
        {
            int person = people == Group ? index switch { 0 => 1, 1 => 3, 2 => 0, _ => 2 } : index;
            Sprite sprite = CreateFigure(people[person], moment, frame.IsInSpace, layer);

            if (person == ChangedPerson)
            {
                look.Draw(frame, sprite);
            }
            else
            {
                frame.Draw(sprite);
            }
        }
    }

    /// <summary>Hits the shield where a line through the view meets it.</summary>
    /// <param name="near">A point of the line that is nearer to the viewer.</param>
    /// <param name="far">A point that is farther away. In a flat world, both are the same.</param>
    /// <returns>Whether it was hit.</returns>
    public bool HitAlong(Vector3 near, Vector3 far)
    {
        if (!CanBeHit || !playing.IsPlaying || hasEnded)
        {
            return false;
        }

        (Vector3 center, Vector2 half, bool isBall) = FindShield();
        Vector3 way = far - near;

        if (!isBall)
        {
            const float RoomBesideWall = 0.5f;
            Vector3 place = way.Z == 0f ? near : near + (way * ((center.Z - near.Z) / way.Z));
            bool isOnWall = MathF.Abs(place.X - center.X) <= RoomBesideWall + (half.X * 0.3f) && MathF.Abs(place.Y - center.Y) <= half.Y;
            return isOnWall && HitAt(place with { X = center.X });
        }

        if (way == Vector3.Zero)
        {
            Vector2 aside = new(near.X - center.X, near.Y - center.Y);
            return aside.Length() <= half.X && HitAt(near);
        }

        return FindOnBall(near, Vector3.Normalize(way), center, half.X) is Vector3 found && HitAt(found);
    }

    /// <summary>Hits the shield in the middle of the side that looks to the other figure.</summary>
    public void HitMiddle()
    {
        if (playing.IsPlaying && !hasEnded)
        {
            (Vector3 center, Vector2 half, bool isBall) = FindShield();
            HitAt(center + new Vector3(isBall ? half.X : 0f, 0f, 0f));
        }
    }

    /// <summary>Finds where a line enters a ball, or gives null when it misses.</summary>
    internal static Vector3? FindOnBall(Vector3 start, Vector3 direction, Vector3 center, float radius)
    {
        Vector3 toStart = start - center;
        float along = Vector3.Dot(toStart, direction);
        float root = (along * along) - toStart.LengthSquared() + (radius * radius);
        return root < 0f ? null : start + (direction * (-along - MathF.Sqrt(root)));
    }

    /// <summary>Who is changed by the effect: the one with the shield, or the one who is hit.</summary>
    private int ChangedPerson => file!.Spot == EffectSpot.Shield ? 0 : 1;

    /// <summary>Lightning is seen best soon after it begins, and a beam when all of it is there.</summary>
    private float FindGoodMomentOfBeam()
    {
        const float GoodPart = 0.45f;
        const float LongestWait = 0.9f;
        float moment = MathF.Min(LongestWait, (edited!.Seconds ?? SecondsOfBeam) * GoodPart);
        BeamPart? lightning = file!.Parts!.OfType<BeamPart>()
            .FirstOrDefault(part => part is { Form: BeamForm.Lightning, Seconds: not null } && !EffectTimes.IsOff(part));
        return lightning is null ? moment : MathF.Min(moment, (lightning.Start?.From ?? 0f) + (lightning.Seconds!.Value * GoodPart));
    }

    private bool HitAt(Vector3 place)
    {
        playing.Hit(place);
        hitAt ??= seconds;
        return true;
    }

    private void Begin()
    {
        hasBegun = true;
        Vector3 place = file!.Spot == EffectSpot.Shield ? FindMiddle(Caster) : FindHand(Caster);
        playing = player!.Start(edited!, place, chance);
        playing.ShowOn(look);
        playing.PointAlong(file.Spot == EffectSpot.Shield ? Vector3.UnitX : FindMiddle(people[1]) - place);

        if (file.Spot == EffectSpot.Beam)
        {
            Aim();
        }
    }

    private void Aim()
    {
        for (int index = 1; index < people.Length; index++)
        {
            targets[index - 1] = FindMiddle(people[index]);
        }

        playing.ReachAlong(targets.AsSpan(0, people.Length - 1));
    }

    private void StepBeam()
    {
        Aim();

        if (seconds - SecondsUntilStart >= (edited!.Seconds ?? SecondsOfBeam))
        {
            End();
        }
    }

    private void StepMissile()
    {
        float share = (seconds - SecondsUntilStart) / SecondsOfFlight;
        playing.MoveTo(Vector3.Lerp(FindHand(Caster), FindMiddle(people[1]), MathF.Min(share, 1f)));

        if (share >= 1f)
        {
            End();
        }
    }

    private void End()
    {
        if (!hasEnded)
        {
            hasEnded = true;
            playing.End();
        }
    }

    private void StepShield(float stepSeconds)
    {
        if (seconds - SecondsUntilStart >= (edited!.Seconds ?? SecondsOfShield))
        {
            End();
        }

        secondsUntilThrow -= stepSeconds;

        if (flying.IsPlaying && flightBegan >= 0f)
        {
            StepThrown();
        }
        else if (secondsUntilThrow <= 0f && !hasEnded)
        {
            secondsUntilThrow = SecondsBetweenThrows;
            Throw();
        }
    }

    /// <summary>The right figure throws light at the shield, each time at another height.</summary>
    private void Throw()
    {
        (Vector3 center, Vector2 half, bool isBall) = FindShield();
        float height = 0.6f * MathF.Sin((seconds * 7f) + chance);
        float up = height * half.Y;
        float aside = isBall ? half.X * MathF.Sqrt(1f - (height * height)) : 0f;
        flownTo = center + new Vector3(aside, up, 0f);
        flightBegan = seconds;

        if (thrown is null)
        {
            HitAt(flownTo);
            flightBegan = -1f;
            return;
        }

        Vector3 hand = FindHand(people[1]);
        flying = player!.Start(thrown, hand, chance);
        flying.PointAlong(flownTo - hand);
    }

    private void StepThrown()
    {
        Vector3 hand = FindHand(people[1]);
        float share = (seconds - flightBegan) * FlightSpeed / Vector3.Distance(hand, flownTo);
        flying.MoveTo(Vector3.Lerp(hand, flownTo, MathF.Min(share, 1f)));

        if (share < 1f)
        {
            return;
        }

        flying.End();
        flightBegan = -1f;

        if (!hasEnded)
        {
            HitAt(flownTo);
        }
    }

    /// <summary>Finds the largest painted part, which is what gets hit.</summary>
    private (Vector3 Center, Vector2 Half, bool IsBall) FindShield()
    {
        const float UsualSize = 2.6f;
        float size = file!.Size ?? 1f;
        ShapePart? part = (file.Parts ?? []).OfType<ShapePart>()
            .Where(shape => shape.Form == ShapeForm.Painted && !EffectTimes.IsOff(shape) && ((shape.OnBall ?? false) || (shape.OnWall ?? false)))
            .MaxBy(shape => shape.Size.To);

        if (part is null)
        {
            return (FindMiddle(Caster), new Vector2(UsualSize / 2f), IsBall: true);
        }

        float half = part.Size.To * size / 2f;
        Vector3 center = FindMiddle(Caster) + (new Vector3(part.Right ?? 0f, part.Up ?? 0f, 0f) * size);
        return (center, new Vector2(half, half * (part.HeightForWidth ?? 1f)), part.OnBall ?? false);
    }

    private Vector3 FindHand(Person person)
    {
        return ToWorld(person.X + (person.LooksRight ? ReachOfHand : -ReachOfHand), person.Depth, HeightOfHand);
    }

    private Vector3 FindMiddle(Person person)
    {
        return ToWorld(person.X, person.Depth, HeightOfMiddle);
    }

    private Vector3 ToWorld(float x, float depth, float height)
    {
        return player!.View switch
        {
            ParticleView.FromAbove => ParticleCloud.GetPlace(new Vector2(middle.X + x, middle.Y + depth), height),
            ParticleView.Space => new Vector3(middle.X + x, middle.Y + height, -depth),
            _ => new Vector3(middle.X + x, middle.Y + height, 0f),
        };
    }

    private Sprite CreateFigure(Person person, float moment, bool isInSpace, int layer)
    {
        SpriteAnimation movement = ground.Walker[person.LooksRight ? "stand-right" : "stand-left"];

        // They would look like a mirror if both breathed at the same time.
        int picture = (int)((moment + MathF.Abs(person.X * 0.7f)) * (movement.FramesPerSecond ?? 1f)) % movement.FrameCount;
        float up = player!.View == ParticleView.FromAbove ? person.Depth : 0f;
        Sprite figure = ground.WalkerPicture.CreateSprite(movement.GetCell(picture), new Vector2(middle.X + person.X, middle.Y + up));
        return isInSpace
            ? figure with { Position = figure.Position with { Z = -person.Depth }, Facing = SpriteFacing.Upright, IsLit = true }
            : figure with { Layer = layer };
    }

    /// <summary>Somebody who stands there.</summary>
    /// <param name="X">How far to the right.</param>
    /// <param name="Depth">How far away from the viewer.</param>
    /// <param name="LooksRight">Whether they look to the right.</param>
    private readonly record struct Person(float X, float Depth, bool LooksRight);
}
