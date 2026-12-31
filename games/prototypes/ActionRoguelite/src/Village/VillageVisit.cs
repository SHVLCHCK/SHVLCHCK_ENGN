// 261231_code
// 261231_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.ActionRoguelite.Village;

/// <summary>What she can use in the village.</summary>
internal enum VillageTargetKind
{
    None,
    Well,
    Chest,
    Villager,

    /// <summary>A place for a building, built or not.</summary>
    Place,
}

/// <summary>Something that she stands near.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Name">The name of the building or the word for the villager.</param>
internal readonly record struct VillageTarget(VillageTargetKind Kind, string Name = "");

/// <summary>What the game has to do after a step in the village.</summary>
internal enum VillageRequest
{
    None,

    /// <summary>She wants to climb down the well.</summary>
    Well,

    /// <summary>She opens the storage chest.</summary>
    Chest,

    /// <summary>She talks to the villager of the target.</summary>
    Talk,

    /// <summary>Something was built.</summary>
    Built,

    /// <summary>She cannot build now, because bricks are missing, or room for what the building gives.</summary>
    Refused,
}

/// <summary>Her walk through the village. It needs no window, and never draws.</summary>
internal sealed class VillageVisit
{
    /// <summary>A stick that is pushed less than this does not turn her.</summary>
    private const float LeastSteering = 0.2f;

    /// <summary>A walk to a clicked place ends this near to it.</summary>
    private const float Arrived = 0.15f;

    /// <summary>A walk to a clicked place ends after this many steps in which she hardly moves, such as at a wall.</summary>
    private const int StepsUntilStuck = 20;

    /// <summary>A click this near to something means it.</summary>
    private const float ClickedNear = 1.8f;

    private readonly Walker walker;
    private readonly float secondsPerStep;
    private readonly float tilesPerSecond;
    private (VillageTarget Target, int Level, int Bricks, int Changes, bool IsSet) promptFor;
    private string prompt = "";
    private Vector2? goal;
    private int stepsStuck;

    /// <param name="stay">What is hers.</param>
    /// <param name="walk">How she walks.</param>
    /// <param name="stepsPerSecond">How many steps the game plays in one second.</param>
    /// <param name="wokeUp">Whether she comes because she was beaten.</param>
    public VillageVisit(VillageStay stay, WalkSettings walk, TileMap map, int stepsPerSecond, bool wokeUp = false)
    {
        Stay = stay;
        WokeUp = wokeUp;
        secondsPerStep = 1f / stepsPerSecond;
        tilesPerSecond = walk.TilesPerSecond;
        walker = new Walker(map, walk, ToPlace(stay.Rules.File.Start), stepsPerSecond);
        PreviousFeet = walker.Feet;
        Heading = -Vector2.UnitY;
    }

    public VillageStay Stay { get; }

    private VillageFile File => Stay.Rules.File;

    public Vector2 Feet => walker.Feet;

    public Vector2 PreviousFeet { get; private set; }

    public Vector2 Heading { get; private set; }

    /// <summary>Whether she came because she was beaten.</summary>
    public bool WokeUp { get; }

    /// <summary>Whether something was built in this visit, so that the last one can rise.</summary>
    public string? Rising { get; private set; }

    /// <summary>How long ago it was built.</summary>
    public float SecondsSinceBuilt { get; private set; }

    /// <summary>How high the new building stands already, from 0 to 1.</summary>
    public float RisenShare => Math.Clamp(SecondsSinceBuilt / File.SecondsToBuild, 0f, 1f);

    public float Seconds { get; private set; }

    /// <summary>What she stands near and can use.</summary>
    public VillageTarget Target => FindTarget();

    /// <summary>Gives what is written about what she stands near. Actions such as {swing} stay in it, because their keys can be changed.</summary>
    public string FindPrompt()
    {
        VillageTarget target = Target;
        int level = target.Kind == VillageTargetKind.Place ? Stay.State.GetLevel(target.Name) : 0;
        var current = (target, level, Stay.KeptBricks, Stay.Belongings.Grids.ChangeCount, true);

        // Filling in a text makes a new one, so it only happens when something about it changes.
        if (promptFor != current)
        {
            promptFor = current;
            prompt = WritePrompt(target);
        }

        return prompt;
    }

    /// <summary>Plays one step.</summary>
    /// <param name="steering">Where the player steers. Y points away from the viewer.</param>
    /// <param name="isUsing">Whether the player wants to use what she stands near.</param>
    /// <param name="clicked">The place on the ground that the player clicked, or null. She walks there, or uses what she stands near.</param>
    public VillageRequest Step(Vector2 steering, bool isUsing, Vector2? clicked = null)
    {
        Seconds += secondsPerStep;
        SecondsSinceBuilt += secondsPerStep;
        PreviousFeet = walker.Feet;

        if (clicked is Vector2 point)
        {
            VillageTarget near = Target;

            // A click on what she stands near uses it. A click anywhere else leads her there.
            if (near.Kind != VillageTargetKind.None && Vector2.Distance(point, FindPlace(near)) <= ClickedNear)
            {
                isUsing = true;
                goal = null;
            }
            else
            {
                goal = point;
                stepsStuck = 0;
            }
        }


        if (steering.Length() > LeastSteering)
        {
            goal = null;
        }
        else if (goal is Vector2 place)
        {
            Vector2 way = place - walker.Feet;
            steering = way.Length() > Arrived ? Vector2.Normalize(way) : Vector2.Zero;
            goal = steering == Vector2.Zero ? null : goal;
        }

        if (steering.Length() > LeastSteering)
        {
            Heading = Vector2.Normalize(steering);
        }

        walker.Step(steering);
        stepsStuck = goal is not null && Vector2.Distance(walker.Feet, PreviousFeet) < tilesPerSecond * secondsPerStep * 0.2f ? stepsStuck + 1 : 0;

        if (stepsStuck > StepsUntilStuck)
        {
            goal = null;
        }

        if (!isUsing)
        {
            return VillageRequest.None;
        }

        VillageTarget target = Target;
        return target.Kind switch
        {
            VillageTargetKind.Well => VillageRequest.Well,
            VillageTargetKind.Chest => VillageRequest.Chest,
            VillageTargetKind.Villager => VillageRequest.Talk,
            VillageTargetKind.Place => Build(target.Name),
            _ => VillageRequest.None,
        };
    }

    /// <summary>Places are a list of two numbers in the file.</summary>
    public static Vector2 ToPlace(IReadOnlyList<float> place)
    {
        return new Vector2(place[0], place[1]);
    }

    private string WritePrompt(VillageTarget target)
    {
        VillageTexts texts = File.Texts;

        switch (target.Kind)
        {
            case VillageTargetKind.Well:
                return texts.Well;

            case VillageTargetKind.Chest:
                return texts.Chest;

            case VillageTargetKind.Villager:
                return texts.Talk.Replace("{name}", File.Villagers.First(villager => villager.Word == target.Name).Word, StringComparison.Ordinal);

            case VillageTargetKind.Place:
                return WritePlace(target.Name);

            default:
                return Stay.State.IsTheEnd(Stay.Rules) ? texts.TheEnd : WokeUp ? texts.WokeUp : "";
        }
    }

    private string WritePlace(string name)
    {
        VillageTexts texts = File.Texts;
        VillageBuilding building = Stay.Rules.Find(name);

        if (!Stay.State.IsHome(name))
        {
            return texts.Empty.Replace("{name}", building.Building, StringComparison.Ordinal);
        }

        VillageLevel? next = Stay.Rules.FindNext(Stay.State, name);
        string text = next is null ? texts.Finished
            : !Stay.CanBuild(name) ? texts.TooFew
            : !Stay.HasRoomFor(name) ? texts.NoRoom
            : texts.Build;
        return text
            .Replace("{name}", building.Building, StringComparison.Ordinal)
            .Replace("{price}", (next?.Bricks ?? 0).ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{sentence}", next?.Sentence ?? building.Levels[^1].Sentence, StringComparison.Ordinal)
            .Replace("{bricks}", Stay.KeptBricks.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    private VillageRequest Build(string name)
    {
        // Building takes a moment, and one press must not pay for two sizes.
        if (Rising is not null && RisenShare < 1f)
        {
            return VillageRequest.None;
        }

        if (Stay.Build(name) is null)
        {
            return Stay.State.IsHome(name) && Stay.Rules.FindNext(Stay.State, name) is not null ? VillageRequest.Refused : VillageRequest.None;
        }

        Rising = name;
        SecondsSinceBuilt = 0f;
        return VillageRequest.Built;
    }

    private Vector2 FindPlace(VillageTarget target)
    {
        return target.Kind switch
        {
            VillageTargetKind.Well => ToPlace(File.Well),
            VillageTargetKind.Chest => ToPlace(File.Chest),
            VillageTargetKind.Villager => ToPlace(File.Villagers.First(villager => villager.Word == target.Name).At),
            _ => ToPlace(Stay.Rules.Find(target.Name).At),
        };
    }

    private VillageTarget FindTarget()
    {
        (VillageTarget Target, float Distance) nearest = (default, File.ReachesTiles);
        Consider(new VillageTarget(VillageTargetKind.Well), ToPlace(File.Well));
        Consider(new VillageTarget(VillageTargetKind.Chest), ToPlace(File.Chest));

        for (int number = 0; number < File.Villagers.Count; number++)
        {
            Consider(new VillageTarget(VillageTargetKind.Villager, File.Villagers[number].Word), ToPlace(File.Villagers[number].At));
        }

        for (int number = 0; number < File.Buildings.Count; number++)
        {
            Consider(new VillageTarget(VillageTargetKind.Place, File.Buildings[number].Name), ToPlace(File.Buildings[number].At));
        }

        return nearest.Target;

        void Consider(VillageTarget target, Vector2 place)
        {
            float distance = Vector2.Distance(walker.Feet, place);

            if (distance < nearest.Distance)
            {
                nearest = (target, distance);
            }
        }
    }
}
