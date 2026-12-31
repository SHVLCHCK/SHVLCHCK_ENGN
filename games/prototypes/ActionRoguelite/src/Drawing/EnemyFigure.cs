// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>The figure of one enemy. It shows what the rules say, and can be used again for another enemy of the same kind.</summary>
internal sealed class EnemyFigure
{
    /// <summary>The parts of a figure that say one of these names only show while its lantern shines or is out.</summary>
    private const string Lit = "lit";
    private const string Dark = "dark";

    /// <summary>The parts with this name only show while it is about to throw something, such as a chair.</summary>
    private const string Loaded = "loaded";

    /// <summary>The parts with one of these names only show while it is quiet, or while it warns and hits, such as an open mouth.</summary>
    private const string Calm = "calm";
    private const string Angry = "angry";

    private const string Standing = "stand";
    private const string Running = "run";
    private const string BeingHit = "hit";
    private const string BeingBeaten = "beaten";

    /// <summary>In tiles per second. Below it, an enemy stands.</summary>
    private const float LeastRunningSpeed = 0.35f;

    /// <summary>So much of its height is below the ground while an enemy is in a hole.</summary>
    private const float ShareInHole = 0.5f;

    /// <summary>In parts of the way per second: how quickly an enemy falls into a hole and how quickly a color changes.</summary>
    private const float FallingSpeed = 12f;
    private const float TintSpeed = 9f;

    private readonly FigureModel model;
    private MovesFile? moves;
    private readonly FigureActor actor;
    private float depth;
    private float previousDepth;

    /// <param name="model">What it looks like.</param>
    /// <param name="entry">How large it is.</param>
    public EnemyFigure(FigureModel model, FigureEntry entry)
    {
        this.model = model;
        Entry = entry;
        actor = new FigureActor(model, Standing, Vector3.Zero, Vector2.UnitY, entry.Height);
    }

    public FigureEntry Entry { get; }

    /// <summary>The number of the fighter that it shows.</summary>
    public int Number { get; private set; }

    /// <summary>What effects do to it.</summary>
    public FigureLook Look { get; } = new();

    /// <summary>The flash after the last hit.</summary>
    public PlayingEffect Flash { get; set; }

    /// <summary>Whether the enemy warns or hits right now.</summary>
    public static bool IsAttacking(Fighter fighter)
    {
        return fighter.Part is WarnPart or StrikePart or DashPart && !fighter.IsBeaten;
    }

    /// <summary>Shows another enemy from now on.</summary>
    /// <param name="fighter">The enemy.</param>
    /// <param name="tint">The color of those who do not attack.</param>
    /// <param name="moves">All moves as they are in this room.</param>
    public void Begin(Fighter fighter, Color tint, MovesFile moves)
    {
        // Each begins somewhere else, so that a crowd does not breathe as one.
        const float ShareBetweenTwo = 0.382f;
        this.moves = moves;
        Number = fighter.Number;
        Choose(fighter, canCall: true);
        Flash.Stop();
        Look.Restore();
        actor.Restart(
            Standing, RoomShapes.ToWorld(fighter.Feet), RoomShapes.ToGround(fighter.Aim), startsAt: fighter.Number * ShareBetweenTwo % 1f);
        actor.Tint = tint;
        depth = Entry.Height;
        previousDepth = depth;
    }

    /// <summary>Plays one step.</summary>
    /// <param name="enemy">The enemy that it shows.</param>
    /// <param name="tint">The color of those who do not attack.</param>
    /// <param name="canCall">Whether its lantern still shines.</param>
    /// <param name="holds">The move of those who are in a hole.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Step(Enemy enemy, Color tint, bool canCall, string holds, float seconds)
    {
        Fighter fighter = enemy.Fighter;
        bool isRunning = Vector2.Distance(fighter.Feet, fighter.PreviousFeet) > LeastRunningSpeed * seconds && !fighter.IsCarried;
        actor.Player.Play(isRunning ? Running : Standing);
        Choose(fighter, canCall);
        LeadMovement(fighter);
        previousDepth = depth;
        depth = FindDepth(fighter, holds, seconds);
        Color wanted = IsAttacking(fighter) || fighter.IsBeaten ? Color.White : tint;
        actor.Tint = Color.Blend(actor.Tint, wanted, MathF.Min(TintSpeed * seconds, 1f));
        actor.Step(RoomShapes.ToWorld(fighter.Feet), RoomShapes.ToGround(fighter.Aim), seconds);
    }

    /// <summary>Draws it.</summary>
    /// <param name="drawing">The picture.</param>
    /// <param name="painter">What draws all figures.</param>
    /// <param name="fighter">The enemy that it shows.</param>
    /// <param name="attackerLine">The line around whoever attacks.</param>
    public void Draw(in FigureDrawing drawing, FigurePainter painter, Fighter fighter, Graphics.Silhouette attackerLine)
    {
        // Nothing of it is above the ground, and its line would shine through.
        if (fighter.IsHidden || depth >= Entry.Height)
        {
            return;
        }

        Vector2 place = Vector2.Lerp(fighter.PreviousFeet, fighter.Feet, drawing.Blend);
        Vector3 feet = RoomShapes.ToWorld(place, -float.Lerp(previousDepth, depth, drawing.Blend));
        painter.Draw(drawing, actor, Look, Entry, feet, IsAttacking(fighter) ? attackerLine : null);
    }

    /// <summary>Finds out which of the parts show that are not always there.</summary>
    private void Choose(Fighter fighter, bool canCall)
    {
        actor.Chosen.Clear();
        actor.Chosen.Add(canCall ? Lit : Dark);
        actor.Chosen.Add(IsAttacking(fighter) ? Angry : Calm);

        if (IsAboutToThrow(fighter))
        {
            actor.Chosen.Add(Loaded);
        }
    }

    private bool IsAboutToThrow(Fighter fighter)
    {
        return fighter is { Move: string move, Part: WarnPart, IsBeaten: false } && moves!.GetMove(move)[fighter.PartIndex + 1] is ShootPart;
    }

    private void LeadMovement(Fighter fighter)
    {
        if (fighter.IsBeaten)
        {
            actor.Player.LeadOver(BeingBeaten, fighter.BeatenProgress);
        }
        else if (fighter.Move is string move && model.Movements.TryGetValue(move, out FigureMovement? movement))
        {
            actor.Player.LeadOver(move, MoveTiming.Find(movement, moves!.GetMove(move), fighter.PartIndex, fighter.PartProgress));
        }
        else if (fighter.IsDazed)
        {
            actor.Player.LeadOver(BeingHit, 1f - MathF.Exp(-fighter.SecondsSinceHit * FallingSpeed));
        }
    }

    /// <summary>Finds how deep it is in the ground. Everybody comes out of it, and whoever is in a hole stands lower.</summary>
    private float FindDepth(Fighter fighter, string holds, float seconds)
    {
        if (fighter.Move == RoomVisit.ClimbOut)
        {
            float left = 1f - fighter.PartProgress;
            return Entry.Height * left * left;
        }

        if (FindDepthOfDigging(fighter) is float digging)
        {
            return digging;
        }

        // A hole is left with the last part of the move.
        bool isInHole = fighter.Move == holds && !fighter.IsBeaten && fighter.Part is RestPart;
        return float.Lerp(depth, isInHole ? Entry.Height * ShareInHole : 0f, MathF.Min(FallingSpeed * seconds, 1f));
    }

    /// <summary>
    /// Finds how deep somebody is who digs through the ground: it sinks until the hidden part of its move begins, stays below while it warns, and comes up
    /// with the blow.
    /// </summary>
    /// <returns>The depth, or null when its move has no hidden part or that is over.</returns>
    private float? FindDepthOfDigging(Fighter fighter)
    {
        if (fighter is not { Move: string move, IsBeaten: false })
        {
            return null;
        }

        IReadOnlyList<MovePart> parts = moves!.GetMove(move);
        int hidden = FindHiddenPart(parts);

        if (hidden < 0)
        {
            return null;
        }

        return fighter.Part switch
        {
            _ when fighter.PartIndex == hidden - 1 => Entry.Height * fighter.PartProgress * fighter.PartProgress,
            _ when fighter.PartIndex < hidden => null,
            StrikePart => Entry.Height * (1f - fighter.PartProgress),
            RestPart => null,
            _ => Entry.Height,
        };
    }

    private static int FindHiddenPart(IReadOnlyList<MovePart> parts)
    {
        for (int index = 0; index < parts.Count; index++)
        {
            if (parts[index] is OwnPart { IsHidden: true })
            {
                return index;
            }
        }

        return -1;
    }
}
