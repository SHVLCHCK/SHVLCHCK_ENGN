// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Games.ActionRoguelite.Inventory;

namespace Shvlchck.Games.ActionRoguelite.Carrying;

/// <summary>Something that lies on the ground until she takes it.</summary>
/// <param name="stack">What it is.</param>
/// <param name="place">Where it lies, in tiles.</param>
/// <param name="waitsUntilSheLeaves">Whether she has to go away and come back, because she has just put it down.</param>
internal sealed class GroundThing(ThingStack stack, Vector2 place, bool waitsUntilSheLeaves)
{
    public ThingStack Stack { get; set; } = stack;

    public Vector2 Place { get; } = place;

    /// <summary>Whether she has to go away and come back first.</summary>
    public bool WaitsUntilSheLeaves { get; set; } = waitsUntilSheLeaves;

    /// <summary>How often the bag had changed when it had no room for this, or null when it was not tried.</summary>
    public int? RefusedAt { get; set; }

    /// <summary>Whether the bag has no room for it, so that a word above it says so.</summary>
    public bool IsRefused => RefusedAt is not null;
}

/// <summary>
/// What lies on the ground in one room. She takes it by walking over it, as much of it as fits. What does not fit stays, and nothing disappears.
/// </summary>
/// <param name="belongings">Where it goes.</param>
/// <param name="reachTiles">How near she has to come.</param>
internal sealed class GroundThings(Belongings belongings, float reachTiles)
{
    /// <summary>In parts of the reach: how far she has to go away, so that something at the edge does not come and go.</summary>
    private const float AwayShare = 1.5f;

    private readonly List<GroundThing> all = [];
    private readonly List<ThingStack> taken = new(capacity: 8);

    public IReadOnlyList<GroundThing> All => all;

    /// <summary>What she took in the last step.</summary>
    public IReadOnlyList<ThingStack> Taken => taken;

    /// <summary>Whether something was refused in the last step that had not been refused before.</summary>
    public bool WasRefused { get; private set; }

    /// <summary>Lays something down. The same things in the same place become one stack.</summary>
    /// <param name="stack">What it is.</param>
    /// <param name="place">Where, in tiles.</param>
    /// <param name="isPutDown">Whether she has just put it down, so that she does not take it again at once.</param>
    /// <param name="isRefused">Whether it lies there because the bag has no room.</param>
    public void Lay(ThingStack stack, Vector2 place, bool isPutDown = false, bool isRefused = false)
    {
        foreach (GroundThing there in all)
        {
            if (there.Stack.IsLike(stack) && Vector2.Distance(there.Place, place) < reachTiles)
            {
                there.Stack = there.Stack with { Count = there.Stack.Count + stack.Count };
                there.WaitsUntilSheLeaves |= isPutDown;
                Refuse(there, isRefused);
                return;
            }
        }

        GroundThing thing = new(stack, place, isPutDown);
        Refuse(thing, isRefused);
        all.Add(thing);
    }

    /// <summary>Lets her take what is near enough.</summary>
    /// <param name="middle">The middle of her body.</param>
    public void Step(Vector2 middle)
    {
        taken.Clear();
        WasRefused = false;

        for (int index = all.Count - 1; index >= 0; index--)
        {
            GroundThing thing = all[index];
            float distance = Vector2.Distance(thing.Place, middle);

            if (distance > reachTiles * AwayShare)
            {
                thing.WaitsUntilSheLeaves = false;
                thing.RefusedAt = null;
            }
            else if (distance <= reachTiles && !thing.WaitsUntilSheLeaves && thing.RefusedAt != belongings.Grids.ChangeCount)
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
        int count = Math.Min(belongings.Grids.CountRoom(Belongings.Bag, thing.Stack), thing.Stack.Count);

        if (count > 0)
        {
            ThingStack part = thing.Stack with { Count = count };
            belongings.Grids.Add(Belongings.Bag, part);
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
        thing.RefusedAt = isRefused ? belongings.Grids.ChangeCount : thing.RefusedAt;
    }
}
