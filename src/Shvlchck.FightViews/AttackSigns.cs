// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Graphics;

namespace Shvlchck.FightViews;

/// <summary>
/// Draws on the ground of a 3D world what everybody who warns will hit. The fight itself says it, so the picture is never wrong: a sign ends at walls and
/// has a gap behind a pillar.
/// </summary>
/// <remarks><see cref="AttackPicture"/> is the same for flat maps, and draws shots and clouds too.</remarks>
/// <example>
/// <code>
/// AttackSigns signs = new(look, RoomShapes.ToWorld);
/// // In each step, after Fight.EndStep:
/// signs.Step(fight, enemies.All, map.IsLineFree);
/// // In each picture, after the ground and before everybody who stands on it:
/// signs.Draw(frame);
/// </code>
/// </example>
/// <param name="look">How the signs look.</param>
/// <param name="toWorld">Puts a place of the map and a height above the ground into the world, such as RoomShapes.ToWorld.</param>
public sealed class AttackSigns(AttackSignLook look, Func<Vector2, float, Vector3> toWorld)
{
    private readonly AttackSignPainter painter = new(look, toWorld);
    private readonly List<HitArea> areas = [];
    private readonly List<Sign> signs = [];
    private int count;

    /// <summary>Forgets all signs, because another room begins.</summary>
    public void Clear()
    {
        count = 0;
    }

    /// <summary>Finds the signs of a step.</summary>
    /// <param name="fight">The fight.</param>
    /// <param name="enemies">Everybody who can attack.</param>
    /// <param name="isLineFree">Says whether nothing is between two places.</param>
    public void Step(Fight fight, ReadOnlySpan<Enemy> enemies, Func<Vector2, Vector2, bool> isLineFree)
    {
        ArgumentNullException.ThrowIfNull(fight);
        ArgumentNullException.ThrowIfNull(isLineFree);
        count = 0;

        foreach (Enemy enemy in enemies)
        {
            Fighter fighter = enemy.Fighter;

            if (fighter.Part is WarnPart)
            {
                fight.FindWarnedAreas(fighter, areas);

                foreach (HitArea area in areas)
                {
                    Add(area, fighter.PartProgress, hits: false, isLineFree);
                }
            }
            else if (fighter.Part is StrikePart && Fight.FindHitArea(fighter) is HitArea area)
            {
                Add(area, fighter.PartProgress, hits: true, isLineFree);
            }
        }
    }

    /// <summary>Draws all signs. Call it before everybody who stands on the ground.</summary>
    /// <param name="frame">The frame.</param>
    public void Draw(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        for (int index = 0; index < count; index++)
        {
            Sign sign = signs[index];

            if (sign.Hits)
            {
                painter.DrawHit(frame, sign.Outline, sign.Progress);
            }
            else
            {
                painter.DrawWarning(frame, sign.Outline, sign.Progress);
            }
        }
    }

    /// <summary>The objects are used again in each step, so that a long fight makes no garbage.</summary>
    private void Add(in HitArea area, float progress, bool hits, Func<Vector2, Vector2, bool> isLineFree)
    {
        if (count == signs.Count)
        {
            signs.Add(new Sign());
        }

        Sign sign = signs[count++];
        sign.Outline.Find(area, isLineFree);
        sign.Progress = progress;
        sign.Hits = hits;
    }

    private sealed class Sign
    {
        public AttackSignOutline Outline { get; } = new();

        public float Progress { get; set; }

        /// <summary>Whether it hits right now, and does not only warn.</summary>
        public bool Hits { get; set; }
    }
}
