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
/// Draws all kinds of enemies who are seen from the side. Which picture shows follows only from what somebody does in the fight. Dispose it to
/// free the pictures.
/// </summary>
public sealed class SideEnemyPictures : IDisposable
{
    private readonly Dictionary<string, SideFigurePicture> kinds;
    private readonly Dictionary<Enemy, SideFigureMotion> figures = [];
    private readonly string lookFile;
    private readonly int stepsPerSecond;

    /// <summary>Loads the pictures of all kinds.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="looks">How each kind looks, by its name.</param>
    /// <param name="lookFile">The file with the looks, for the message when a kind is missing in it.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="stepsPerSecond">How many steps the game makes in a second.</param>
    /// <exception cref="ShvlchckException">Thrown when a picture or an animation is missing.</exception>
    public SideEnemyPictures(
        GameData data, IReadOnlyDictionary<string, SideFigureLook> looks, string lookFile, GraphicsDevice graphics, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(looks);

        this.lookFile = lookFile;
        this.stepsPerSecond = stepsPerSecond;
        kinds = looks.ToDictionary(kind => kind.Key, kind => new SideFigurePicture(data, kind.Value, graphics));
    }

    /// <summary>Forgets everybody, for a fight that begins again.</summary>
    public void Clear()
    {
        figures.Clear();
    }

    /// <summary>Follows one step of an enemy.</summary>
    /// <param name="enemy">The enemy.</param>
    /// <exception cref="ShvlchckException">Thrown when there is no look for this kind of enemy.</exception>
    public void Step(Enemy enemy)
    {
        ArgumentNullException.ThrowIfNull(enemy);

        if (!figures.TryGetValue(enemy, out SideFigureMotion? figure))
        {
            figure = new SideFigureMotion(FightViewErrorCodes.FindLook(kinds, enemy.Name, lookFile, "the enemy"), stepsPerSecond);
            figures.Add(enemy, figure);
        }

        (SidePose pose, float? progress) = FindPose(enemy);
        figure.Step(pose, MathF.Abs(enemy.Fighter.Feet.X - enemy.Fighter.PreviousFeet.X), progress);
    }

    /// <summary>Draws all enemies of a group.</summary>
    /// <param name="frame">The frame. It already uses the camera.</param>
    /// <param name="enemies">The enemies.</param>
    /// <param name="blend">How far the picture is between the last two steps, which is <see cref="Frame.Blend"/>.</param>
    public void Draw(Frame frame, ReadOnlySpan<Enemy> enemies, float blend)
    {
        foreach (Enemy enemy in enemies)
        {
            // Somebody who came in this step has no picture before the next one.
            if (figures.TryGetValue(enemy, out SideFigureMotion? figure))
            {
                Vector2 feet = Vector2.Lerp(enemy.Fighter.PreviousFeet, enemy.Fighter.Feet, blend);
                kinds[enemy.Name].Draw(frame, figure, feet, blend, enemy.FacesRight);
            }
        }
    }

    /// <summary>Frees the pictures.</summary>
    public void Dispose()
    {
        foreach (SideFigurePicture pictures in kinds.Values)
        {
            pictures.Dispose();
        }
    }

    /// <summary>Finds what an enemy does, and how much of it is over when it must end together with a part of a move.</summary>
    private static (SidePose Pose, float? Progress) FindPose(Enemy enemy)
    {
        return enemy.Fighter switch
        {
            { IsBeaten: true } => (SidePose.Beaten, null),
            { IsDazed: true } => (SidePose.Dazed, null),
            { Part: WarnPart } => (SidePose.Warn, enemy.Fighter.PartProgress),
            { Part: RestPart } => (SidePose.Rest, enemy.Fighter.PartProgress),
            { Part: not null } => (SidePose.Attack, null),
            _ => (enemy.Posture switch
            {
                EnemyPosture.Walking => SidePose.Walk,
                EnemyPosture.Turning => SidePose.Turn,
                EnemyPosture.Crouching => SidePose.Crouch,
                EnemyPosture.Rising => SidePose.Rise,
                EnemyPosture.Falling => SidePose.Fall,
                EnemyPosture.Landed => SidePose.Land,
                EnemyPosture.Flying => SidePose.Fly,
                _ => SidePose.Stand,
            }, null),
        };
    }
}
