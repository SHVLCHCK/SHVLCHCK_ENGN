// 270101_code
// 270101_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.TileMaps;

namespace Shvlchck.Traps;

/// <summary>
/// The holes that somebody digs during a fight. An enemy who runs into one is held for a moment. Whoever dug it knows where it is and walks around
/// it without a thought, so it does nothing to the hero.
/// </summary>
/// <remarks>An enemy falls in only when the move <see cref="DugHoleSettings.Begins"/> is in its <see cref="EnemySettings.GameBegins"/>.</remarks>
/// <example>
/// <code>
/// DugHoles holes = new(settings, map, stepsPerSecond);
/// // In each step, after Fight.BeginStep:
/// holes.Step(enemies.All);
/// // When the hero digs:
/// DugHole? hole = holes.Dig(hero);
/// </code>
/// </example>
/// <param name="settings">How they work.</param>
/// <param name="map">The walls. A hole needs level ground.</param>
/// <param name="stepsPerSecond">How many steps the game makes in a second.</param>
public sealed class DugHoles(DugHoleSettings settings, TileMap map, int stepsPerSecond)
{
    /// <summary>A hole must have this share of its half width free around its middle, so that it does not reach into a wall.</summary>
    private const float ShareThatMustBeFree = 0.8f;

    private readonly float secondsPerStep = 1f / stepsPerSecond;
    private readonly List<DugHole> holes = [];
    private int lastNumber;

    /// <summary>Gets all holes, from the oldest to the newest.</summary>
    public ReadOnlySpan<DugHole> All => CollectionsMarshal.AsSpan(holes);

    /// <summary>Gets how far a hole reaches from its middle, in tiles.</summary>
    public float Reach => settings.TilesWide / 2f;

    /// <summary>Digs a hole in front of somebody, if there is room.</summary>
    /// <param name="digger">Who digs.</param>
    /// <returns>The hole, or null when there is a wall.</returns>
    public DugHole? Dig(Fighter digger)
    {
        Vector2 place = digger.Center + (digger.Aim * settings.TilesInFront);

        if (!HasRoom(digger.Center, place))
        {
            return null;
        }

        CloseThoseUnder(place);

        if (holes.Count == settings.MostAtOnce)
        {
            holes.RemoveAt(0);
        }

        DugHole hole = new(++lastNumber, place);
        holes.Add(hole);
        return hole;
    }

    /// <summary>Holds whoever ran into a hole, and closes the holes whose time is over. Call it after <see cref="Fight.BeginStep"/>.</summary>
    /// <param name="enemies">Everybody who can fall in.</param>
    public void Step(ReadOnlySpan<Enemy> enemies)
    {
        for (int index = holes.Count - 1; index >= 0; index--)
        {
            DugHole hole = holes[index];
            hole.Look(settings.Begins);
            hole.Age += secondsPerStep;

            if (hole.LetGo || (hole.HeldCount == 0 && hole.Age >= settings.Seconds))
            {
                holes.RemoveAt(index);
            }
        }

        foreach (Enemy enemy in enemies)
        {
            if (enemy.Settings.GameBegins?.Contains(settings.Begins) == true && CanFall(enemy.Fighter))
            {
                Catch(enemy.Fighter);
            }
        }
    }

    /// <summary>Closes every hole that reaches out of the part of the room between two walls.</summary>
    /// <param name="left">Where the wall at the left ends, in tiles.</param>
    /// <param name="right">Where the wall at the right begins.</param>
    public void CloseOutside(float left, float right)
    {
        for (int index = holes.Count - 1; index >= 0; index--)
        {
            if (holes[index].Place.X - Reach < left || holes[index].Place.X + Reach > right)
            {
                holes.RemoveAt(index);
            }
        }
    }

    private bool CanFall(Fighter fighter)
    {
        return !fighter.IsBeaten && !fighter.IsGone && fighter.Move != settings.Begins;
    }

    private void Catch(Fighter fighter)
    {
        foreach (DugHole hole in holes)
        {
            if (hole.HeldCount < settings.MostHeld && !hole.Holds(fighter) && Vector2.Distance(fighter.Center, hole.Place) <= Reach)
            {
                hole.Hold(fighter);
                fighter.Interrupt(settings.Begins);
                return;
            }
        }
    }

    private bool HasRoom(Vector2 from, Vector2 place)
    {
        float half = Reach * ShareThatMustBeFree;

        return map.IsLineFree(from, place)
            && map.IsLineFree(place - new Vector2(half, 0f), place + new Vector2(half, 0f))
            && map.IsLineFree(place - new Vector2(0f, half), place + new Vector2(0f, half));
    }

    /// <summary>Two holes cannot be in the same place, so the new one takes the place of the old one.</summary>
    private void CloseThoseUnder(Vector2 place)
    {
        for (int index = holes.Count - 1; index >= 0; index--)
        {
            if (Vector2.Distance(holes[index].Place, place) < settings.TilesWide)
            {
                holes.RemoveAt(index);
            }
        }
    }
}
