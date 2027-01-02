// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Fights;
using Shvlchck.TileMaps;

namespace Shvlchck.Enemies;

/// <summary>A thing that an enemy left or the game dropped, such as a heart. It lies on the ground or flies to the hero.</summary>
/// <remarks>The group uses the object again for another thing after this one is gone, so do not keep it beyond the step.</remarks>
public sealed class DroppedThing
{
    private readonly Fight fight;
    private Vector2 previousPlace;

    internal DroppedThing(Fight fight)
    {
        this.fight = fight;
    }

    /// <summary>Gets a number that no other thing of this group ever has.</summary>
    public int Number { get; private set; }

    /// <summary>Gets what it is, which is its name in the file.</summary>
    public string Name { get; private set; } = "";

    /// <summary>Gets what the file says about it.</summary>
    public DroppedThingSettings Settings { get; private set; } = null!;

    /// <summary>Gets its middle, in tiles.</summary>
    public Vector2 Place { get; internal set; }

    /// <summary>Gets where its middle was before this step, for smooth drawing.</summary>
    public Vector2 PreviousPlace => fight.StandsStill ? Place : previousPlace;

    /// <summary>Gets whether it flies to the hero.</summary>
    public bool IsFlying { get; internal set; }

    /// <summary>Gets how much of its time is left, from 1 to 0, such as for blinking at the end. Without an end it is always 1.</summary>
    public float TimeLeft => stepsToStay is int most ? Math.Max(1f - ((float)StepCount / most), 0f) : 1f;

    internal int StepCount { get; private set; }

    internal bool IsOver => !IsFlying && stepsToStay is int most && StepCount >= most;

    private int? stepsToStay;

    internal void Begin(int number, string name, DroppedThingSettings settings, Vector2 place, int stepsPerSecond)
    {
        Number = number;
        Name = name;
        Settings = settings;
        Place = place;
        previousPlace = place;
        IsFlying = false;
        StepCount = 0;
        stepsToStay = settings.Seconds is float seconds ? Math.Max((int)MathF.Round(seconds * stepsPerSecond), 1) : null;
    }

    internal void GoOn()
    {
        previousPlace = Place;
        StepCount += IsFlying ? 0 : 1;
    }
}

/// <summary>All things that lie on the ground, and those that the hero has just picked up.</summary>
/// <param name="fight">The fight.</param>
/// <param name="map">The map, or null on open ground.</param>
/// <param name="stepsPerSecond">How many steps make one second.</param>
internal sealed class DroppedThings(Fight fight, TileMap? map, int stepsPerSecond)
{
    /// <summary>How fast a thing falls that is left in the air, in tiles per second, in a view from the side.</summary>
    private const float FallSpeed = 8f;

    /// <summary>How far above the ground its middle comes to rest, in tiles.</summary>
    private const float HalfThing = 0.25f;

    private readonly List<DroppedThing> things = [];
    private readonly List<DroppedThing> pickedUp = [];
    private readonly Stack<DroppedThing> unused = [];
    private readonly TileBox? box = map is null || !fight.IsSeenFromTheSide ? null : new TileBox(map, 2f * HalfThing, 2f * HalfThing, Vector2.Zero);
    private int lastNumber;

    public List<DroppedThing> All => things;

    public List<DroppedThing> PickedUp => pickedUp;

    public DroppedThing Drop(string name, DroppedThingSettings settings, Vector2 place)
    {
        DroppedThing thing = unused.Count > 0 ? unused.Pop() : new DroppedThing(fight);
        thing.Begin(++lastNumber, name, settings, place, stepsPerSecond);
        things.Add(thing);
        return thing;
    }

    /// <summary>Lets things fall, fly and vanish, and finds those that the hero has now.</summary>
    public void Step(Fighter hero)
    {
        foreach (DroppedThing thing in pickedUp)
        {
            unused.Push(thing);
        }

        pickedUp.Clear();
        int kept = 0;

        for (int index = 0; index < things.Count; index++)
        {
            DroppedThing thing = things[index];
            thing.GoOn();
            Vector2 way = hero.Rectangle.FindNearest(thing.Place) - thing.Place;
            bool canTake = !hero.IsBeaten && !hero.IsGone;
            thing.IsFlying = canTake && (thing.IsFlying || Lengths.IsWithin(way, thing.Settings.FliesWithinTiles));
            Move(thing, hero);

            if (canTake && Lengths.IsWithin(hero.Rectangle.FindNearest(thing.Place) - thing.Place, HalfThing))
            {
                pickedUp.Add(thing);
            }
            else if (thing.IsOver)
            {
                unused.Push(thing);
            }
            else
            {
                things[kept++] = thing;
            }
        }

        things.RemoveRange(kept, things.Count - kept);
    }

    private void Move(DroppedThing thing, Fighter hero)
    {
        if (thing.IsFlying)
        {
            // It flies through walls, because somebody who sees it come must get it.
            Vector2 way = hero.Center - thing.Place;
            float step = thing.Settings.TilesPerSecond / stepsPerSecond;
            thing.Place = Lengths.IsWithin(way, step) ? hero.Center : thing.Place + (Lengths.GetDirection(way) * step);
        }
        else if (box is not null)
        {
            box.PlaceAt(thing.Place - new Vector2(0f, HalfThing));

            if (box.IsFree && !box.IsOnGround)
            {
                box.MoveDown(FallSpeed / stepsPerSecond);
                thing.Place = box.BottomCenter + new Vector2(0f, HalfThing);
            }
        }
    }
}
