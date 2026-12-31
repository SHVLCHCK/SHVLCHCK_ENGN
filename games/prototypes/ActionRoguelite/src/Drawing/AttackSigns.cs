// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.GroundSigns;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Finds what everybody who warns will hit, and draws it on the ground. The fight itself says it, so the picture is never wrong.</summary>
/// <param name="painter">What draws the signs.</param>
internal sealed class AttackSigns(SignPainter painter)
{
    private readonly List<HitArea> areas = [];
    private readonly List<Sign> signs = [];
    private int count;

    /// <summary>Forgets all signs, because another visit begins.</summary>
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

    public void Draw(Frame frame)
    {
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
        public SignOutline Outline { get; } = new();

        public float Progress { get; set; }

        /// <summary>Whether it hits right now, and does not only warn.</summary>
        public bool Hits { get; set; }
    }
}
