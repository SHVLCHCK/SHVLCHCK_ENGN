// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Graphics;
using Shvlchck.MapViews;

namespace Shvlchck.FightViews;

/// <summary>
/// Draws all kinds of enemies who are seen from above. Which picture shows follows only from what somebody does in the fight. Dispose it to
/// free the pictures.
/// </summary>
/// <remarks>
/// A kind needs the animations <c>stand</c>, <c>walk</c> and <c>beaten</c>, and those that its look names for its moves. Without any, it needs
/// <c>warn</c>, <c>attack</c>, <c>rest</c> and <c>dazed</c>.
/// </remarks>
public sealed class EnemyPictures : IDisposable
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
    private readonly string lookFile;
    private readonly float secondsOfWhite;
    private readonly int stepsPerSecond;

    /// <summary>The motions of all who are there. Whoever is new gets the motion of somebody who is gone.</summary>
    private readonly Dictionary<Enemy, Motion> motions = [];

    /// <summary>Loads the pictures of all kinds.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="looks">How each kind looks, by its name.</param>
    /// <param name="lookFile">The file with the looks, for the message when a kind is missing in it.</param>
    /// <param name="secondsOfWhite">How long somebody is white after a hit.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="stepsPerSecond">How many steps the game makes in a second.</param>
    /// <exception cref="ShvlchckException">Thrown when a picture or an animation is missing.</exception>
    public EnemyPictures(
        GameData data,
        IReadOnlyDictionary<string, MapFigureLook> looks,
        string lookFile,
        float secondsOfWhite,
        GraphicsDevice graphics,
        int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(looks);
        ArgumentNullException.ThrowIfNull(graphics);

        this.lookFile = lookFile;
        this.secondsOfWhite = secondsOfWhite;
        this.stepsPerSecond = stepsPerSecond;
        kinds = looks.ToDictionary(look => look.Key, look => Load(data, look.Value, graphics));
    }

    /// <summary>Forgets everybody, for a fight that begins again.</summary>
    public void Clear()
    {
        motions.Clear();
    }

    /// <summary>Follows one step of an enemy.</summary>
    /// <param name="enemy">The enemy.</param>
    /// <exception cref="ShvlchckException">Thrown when there is no look for this kind of enemy or for its move.</exception>
    public void Step(Enemy enemy)
    {
        ArgumentNullException.ThrowIfNull(enemy);

        Fighter fighter = enemy.Fighter;
        Kind kind = FightViewErrorCodes.FindLook(kinds, enemy.Name, lookFile, "the enemy");

        if (!motions.TryGetValue(enemy, out Motion? motion))
        {
            motion = new Motion(new MapFigureMotion(kind.Animations, Stand, stepsPerSecond));
            motions.Add(enemy, motion);
        }

        if (motion.Number != fighter.Number)
        {
            motion.Number = fighter.Number;
            motion.Figure.Restart(Stand, fighter.Aim);
        }

        // Those who step aside look where they go, and those who are pushed still look at the hero.
        (string movement, float? progress) = FindMovement(enemy, kind.Moves);
        Vector2 look = movement == Walk ? enemy.Velocity : fighter.Aim;
        motion.Figure.Step(movement, look, Vector2.Distance(fighter.PreviousFeet, fighter.Feet), progress);
    }

    /// <summary>Draws an enemy.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="enemy">The enemy.</param>
    /// <param name="ground">The point on the ground between the feet, in tiles.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    public void Draw(Frame frame, Enemy enemy, Vector2 ground, float blend)
    {
        ArgumentNullException.ThrowIfNull(enemy);

        // Somebody who came in this step has no picture before the next one.
        if (motions.TryGetValue(enemy, out Motion? motion))
        {
            Fighter fighter = enemy.Fighter;
            kinds[enemy.Name].Picture.Draw(
                frame, motion.Figure, ground, blend, isWhite: fighter.SecondsSinceHit < secondsOfWhite, opacity: 1f - fighter.BeatenProgress);
        }
    }

    /// <summary>Frees the pictures.</summary>
    public void Dispose()
    {
        foreach (Kind kind in kinds.Values)
        {
            kind.Picture.Dispose();
        }
    }

    private static Kind Load(GameData data, MapFigureLook look, GraphicsDevice graphics)
    {
        string[] ofMoves = look.Moves is null ? [Warn, Attack, Rest, Dazed] : [.. look.Moves.Values.SelectMany(parts => parts).Distinct()];
        MapFigureAnimations animations = MapFigureAnimations.Load(data, look.Animations, [.. ofMoves.Union([Stand, Walk, Beaten])]);
        return new Kind(animations, new MapFigurePicture(animations, look, graphics), look.Moves);
    }

    /// <summary>Finds the movement, and how much of it is over when it must end together with a part of a move.</summary>
    private (string Movement, float? Progress) FindMovement(Enemy enemy, IReadOnlyDictionary<string, IReadOnlyList<string>>? moves)
    {
        Fighter fighter = enemy.Fighter;

        if (moves is not null && fighter is { IsBeaten: false, Move: string move })
        {
            IReadOnlyList<string> movements = FightViewErrorCodes.FindLook(moves, move, lookFile, $"the move of the {enemy.Name}");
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

    private sealed record Kind(MapFigureAnimations Animations, MapFigurePicture Picture, IReadOnlyDictionary<string, IReadOnlyList<string>>? Moves);

    private sealed class Motion(MapFigureMotion figure)
    {
        public MapFigureMotion Figure { get; } = figure;

        /// <summary>For which fighter it is. Enemies are used again, and their fighters get new numbers.</summary>
        public int Number { get; set; } = -1;
    }
}
