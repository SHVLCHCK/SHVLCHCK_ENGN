// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.CardViews;

/// <summary>
/// Lets cards act: rush at another one and come back, step into the way, land with weight, be pushed by a hit, or appear. It comes on top of the
/// <see cref="CardMovement"/>, which knows where each card belongs.
/// </summary>
/// <remarks>
/// It knows no rules, so a game or a show of its events says who does what. Draw each card at <see cref="Change"/>. When an act is over, the card is
/// exactly where the movement has it, so nothing has to be put back. Call <see cref="Step"/> once in each step. It makes no garbage.
/// </remarks>
public sealed class CardActs
{
    private const float PullBack = 0.1f;
    private const float PullBackShare = 0.35f;
    private const float RiseShare = 0.6f;
    private const float SettleSeconds = 0.16f;
    private const float Squash = 0.06f;
    private const float LungeGrowth = 0.08f;
    private const float FirstScale = 0.35f;
    private const float Overshoot = 0.1f;
    private const float PushShare = 0.2f;
    private const float RecoilTurn = 0.07f;
    private const float SeenDistance = 0.01f;

    private readonly CardActSettings settings;
    private readonly float stepSeconds;
    private readonly List<Act> acts = [];
    private readonly List<Stand> stands = [];

    /// <summary>Gets ready. At first, no card acts.</summary>
    /// <param name="settings">How cards act.</param>
    /// <param name="stepsPerSecond">How many steps make one second, as in the <c>game.json</c> of the game.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when there is not even one step in a second.</exception>
    public CardActs(CardActSettings settings, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentOutOfRangeException.ThrowIfLessThan(stepsPerSecond, 1);
        this.settings = settings;
        stepSeconds = 1f / stepsPerSecond;
    }

    private enum ActKind
    {
        Lunge,
        Land,
        Recoil,
        Appear,
    }

    /// <summary>Something that is over after a while.</summary>
    private record struct Act(ActKind Kind, int Card, Vector3 Way, float Strength, float Seconds)
    {
        public float Age { get; set; }

        public float AgeBefore { get; set; }
    }

    /// <summary>A step to somewhere, where the card stays until it is called back.</summary>
    private record struct Stand(int Card, Vector3 Goal)
    {
        public Vector3 Now { get; set; }

        public Vector3 Before { get; set; }
    }

    /// <summary>Gets or sets whether ways are short and nothing jumps, for players who chose that.</summary>
    public bool IsCalm { get; set; }

    /// <summary>Gets or sets how many times as fast everything goes, such as in a long turn of a computer.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not above 0.</exception>
    public float Speed
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            field = value;
        }
    } = 1f;

    /// <summary>Gets whether any card does something that is not over, or goes back to its place. Cards that stand somewhere do not count.</summary>
    public bool IsActing
    {
        get
        {
            foreach (Stand stand in stands)
            {
                if (stand.Goal == Vector3.Zero)
                {
                    return true;
                }
            }

            return acts.Count > 0;
        }
    }

    /// <summary>Says whether a card does something that is not over, such as to draw it above all others.</summary>
    /// <param name="card">The number of the card.</param>
    public bool IsCardActing(int card)
    {
        foreach (Act act in acts)
        {
            if (act.Card == card)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Says whether a card stands somewhere else than in its place, such as in the way of an attacker.</summary>
    /// <param name="card">The number of the card.</param>
    public bool IsAside(int card)
    {
        foreach (Stand stand in stands)
        {
            if (stand.Card == card)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Lets a card rush at something and come back. It hits after <see cref="CardActSettings.LungeSeconds"/>.</summary>
    /// <param name="card">The number of the card.</param>
    /// <param name="from">Where the card is.</param>
    /// <param name="target">The middle of what it attacks.</param>
    public void Lunge(int card, Vector3 from, Vector3 target)
    {
        Vector3 way = (target - from) with { Y = 0f };
        float length = way.Length();
        float reach = MathF.Max(length - settings.LungeGap, length * 0.25f);
        Begin(new Act(ActKind.Lunge, card, length > 0f ? way * (reach / length) : default, 1f, settings.LungeSeconds + settings.LungeBackSeconds));
    }

    /// <summary>Lets a card come down with weight, on top of its way to its place. It lands after <see cref="CardActSettings.LandSeconds"/>.</summary>
    /// <param name="card">The number of the card.</param>
    /// <param name="strength">How heavy it is. 1 is usual.</param>
    public void Land(int card, float strength = 1f)
    {
        Begin(new Act(ActKind.Land, card, default, strength, settings.LandSeconds + SettleSeconds));
    }

    /// <summary>Lets a hit push a card away for a moment.</summary>
    /// <param name="card">The number of the card.</param>
    /// <param name="at">Where the card is.</param>
    /// <param name="from">Where the hit comes from.</param>
    /// <param name="strength">How hard the hit is. 1 is usual.</param>
    public void Recoil(int card, Vector3 at, Vector3 from, float strength = 1f)
    {
        Vector3 way = (at - from) with { Y = 0f };
        Vector3 direction = way.LengthSquared() > 0.0001f ? Vector3.Normalize(way) : -Vector3.UnitZ;
        Begin(new Act(ActKind.Recoil, card, direction * settings.RecoilDistance * strength, strength, settings.RecoilSeconds));
    }

    /// <summary>Lets a card grow out of nothing.</summary>
    /// <param name="card">The number of the card.</param>
    public void Appear(int card)
    {
        Begin(new Act(ActKind.Appear, card, default, 1f, settings.AppearSeconds));
    }

    /// <summary>Lets a card step somewhere softly and stay there, such as in the way of an attacker.</summary>
    /// <param name="card">The number of the card.</param>
    /// <param name="offset">How far away from its own place. With 0 it goes back.</param>
    public void StepAside(int card, Vector3 offset)
    {
        for (int index = 0; index < stands.Count; index++)
        {
            if (stands[index].Card == card)
            {
                stands[index] = stands[index] with { Goal = offset };
                return;
            }
        }

        if (offset != Vector3.Zero)
        {
            stands.Add(new Stand(card, offset));
        }
    }

    /// <summary>Calls every card back that stepped somewhere.</summary>
    public void CallBack()
    {
        for (int index = 0; index < stands.Count; index++)
        {
            stands[index] = stands[index] with { Goal = Vector3.Zero };
        }
    }

    /// <summary>Plays one step.</summary>
    public void Step()
    {
        for (int index = acts.Count - 1; index >= 0; index--)
        {
            Act act = acts[index];

            if (act.Age >= act.Seconds)
            {
                acts.RemoveAt(index);
                continue;
            }

            acts[index] = act with { AgeBefore = act.Age, Age = MathF.Min(act.Age + (stepSeconds * Speed), act.Seconds) };
        }

        float share = settings.StepSeconds > 0f ? 1f - MathF.Exp(-stepSeconds * Speed / settings.StepSeconds) : 1f;

        for (int index = stands.Count - 1; index >= 0; index--)
        {
            Stand stand = stands[index];
            Vector3 next = Vector3.Lerp(stand.Now, stand.Goal, share);
            stands[index] = stand with { Before = stand.Now, Now = next };

            if (stand.Goal == Vector3.Zero && next.Length() < SeenDistance)
            {
                stands.RemoveAt(index);
            }
        }
    }

    /// <summary>Finds where a card is while it acts.</summary>
    /// <param name="card">The number of the card.</param>
    /// <param name="pose">Where the movement has it.</param>
    /// <param name="blend">How far the picture is between the last two steps, from 0 to 1. It is <see cref="Frame.Blend"/>.</param>
    /// <returns>Where to draw it.</returns>
    public Pose Change(int card, in Pose pose, float blend)
    {
        Pose changed = pose;
        float share = IsCalm ? settings.CalmShare : 1f;

        foreach (Stand stand in stands)
        {
            if (stand.Card == card)
            {
                changed = changed with { Position = changed.Position + Vector3.Lerp(stand.Before, stand.Now, blend) };
            }
        }

        foreach (Act act in acts)
        {
            if (act.Card == card)
            {
                changed = PlayAct(changed, act, float.Lerp(act.AgeBefore, act.Age, blend), share);
            }
        }

        return changed;
    }

    /// <summary>Ends everything at once. Every card is where the movement has it.</summary>
    public void Clear()
    {
        acts.Clear();
        stands.Clear();
    }

    private void Begin(in Act act)
    {
        for (int index = acts.Count - 1; index >= 0; index--)
        {
            if (acts[index].Card == act.Card && acts[index].Kind == act.Kind)
            {
                acts.RemoveAt(index);
            }
        }

        acts.Add(act);
    }

    private Pose PlayAct(in Pose pose, in Act act, float age, float share)
    {
        return act.Kind switch
        {
            ActKind.Lunge => ChangeForLunge(pose, act, age, share),
            ActKind.Land => ChangeForLanding(pose, act, age, share),
            ActKind.Recoil => ChangeForRecoil(pose, act, age / act.Seconds, share),
            _ => pose with { Scale = pose.Scale * GetAppearingScale(age / act.Seconds, share) },
        };
    }

    private Pose ChangeForLunge(in Pose pose, in Act act, float age, float share)
    {
        float way;

        if (age < settings.LungeSeconds)
        {
            float part = age / settings.LungeSeconds;
            float rush = Math.Clamp((part - PullBackShare) / (1f - PullBackShare), 0f, 1f);
            way = part < PullBackShare ? -PullBack * MathF.Sin(part / PullBackShare * MathF.PI / 2f) : float.Lerp(-PullBack, 1f, rush * rush);
        }
        else
        {
            float back = Math.Clamp((age - settings.LungeSeconds) / settings.LungeBackSeconds, 0f, 1f);
            way = 1f - (back * back * (3f - (2f * back)));
        }

        // It is highest in the middle of each way, and it is above the others until it is back.
        float height = MathF.Sin(MathF.PI * Math.Clamp(age / act.Seconds, 0f, 1f));
        return pose with
        {
            Position = pose.Position + (act.Way * way * share) + new Vector3(0f, settings.LungeLift * height, 0f),
            Scale = pose.Scale * (1f + (LungeGrowth * height * share)),
        };
    }

    private Pose ChangeForLanding(in Pose pose, in Act act, float age, float share)
    {
        if (age >= settings.LandSeconds)
        {
            float settle = Math.Clamp((age - settings.LandSeconds) / SettleSeconds, 0f, 1f);
            return pose with { Scale = pose.Scale * (1f - (Squash * act.Strength * share * MathF.Sin(MathF.PI * settle))) };
        }

        float part = age / settings.LandSeconds;
        float fall = Math.Clamp((part - RiseShare) / (1f - RiseShare), 0f, 1f);
        float height = part < RiseShare ? MathF.Sin(part / RiseShare * MathF.PI / 2f) : 1f - (fall * fall);
        return pose with { Position = pose.Position + new Vector3(0f, settings.LandLift * act.Strength * height * share, 0f) };
    }

    private static Pose ChangeForRecoil(in Pose pose, in Act act, float part, float share)
    {
        float push = part < PushShare ? part / PushShare : MathF.Pow(1f - ((part - PushShare) / (1f - PushShare)), 2f);
        float turn = RecoilTurn * act.Strength * share * MathF.Sin(part * MathF.PI * 3f) * (1f - part);
        return pose with
        {
            Position = pose.Position + (act.Way * push * share),
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn) * pose.Rotation,
        };
    }

    private static float GetAppearingScale(float part, float share)
    {
        float grown = part < 0.7f ? MathF.Sin(part / 0.7f * MathF.PI / 2f) : 1f;
        float over = Overshoot * MathF.Sin(MathF.PI * Math.Clamp((part - 0.35f) / 0.65f, 0f, 1f));
        return float.Lerp(1f, float.Lerp(FirstScale, 1f, grown) + over, share);
    }
}
