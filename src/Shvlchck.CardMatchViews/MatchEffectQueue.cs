// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardMatches;
using Shvlchck.CardViews;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.CardMatchViews;

/// <summary>Chooses the effects of what happens, starts each one when it is its turn, and lets it fly to where it belongs.</summary>
internal sealed class MatchEffectQueue(
    ShownMatch shown, CardMovement movement, MatchEffects effects, EffectPlayer player, MatchPlaceFinder places, CardStandIns standIns, IMatchTable table)
{
    private readonly MatchEffectWords words = new(effects);
    private readonly List<WaitingUse> waiting = [];
    private readonly List<FlyingEffect> flying = [];
    private readonly List<(int Card, int Place)> leaving = [];
    private int seed;

    /// <summary>An effect that begins in this step or a little later, with the places that it had when its event was shown.</summary>
    private record struct WaitingUse(MatchEffectUse Use, MatchEvent Event, int? Shard, string? Group, Vector3? At, Vector3? To, Pose? Pose, MatchCard? Card, float Seconds);

    /// <summary>An effect on its way. One that goes on by itself, such as a tail of light, has to be ended when it arrives.</summary>
    private record struct FlyingEffect(PlayingEffect Effect, Vector3 From, Vector3 To, float Seconds, bool GoesOn, float Age);

    public bool HasAny => waiting.Count > 0 || flying.Count > 0;

    private MatchView View => shown.View;

    /// <summary>Says whether a card is gone in the picture, although the match shows its event only now.</summary>
    public bool IsLeaving(int card)
    {
        foreach ((int gone, _) in leaving)
        {
            if (gone == card)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Adds the effects of something that is about to be shown. Cards that leave must still be there.</summary>
    /// <param name="beat">What the file says about it, or null for nothing.</param>
    /// <param name="happened">What happened.</param>
    /// <param name="shard">The shard that it is about, or null.</param>
    /// <param name="delay">How long the effects wait besides what the file says, in seconds.</param>
    public void Add(MatchBeat? beat, in MatchEvent happened, int? shard = null, float delay = 0f)
    {
        for (int index = 0; index < (beat?.Shows?.Count ?? 0); index++)
        {
            MatchEffectUse use = beat!.Shows![index];

            if (Fits(use, happened))
            {
                Add(use, happened, shard, delay);
            }
        }
    }

    /// <summary>Gives effects on whole cards the cards that are there only now, because the event brought them.</summary>
    public void FindNewCards()
    {
        for (int index = 0; index < waiting.Count; index++)
        {
            WaitingUse use = waiting[index];

            if (use.Use.ActsOnCard == true && use.Card is null && use.Event.Card is int card)
            {
                waiting[index] = use with { Card = View.GetCard(card) };
            }
        }
    }

    /// <summary>Starts what has waited long enough, and lets all effects fly on.</summary>
    /// <param name="stepSeconds">How long one step is.</param>
    /// <param name="speed">How many times as fast the match is shown at the moment.</param>
    public void Step(float stepSeconds, float speed)
    {
        StartWaiting(stepSeconds * speed);
        StepFlying(stepSeconds);
        ForgetCardsThatLeft();
    }

    public void Clear()
    {
        foreach (FlyingEffect flight in flying.Where(flight => flight.GoesOn))
        {
            flight.Effect.End();
        }

        waiting.Clear();
        flying.Clear();
        leaving.Clear();
    }

    /// <summary>Starts an effect without an event.</summary>
    public PlayingEffect Start(Effect effect, Vector3 at)
    {
        return player.Start(effect, Pose.StandUp(at), seed++);
    }

    /// <summary>Lets an effect fly from one place to another.</summary>
    /// <param name="playing">The effect, which was started already.</param>
    /// <param name="effect">What it is.</param>
    /// <param name="from">Where it begins.</param>
    /// <param name="to">Where it arrives.</param>
    /// <param name="seconds">How long it takes.</param>
    public void Fly(PlayingEffect playing, Effect effect, Vector3 from, Vector3 to, float seconds)
    {
        PointAlong(playing, from, to);
        flying.Add(new FlyingEffect(playing, from, to, seconds, GoesOn: effect.Seconds is null, Age: 0f));
    }

    /// <summary>Lets an effect reach from one place to another, such as a beam.</summary>
    public static void Reach(PlayingEffect effect, Vector3 from, Vector3 to)
    {
        PointAlong(effect, from, to);
        effect.ReachTo(Pose.StandUp(to));
    }

    private static void PointAlong(PlayingEffect effect, Vector3 from, Vector3 to)
    {
        Vector3 way = Pose.StandUp(to - from);

        if (way.LengthSquared() > 0.0001f)
        {
            effect.PointAlong(Vector3.Normalize(way));
        }
    }

    private void Add(MatchEffectUse use, in MatchEvent happened, int? shard, float delay)
    {
        string? group = use.GroupOf == MatchEffectGroup.Other ? happened.OtherPrinted?.Group : happened.Printed?.Group ?? happened.Group;
        Vector3? at = places.Find(use.At, happened, shard);
        Vector3? to = use.To is MatchEffectPlace end ? places.Find(end, happened, shard) : null;
        Pose? pose = null;
        MatchCard? card = null;

        if (use.ActsOnCard == true && happened.Card is int number && Leaves(happened.Kind))
        {
            card = View.GetCard(number);
            pose = places.FindPose(number) ?? new Pose(places.Find(MatchEffectPlace.Hand, happened, shard) ?? table.FindMiddle(), Quaternion.Identity, 1f);
            movement.StartFrom(number, start: null);

            if (card is MatchCard known)
            {
                leaving.Add((number, known.Place));
            }
        }

        waiting.Add(new WaitingUse(use, happened, shard, group, at, to, pose, card, (use.Wait ?? 0f) + delay));
    }

    private bool Fits(MatchEffectUse use, in MatchEvent happened)
    {
        PrintedCard? printed = happened.Printed;
        return (use.Calm is null || use.Calm == player.IsCalm)
            && (use.Side is null || use.Side == FindSide(happened.Side))
            && (use.Least is null || happened.Amount >= use.Least)
            && (use.Most is null || happened.Amount <= use.Most)
            && (use.Tokens is null || use.Tokens == IsToken(happened))
            && (use.Kinds is null || (printed is not null && use.Kinds.Contains(printed.Kind)))
            && (use.Grades is null || (printed is not null && table.GetGrade(printed) is string grade && use.Grades.Contains(grade)));
    }

    private bool IsToken(in MatchEvent happened)
    {
        return happened.Printed?.IsToken == true || happened.Kind == MatchEventKind.CopyMade || (happened.Card is int card && View.GetCard(card)?.IsToken == true);
    }

    private MatchEffectSide FindSide(int? side)
    {
        return side is null ? MatchEffectSide.Nobody : side == (View.Side ?? 0) ? MatchEffectSide.Own : MatchEffectSide.Other;
    }

    /// <summary>After these events the card is somewhere else or gone, so its picture stays where it was.</summary>
    private static bool Leaves(MatchEventKind kind)
    {
        return kind is MatchEventKind.Destroyed or MatchEventKind.Sacrificed or MatchEventKind.ReturnedToHand or MatchEventKind.TokenLeft or MatchEventKind.CardPlayed
            or MatchEventKind.CardDiscarded or MatchEventKind.CardDrawnTooMany or MatchEventKind.CardFoundTooMany or MatchEventKind.CardPutAwayFromDeck;
    }

    private void StartWaiting(float seconds)
    {
        int kept = 0;

        for (int index = 0; index < waiting.Count; index++)
        {
            WaitingUse use = waiting[index] with { Seconds = waiting[index].Seconds - seconds };

            if (use.Seconds > 0f)
            {
                waiting[kept] = use;
                kept++;
            }
            else
            {
                Start(use);
            }
        }

        waiting.RemoveRange(kept, waiting.Count - kept);
    }

    private void Start(in WaitingUse waited)
    {
        MatchEffectUse use = waited.Use;
        bool isGone = Leaves(waited.Event.Kind);

        // A card may have moved while the effect waited, and one that the event brought is there only now.
        Vector3? start = isGone ? waited.At : places.Find(use.At, waited.Event, waited.Shard) ?? waited.At;
        Vector3? end = waited.To ?? (use.To is MatchEffectPlace place ? places.Find(place, waited.Event, waited.Shard) : null);

        if (start is not Vector3 at || (use.To is not null && end is null))
        {
            return;
        }

        Effect effect = effects.Find(use.Effect, waited.Group);
        PlayingEffect playing = Start(effect, at);
        playing.Adjust(size: use.Size ?? 1f);

        if (use.Says is MatchEffectWord word && words.Write(word, waited.Event) is string text)
        {
            playing.Say(text);
        }

        if (end is Vector3 to)
        {
            if (use.FlySeconds is float seconds)
            {
                Fly(playing, effect, at, to, seconds);
            }
            else
            {
                Reach(playing, at, to);
            }
        }

        if (use.ActsOnCard == true && waited.Card is MatchCard card)
        {
            ActOnCard(waited, card, at, playing, staysThere: !isGone);
        }
    }

    private void ActOnCard(in WaitingUse waited, in MatchCard card, Vector3 at, PlayingEffect playing, bool staysThere)
    {
        Pose pose = waited.Pose ?? places.FindPose(card.Number) ?? new Pose(at, Quaternion.Identity, 1f);
        CardStandIn standIn = standIns.Begin(card, pose, staysThere, playing);

        if (waited is { To: Vector3 end, Use.FlySeconds: float seconds })
        {
            standIn.FlyTo(end, seconds, waited.Use.Grows ?? 1f);
        }
    }

    private void StepFlying(float stepSeconds)
    {
        for (int index = flying.Count - 1; index >= 0; index--)
        {
            FlyingEffect flight = flying[index] with { Age = flying[index].Age + stepSeconds };
            float share = Math.Clamp(flight.Age / flight.Seconds, 0f, 1f);
            flight.Effect.MoveTo(Pose.StandUp(Vector3.Lerp(flight.From, flight.To, share * share * (3f - (2f * share)))));

            if (share >= 1f || !flight.Effect.IsPlaying)
            {
                flying.RemoveAt(index);

                if (flight.GoesOn)
                {
                    flight.Effect.End();
                }
            }
            else
            {
                flying[index] = flight;
            }
        }
    }

    private void ForgetCardsThatLeft()
    {
        for (int index = leaving.Count - 1; index >= 0; index--)
        {
            if (View.GetCard(leaving[index].Card)?.Place != leaving[index].Place)
            {
                leaving.RemoveAt(index);
            }
        }
    }
}
