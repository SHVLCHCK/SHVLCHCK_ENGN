// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardMatches;
using Shvlchck.CardViews;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.CardMatchViews;

/// <summary>
/// Shows what happens in a match with cards, one thing after the other: a card rushes at another one, both are hurt, numbers rise, and what was
/// destroyed burns. A file says which effects and sounds belong to what.
/// </summary>
/// <remarks>
/// The match itself does everything at once and never waits. So draw the table and its numbers from <see cref="View"/>, and ask the view of the match
/// what the player can do. In each step, call <see cref="Step"/>, which also moves the <see cref="CardMovement"/>. When the player does not want to
/// wait, call <see cref="Finish"/>, and everything is as the match is.<br/>
/// Effects are drawn on an upright table, as <see cref="Pose.StandUp(Vector3)"/> has it, with a camera that looks straight at it.
/// </remarks>
public sealed class MatchShow : IDisposable
{
    private const int MostThings = 2500;
    private const int MostEffects = 96;
    private const float ShardDelay = 0.03f;
    private const float AsideLift = 0.12f;
    private const float LandStrengthOfToken = 0.5f;
    private const float SecondsToLookAtFlight = 0.5f;

    private readonly ShownMatch shown;
    private readonly CardMovement movement;
    private readonly MatchEffects effects;
    private readonly IMatchTable table;
    private readonly CardActs acts;
    private readonly CardStandIns standIns;
    private readonly MatchPlaceFinder places;
    private readonly MatchClash clash;
    private readonly ShardWatch shards;
    private readonly MatchSoundQueue? soundQueue;
    private readonly MatchEffectQueue queue;
    private readonly EffectPlayer player;
    private readonly EffectFeel feel = new() { CanFreeze = false };
    private readonly MatchPace pace;
    private readonly float stepSeconds;
    private readonly List<MatchEvent> begun = [];
    private EffectRehearsal? rehearsal;
    private float hold;

    /// <summary>Gets ready to show a match from now on.</summary>
    /// <param name="shown">The match, from <see cref="CardMatch.CreateShownMatch"/>, for the side that looks.</param>
    /// <param name="movement">The cards on the table. Make it with the cards of <see cref="ShownMatch.View"/>, and let this step it.</param>
    /// <param name="size">How large the cards are, as for the movement.</param>
    /// <param name="effects">The effects.</param>
    /// <param name="table">Where things without a card are, and what the cards look like.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="wordFont">The font for numbers and words. It may be null when no effect has any.</param>
    /// <param name="stepsPerSecond">How many steps make one second, as in the <c>game.json</c> of the game.</param>
    /// <param name="sounds">The sounds, or null for a silent match. Each one is heard when its effect is seen.</param>
    /// <exception cref="ArgumentNullException">Thrown when something is null, also the font when an effect needs it.</exception>
    public MatchShow(
        ShownMatch shown,
        CardMovement movement,
        CardSize size,
        MatchEffects effects,
        IMatchTable table,
        GraphicsDevice graphics,
        Font? wordFont,
        int stepsPerSecond,
        MatchSounds? sounds = null)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(movement);
        ArgumentNullException.ThrowIfNull(size);
        ArgumentNullException.ThrowIfNull(effects);
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentOutOfRangeException.ThrowIfLessThan(stepsPerSecond, 1);

        if (wordFont is null && effects.All.FirstOrDefault(effect => effect.HasWords) is Effect speaking)
        {
            throw new ArgumentNullException(nameof(wordFont), $"The effect \"{speaking.Name}\" has words, so the show needs a font.");
        }

        this.shown = shown;
        this.movement = movement;
        this.effects = effects;
        this.table = table;
        pace = effects.File.Pace;
        stepSeconds = 1f / stepsPerSecond;
        acts = new CardActs(effects.File.Movement, stepsPerSecond);

        // Calm means that nothing shakes or flashes at all, and not only less. So much happens in a match that even a little would be a lot.
        player = new EffectPlayer(graphics, ParticleView.Flat, MostThings, MostEffects) { WordFont = wordFont, CalmShare = 0f };
        standIns = new CardStandIns(graphics, table, size);
        places = new MatchPlaceFinder(shown, movement, acts, standIns, table);
        clash = new MatchClash(shown);
        shards = new ShardWatch(shown);
        MatchConditions conditions = new(shown, player, table);
        soundQueue = sounds is null ? null : new MatchSoundQueue(sounds, conditions, places);
        queue = new MatchEffectQueue(shown, movement, effects, player, places, standIns, table, conditions, soundQueue);
        rehearsal = new EffectRehearsal(graphics, effects, wordFont);

        foreach (Effect effect in effects.All)
        {
            player.Prepare(effect);
        }

        shards.Remember();
    }

    /// <summary>Gets the match as it is shown now. Draw everything from it.</summary>
    public MatchView View => shown.View;

    /// <summary>Gets the events that began to be shown since <see cref="ClearEvents"/>, such as for a log that one can read.</summary>
    public IReadOnlyList<MatchEvent> Events => begun;

    /// <summary>Gets whether something of the match is still to be seen. Sparks that only go out do not count, and neither do cards on their way.</summary>
    public bool IsShowing => shown.HasNext || hold > 0f || clash.Rusher is not null || queue.HasAny || acts.IsActing || standIns.HasAny;

    /// <summary>Gets whether any effect is still seen.</summary>
    public bool HasEffects => player.EffectCount > 0;

    /// <summary>Gets how many effects are seen at the moment, such as for measuring.</summary>
    public int EffectCount => player.EffectCount;

    /// <summary>
    /// Gets or sets whether there is no shaking and no flash, and whether ways are short, for players who chose that. Everything still has its sign.
    /// </summary>
    public bool IsCalm
    {
        get => player.IsCalm;
        set
        {
            player.IsCalm = value;
            acts.IsCalm = value;
        }
    }

    /// <summary>Forgets the events that began until now.</summary>
    public void ClearEvents()
    {
        begun.Clear();
    }

    /// <summary>Lets the next event wait longer, such as while somebody reads a card that was played.</summary>
    /// <param name="seconds">How long, in seconds.</param>
    public void Hold(float seconds)
    {
        hold = MathF.Max(hold, seconds);
    }

    /// <summary>Shows one effect on a card of the table although nothing happened, such as to look at it while one changes its file.</summary>
    /// <remarks>An effect that goes on until something ends it, such as a tail of light, flies and is over when it arrives.</remarks>
    /// <param name="effect">The name of the effect in the file, such as <c>destroyed</c>.</param>
    /// <param name="group">The group of cards whose version is shown, or null for the usual one.</param>
    /// <param name="card">The number of a card that can be seen.</param>
    /// <param name="says">What a part with a word says, or null for its own text.</param>
    /// <param name="to">Where it ends, or null when it goes nowhere.</param>
    public void ShowEffect(string effect, string? group, int card, string? says = null, Vector3? to = null)
    {
        if (places.FindPose(card) is not Pose pose || View.GetCard(card) is not MatchCard known)
        {
            return;
        }

        Effect found = effects.Find(effect, group);
        PlayingEffect playing = queue.Start(found, pose.Position);

        if (says is not null)
        {
            playing.Say(says);
        }

        if (found.Seconds is null)
        {
            queue.Fly(playing, found, pose.Position, to ?? pose.Position, SecondsToLookAtFlight);
        }
        else if (to is Vector3 end)
        {
            MatchEffectQueue.Reach(playing, pose.Position, end);
        }

        if (MatchEffectsReader.ChangesCard(found.File))
        {
            _ = standIns.Begin(known, pose, staysThere: true, playing);
        }
    }

    /// <summary>Plays one step: what happened in the match, the cards on the table, and all effects.</summary>
    public void Step()
    {
        int left = shown.EventCount - shown.ShownCount;
        float speed = Math.Clamp(1f + ((left - pace.HurryFrom) / MathF.Max(pace.HurryFrom, 1f)), 1f, pace.MostSpeed);
        acts.Speed = speed;
        hold -= stepSeconds * speed;
        ShowWhatIsDue();

        movement.Step(View.Cards);
        StandInTheWay();
        acts.Step();
        standIns.Step(stepSeconds, places);
        queue.Step(stepSeconds, speed);

        player.Step(stepSeconds);
        feel.Step(stepSeconds, player.Wishes);
    }

    /// <summary>
    /// Ends the showing at once, when the player does something and does not want to wait. Every card is where it belongs, and all events began. Sparks
    /// that are in the air go out by themselves. Of the sounds, only those are heard that the file wants even when they are skipped.
    /// </summary>
    public void Finish()
    {
        EndShowing(isHeard: true);
    }

    /// <summary>Ends the showing without a sound, and takes all effects away too, such as for a picture of the table alone.</summary>
    public void Clear()
    {
        EndShowing(isHeard: false);
        player.Clear();
        feel.Clear();
    }

    /// <summary>Says whether a card is not to be drawn, because an effect shows it in its place or because it is gone already.</summary>
    /// <param name="card">The number of the card.</param>
    public bool IsHidden(int card)
    {
        return queue.IsLeaving(card) || standIns.Find(card) is not null;
    }

    /// <summary>Says whether a card does something above the others, so that it should be drawn after them.</summary>
    /// <param name="card">The number of the card.</param>
    public bool IsRaised(int card)
    {
        return acts.IsCardActing(card) || acts.IsAside(card);
    }

    /// <summary>Finds where a card is while it attacks, blocks or lands.</summary>
    /// <param name="card">The number of the card.</param>
    /// <param name="pose">Where the movement has it.</param>
    /// <param name="blend">How far the picture is between the last two steps, from 0 to 1. It is <see cref="Frame.Blend"/>.</param>
    /// <returns>Where to draw it.</returns>
    public Pose Arrange(int card, in Pose pose, float blend)
    {
        return acts.Change(card, pose, blend);
    }

    /// <summary>Draws the cards on which effects act, and all effects. Draw the table before, with the same camera.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="blend">How far the picture is between the last two steps, from 0 to 1. It is <see cref="Frame.Blend"/>.</param>
    /// <param name="cardLayer">The layer for cards that burn, break or appear.</param>
    /// <param name="effectLayer">The layer for the effects.</param>
    public void Draw(Frame frame, float blend, int cardLayer, int effectLayer)
    {
        ArgumentNullException.ThrowIfNull(frame);

        if (rehearsal is not null && !standIns.HasAny && FindAnyCard() is MatchCard card)
        {
            rehearsal.Draw(frame, table.FindMiddle(), standIns.First, card, cardLayer, effectLayer);
            rehearsal = null;
        }

        standIns.Draw(frame, blend, cardLayer);
        player.Draw(frame, blend, effectLayer);
        feel.Show(frame, blend);
    }

    /// <summary>Frees the pictures in which cards burn.</summary>
    public void Dispose()
    {
        standIns.Dispose();
    }

    private void EndShowing(bool isHeard)
    {
        soundQueue?.Clear(isHeard);

        while (shown.HasNext)
        {
            MatchEvent happened = shown.GetEvent(shown.ShownCount);

            if (isHeard)
            {
                soundQueue?.PlaySkipped(effects.FindBeat(happened), happened);
                soundQueue?.PlaySkipped(effects.FindKeywordBeat(happened), happened);
            }

            begun.Add(shown.ShowNext());
        }

        shown.ShowAll();
        hold = 0f;
        clash.End();
        queue.Clear();
        acts.Clear();
        standIns.EndAll();
        movement.Finish(View.Cards);
        shards.Remember();
    }

    private MatchCard? FindAnyCard()
    {
        for (int place = 0; place < View.Places.All.Count; place++)
        {
            foreach (int? card in View.Cards.GetCards(place))
            {
                if (card is int number && View.GetCard(number) is MatchCard known)
                {
                    return known;
                }
            }
        }

        return null;
    }

    private void ShowWhatIsDue()
    {
        while (hold <= 0f)
        {
            if (clash.Rusher is not null)
            {
                ShowClash();
            }
            else if (!shown.HasNext)
            {
                hold = 0f;

                if (!shown.IsUpToDate)
                {
                    shown.ShowAll();
                }

                return;
            }
            else if (!TryRush())
            {
                ShowNext();
            }
        }
    }

    /// <summary>Shows one event, and waits as long as the file says.</summary>
    private void ShowNext()
    {
        MatchEvent happened = ShowOne(out float seconds, out float? secondsToSame);
        bool isSameNext = shown.HasNext && shown.GetEvent(shown.ShownCount) is MatchEvent next && next.Kind == happened.Kind && next.Keyword == happened.Keyword;
        hold = isSameNext ? secondsToSame ?? seconds : seconds;
    }

    private MatchEvent ShowOne(out float seconds, out float? secondsToSame)
    {
        MatchEvent happened = shown.GetEvent(shown.ShownCount);
        MatchBeat? beat = effects.FindBeat(happened);
        MatchBeat? keywordBeat = effects.FindKeywordBeat(happened);
        MoveCard(happened);
        queue.Add(beat, happened);
        queue.Add(keywordBeat, happened);
        _ = shown.ShowNext();
        queue.FindNewCards();
        shards.ShowChanges(effects, queue, ShardDelay);
        begun.Add(happened);
        seconds = MathF.Max(beat?.Seconds ?? 0f, keywordBeat?.Seconds ?? 0f);
        secondsToSame = keywordBeat is null ? beat?.SecondsToSame : beat is null ? keywordBeat.SecondsToSame : null;
        return happened;
    }

    /// <summary>Lets cards land, appear, come out of others, or vanish.</summary>
    private void MoveCard(in MatchEvent happened)
    {
        if (happened.Card is not int card)
        {
            return;
        }

        switch (happened.Kind)
        {
            case MatchEventKind.TokenMade:
                movement.StartFrom(card, start: null);
                acts.Appear(card);
                break;
            case MatchEventKind.CopyMade:
                movement.StartFrom(card, happened.Other is int original ? movement.Find(original)?.Pose : null);
                acts.Appear(card);
                break;
            case MatchEventKind.TokenLeft:
                movement.StartFrom(card, start: null);
                break;
            case MatchEventKind.CardEntered:
                acts.Land(card, happened.Printed?.IsToken == true ? LandStrengthOfToken : 1f);
                break;
            case MatchEventKind.SideChanged:
                acts.Land(card);
                break;
        }
    }

    /// <summary>When the next thing is a hit in a fight, the card that hits rushes at its target first.</summary>
    private bool TryRush()
    {
        if (clash.FindComingHit(shown.ShownCount) is not MatchEvent hit || hit.Other is not int source || places.FindCard(source) is not Vector3 from)
        {
            return false;
        }

        Vector3? target = hit.Kind == MatchEventKind.PlayerDamaged ? places.FindPlayer(hit.Side) : hit.Card is int card ? places.FindCard(card) : null;

        if (target is not Vector3 to)
        {
            return false;
        }

        clash.Begin(source);
        acts.Lunge(source, from, to);
        hold += effects.File.Movement.LungeSeconds;
        return true;
    }

    /// <summary>The card is there: everything that belongs to this clash happens at once.</summary>
    private void ShowClash()
    {
        float longest = 0f;
        CardKeyword? before = null;

        while (shown.HasNext && clash.Has(shown.GetEvent(shown.ShownCount), before))
        {
            MatchEvent happened = ShowOne(out float seconds, out _);
            longest = MathF.Max(longest, seconds);
            before = happened.Kind == MatchEventKind.KeywordWorked ? happened.Keyword : null;

            if (clash.IsHit(happened) && happened.Other is int source)
            {
                clash.Add(happened);
                PushAway(happened, source);
            }
        }

        clash.End();
        hold = longest;
    }

    private void PushAway(in MatchEvent hit, int source)
    {
        if (hit.Card is int card && card != clash.Rusher && places.FindCard(card) is Vector3 at && places.FindCard(source) is Vector3 from)
        {
            acts.Recoil(card, at, from, strength: 1f + (Math.Min(hit.Amount, 10) * 0.1f));
        }
    }

    /// <summary>Cards that attack step forward, and each blocker goes in the way of its attacker.</summary>
    private void StandInTheWay()
    {
        acts.CallBack();

        foreach (int attacker in View.Attackers)
        {
            if (View.GetCard(attacker) is MatchCard card)
            {
                float way = table.FindPlayer(1 - card.Side).Z - table.FindPlayer(card.Side).Z;
                acts.StepAside(attacker, new Vector3(0f, 0f, MathF.Sign(way) * pace.AttackStep));
            }
        }

        foreach (MatchBlock block in View.Blocks)
        {
            if (movement.Find(block.Blocker)?.Pose.Position is Vector3 blocker && movement.Find(block.Attacker)?.Pose.Position is Vector3 attacker)
            {
                float side = MathF.Sign(blocker.Z - attacker.Z);
                Vector3 goal = attacker + new Vector3(FindPlaceBeside(block) * pace.BlockSpacing, AsideLift, side * pace.BlockGap);
                acts.StepAside(block.Blocker, goal - blocker);
            }
        }
    }

    /// <summary>Several blockers of one attacker stand beside each other. Gives how many places a blocker is right of the middle.</summary>
    private float FindPlaceBeside(in MatchBlock block)
    {
        int count = 0;
        int index = 0;

        foreach (MatchBlock other in View.Blocks)
        {
            if (other.Attacker == block.Attacker)
            {
                index = other.Blocker == block.Blocker ? count : index;
                count++;
            }
        }

        return index - ((count - 1) / 2f);
    }
}
