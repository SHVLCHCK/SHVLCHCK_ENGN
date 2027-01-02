// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Inventory;

namespace Shvlchck.Inventory;

/// <summary>Something that lies on the ground until somebody takes it.</summary>
public sealed class GroundThing
{
    internal GroundThing(ThingStack stack, Vector2 place, bool waitsUntilSomebodyLeaves)
    {
        Stack = stack;
        Place = place;
        WaitsUntilSomebodyLeaves = waitsUntilSomebodyLeaves;
    }

    /// <summary>Gets what it is, and how many of it.</summary>
    public ThingStack Stack { get; internal set; }

    /// <summary>Gets where it lies.</summary>
    public Vector2 Place { get; }

    /// <summary>Gets whether somebody has to go away and come back before they can take it, because they have just put it down.</summary>
    public bool WaitsUntilSomebodyLeaves { get; internal set; }

    /// <summary>Gets whether the grid has no room for it, so that a game can say so.</summary>
    public bool IsRefused => RefusedAt is not null;

    /// <summary>How often the grids had changed when there was no room for this, or null when it was not tried.</summary>
    internal int? RefusedAt { get; set; }
}

/// <summary>
/// What lies on the ground of one place. Whoever walks over something takes it, as much of it as fits. What does not fit stays, and nothing
/// disappears.
/// </summary>
/// <remarks>After the lists have grown once, a step makes no garbage.</remarks>
public sealed class GroundThings
{
    /// <summary>In parts of the reach: how far somebody has to go away, so that something at the edge does not come and go.</summary>
    private const float AwayShare = 1.5f;

    private readonly List<GroundThing> all = [];
    private readonly List<ThingStack> taken = new(capacity: 8);
    private readonly ThingGrids grids;
    private readonly int grid;
    private readonly float reach;

    /// <summary>Begins with an empty ground.</summary>
    /// <param name="grids">The grids of whoever takes things.</param>
    /// <param name="grid">The number of the grid into which they go, such as a bag.</param>
    /// <param name="reach">How near somebody has to come, in the unit of the places, such as tiles.</param>
    public GroundThings(ThingGrids grids, int grid, float reach)
    {
        ArgumentNullException.ThrowIfNull(grids);
        ArgumentOutOfRangeException.ThrowIfNegative(grid);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(reach);
        this.grids = grids;
        this.grid = grid;
        this.reach = reach;
    }

    /// <summary>Gets everything that lies there.</summary>
    public IReadOnlyList<GroundThing> All => all;

    /// <summary>Gets what was taken in the last step.</summary>
    public IReadOnlyList<ThingStack> Taken => taken;

    /// <summary>Gets whether something was refused in the last step that had not been refused before.</summary>
    public bool WasRefused { get; private set; }

    /// <summary>Lays something down. The same things in the same place become one stack.</summary>
    /// <param name="stack">What it is.</param>
    /// <param name="place">Where it lies.</param>
    /// <param name="isPutDown">Whether somebody has just put it down, so that they do not take it again at once.</param>
    /// <param name="isRefused">Whether it lies there because there was no room for it.</param>
    public void Lay(ThingStack stack, Vector2 place, bool isPutDown = false, bool isRefused = false)
    {
        foreach (GroundThing there in all)
        {
            if (there.Stack.IsLike(stack) && Vector2.Distance(there.Place, place) < reach)
            {
                there.Stack = there.Stack with { Count = there.Stack.Count + stack.Count };
                there.WaitsUntilSomebodyLeaves |= isPutDown;
                Refuse(there, isRefused);
                return;
            }
        }

        GroundThing thing = new(stack, place, isPutDown);
        Refuse(thing, isRefused);
        all.Add(thing);
    }

    /// <summary>Plays one step, in which somebody takes what is near enough.</summary>
    /// <param name="center">Where the one who takes things stands.</param>
    public void Step(Vector2 center)
    {
        taken.Clear();
        WasRefused = false;

        for (int index = all.Count - 1; index >= 0; index--)
        {
            GroundThing thing = all[index];
            float distance = Vector2.Distance(thing.Place, center);

            if (distance > reach * AwayShare)
            {
                thing.WaitsUntilSomebodyLeaves = false;
                thing.RefusedAt = null;
            }
            else if (distance <= reach && !thing.WaitsUntilSomebodyLeaves && thing.RefusedAt != grids.ChangeCount)
            {
                Take(thing);

                if (thing.Stack.IsEmpty)
                {
                    all.RemoveAt(index);
                }
            }
        }
    }

    private void Take(GroundThing thing)
    {
        int count = Math.Min(grids.CountRoom(grid, thing.Stack), thing.Stack.Count);

        if (count > 0)
        {
            ThingStack part = thing.Stack with { Count = count };
            grids.Add(grid, part);
            taken.Add(part);
            thing.Stack = thing.Stack with { Count = thing.Stack.Count - count };
        }

        if (!thing.Stack.IsEmpty)
        {
            WasRefused |= !thing.IsRefused;
            Refuse(thing, isRefused: true);
        }
    }

    private void Refuse(GroundThing thing, bool isRefused)
    {
        thing.RefusedAt = isRefused ? grids.ChangeCount : thing.RefusedAt;
    }
}
