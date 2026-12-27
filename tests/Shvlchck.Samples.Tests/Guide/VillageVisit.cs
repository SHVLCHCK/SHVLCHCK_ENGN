// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.TopDown;
using Shvlchck.Travel;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>She walks around in one area, and her dog follows her. Each time she arrives somewhere, another visit begins.</summary>
internal sealed class VillageVisit
{
    private const float DogDistance = 1.5f;

    private readonly ExitWatcher exits;
    private readonly WayFinder wayToHer;
    private readonly float boxHeight;

    public VillageVisit(VillageArea area, Vector2 feet, WalkSettings settings, int stepsPerSecond)
    {
        Area = area;
        Walker = new Walker(area.Map, settings, feet, stepsPerSecond);
        Dog = new Walker(area.Map, settings, feet, stepsPerSecond);
        wayToHer = new WayFinder(area.Map, settings.Box);
        exits = new ExitWatcher(area.File.Exits, area.GetMark(feet));
        boxHeight = settings.Box.TilesHigh;
    }

    public VillageArea Area { get; }

    public Walker Walker { get; }

    public Walker Dog { get; }

    /// <returns>The exit that she went into in this step, or null.</returns>
    public AreaExit? Step(Vector2 steering, bool isSlow)
    {
        Walker.Step(steering, isSlow);
        StepDog();
        return exits.Step(Area.GetMark(Walker.Feet));
    }

    private void StepDog()
    {
        // The goal is the middle of her box, because her feet can be on the edge between two tiles.
        wayToHer.SetGoal(Walker.Feet + new Vector2(0f, boxHeight / 2f));
        bool isNear = Vector2.Distance(Dog.Feet, Walker.Feet) < DogDistance;

        if (!isNear && wayToHer.FindNextFeet(Dog.Feet) is Vector2 next)
        {
            Dog.StepTo(next);
        }
        else
        {
            // Without this step the dog would tremble in the picture, because its previous place would stay behind.
            Dog.Step(Vector2.Zero);
        }
    }
}
