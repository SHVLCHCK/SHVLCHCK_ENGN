// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CommonGround.Shared.Drawing;

/// <summary>Draws all kinds of enemies. Which picture shows follows only from what somebody does in the fight.</summary>
internal sealed class EnemyPictures : IDisposable
{
    private const string Stand = "stand";
    private const string Walk = "walk";
    private const string Warn = "warn";
    private const string Attack = "attack";
    private const string Rest = "rest";
    private const string Dazed = "dazed";
    private const string Beaten = "beaten";

    /// <summary>Somebody who goes slower than this stands, in tiles per second.</summary>
    private const float SlowestWalk = 0.4f;

    private readonly Dictionary<string, Kind> kinds;
    private readonly float secondsOfWhite;
    private readonly int stepsPerSecond;

    /// <summary>The motions of all who are there. Whoever is new gets the motion of somebody who is gone.</summary>
    private readonly Dictionary<Enemy, Motion> motions = [];

    /// <param name="tools">What a corner gets from the game.</param>
    /// <param name="looks">How each kind looks, by its name.</param>
    /// <param name="secondsOfWhite">How long somebody is white after a hit.</param>
    public EnemyPictures(CornerTools tools, IReadOnlyDictionary<string, FigureLook> looks, float secondsOfWhite)
    {
        this.secondsOfWhite = secondsOfWhite;
        stepsPerSecond = tools.StepsPerSecond;
        kinds = looks.ToDictionary(look => look.Key, look => Load(tools, look.Value));
    }

    /// <summary>Forgets everybody, for a fight that begins again.</summary>
    public void Clear()
    {
        motions.Clear();
    }

    /// <summary>Follows one step of an enemy.</summary>
    public void Step(Enemy enemy)
    {
        Fighter fighter = enemy.Fighter;

        if (!motions.TryGetValue(enemy, out Motion? motion))
        {
            motion = new Motion(new FigureMotion(kinds[enemy.Name].Animations, Stand, stepsPerSecond));
            motions.Add(enemy, motion);
        }

        if (motion.Number != fighter.Number)
        {
            motion.Number = fighter.Number;
            motion.Figure.Restart(Stand, fighter.Aim);
        }

        // Those who step aside look where they go, and those who are pushed still look at the heroine.
        (string movement, float? progress) = FindMovement(enemy, kinds[enemy.Name].Moves);
        Vector2 look = movement == Walk ? enemy.Velocity : fighter.Aim;
        motion.Figure.Step(movement, look, Vector2.Distance(fighter.PreviousFeet, fighter.Feet), progress);
    }

    /// <param name="frame">The frame.</param>
    /// <param name="enemy">The enemy.</param>
    /// <param name="ground">The point on the ground between the feet, in tiles.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    public void Draw(Frame frame, Enemy enemy, Vector2 ground, float blend)
    {
        // Somebody who came in this step has no picture before the next one.
        if (motions.TryGetValue(enemy, out Motion? motion))
        {
            Fighter fighter = enemy.Fighter;
            kinds[enemy.Name].Picture.Draw(
                frame, motion.Figure, ground, blend, isWhite: fighter.SecondsSinceHit < secondsOfWhite, opacity: 1f - fighter.BeatenProgress);
        }
    }

    public void Dispose()
    {
        foreach (Kind kind in kinds.Values)
        {
            kind.Picture.Dispose();
        }
    }

    private static Kind Load(CornerTools tools, FigureLook look)
    {
        string[] ofMoves = look.Moves is null ? [Warn, Attack, Rest, Dazed] : [.. look.Moves.Values.SelectMany(parts => parts).Distinct()];
        FigureAnimations animations = new(tools.Data, look.Animations, [.. ofMoves.Union([Stand, Walk, Beaten])]);
        return new Kind(animations, new FigurePicture(animations, look, tools.Graphics), look.Moves);
    }

    /// <summary>Finds the movement, and how much of it is over when it must end together with a part of a move.</summary>
    private static (string Movement, float? Progress) FindMovement(Enemy enemy, IReadOnlyDictionary<string, IReadOnlyList<string>>? moves)
    {
        Fighter fighter = enemy.Fighter;

        if (moves is not null && fighter is { IsBeaten: false, Move: string move })
        {
            IReadOnlyList<string> movements = moves[move];
            return (movements[Math.Min(fighter.PartIndex, movements.Count - 1)], fighter.PartProgress);
        }

        return fighter switch
        {
            { IsBeaten: true } => (Beaten, fighter.BeatenProgress),
            { IsDazed: true } or { Part: RestPart { IsOpen: true } } => (Dazed, null),
            { Part: WarnPart } => (Warn, fighter.PartProgress),
            { Part: RestPart } => (Rest, fighter.PartProgress),
            { Part: not null } => (Attack, null),
            _ => (enemy.Velocity.Length() > SlowestWalk ? Walk : Stand, null),
        };
    }

    private sealed record Kind(FigureAnimations Animations, FigurePicture Picture, IReadOnlyDictionary<string, IReadOnlyList<string>>? Moves);

    private sealed class Motion(FigureMotion figure)
    {
        public FigureMotion Figure { get; } = figure;

        /// <summary>For which fighter it is. Enemies are used again, and their fighters get new numbers.</summary>
        public int Number { get; set; } = -1;
    }
}
