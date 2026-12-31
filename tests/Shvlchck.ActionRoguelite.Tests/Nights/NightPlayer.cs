// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.TileMaps;

namespace Shvlchck.ActionRoguelite.Tests.Nights;

/// <summary>Plays whole nights: it fights, takes what the sign promised, chooses upgrades and ways by chance, and climbs the rope of the last room.</summary>
/// <param name="seed">Decides which ways and upgrades it takes.</param>
/// <param name="usesEverything">Whether it also changes its tool and its jar for each room, and throws jars.</param>
internal sealed class NightPlayer(int seed, bool usesEverything = false)
{
    private readonly RandomNumbers random = new(seed);
    private readonly AutomaticPlayer fighter = new();
    private RoomVisit? visit;
    private int chosenWay;
    private int toolChanges;
    private int jarChanges;
    private int steps;

    /// <summary>Decides what to do in the next step.</summary>
    public RoomWish Decide(NightRun run)
    {
        if (run.Choice is not null)
        {
            run.Choose(random.NextInteger(0, run.Choice.Names.Count - 1));
            return default;
        }

        if (visit != run.Visit)
        {
            visit = run.Visit;
            chosenWay = random.NextInteger(0, Math.Max(run.Place.LeadsTo.Count - 1, 0));
            toolChanges = usesEverything ? random.NextInteger(0, 2) : 0;
            jarChanges = usesEverything ? random.NextInteger(0, 2) : 0;
        }

        if (toolChanges > 0 || jarChanges > 0)
        {
            return new RoomWish(default, IsChangingTool: toolChanges-- > 0, IsChangingJar: jarChanges-- > 0);
        }

        if (!visit.IsWon)
        {
            RoomWish wish = fighter.Decide(visit);
            return usesEverything && ++steps % 200 == 0 && visit.Enemies.All.Length > 4 ? wish with { IsThrowing = true } : wish;
        }

        if (visit.ThingPlace is Vector2 thing && !visit.HasFoundThing)
        {
            return GoTo(visit, FindTileBeside(visit, thing));
        }

        if (run.Place.Kind == RoomKinds.Hall)
        {
            return visit.IsAtRope
                ? new RoomWish(default, IsSwinging: true)
                : GoTo(visit, FindTileBeside(visit, visit.Room.FindPlace(RoomKinds.RopeMark)!.Value));
        }

        return visit.Ways.AreOpen ? GoTo(visit, visit.Ways.Exits[chosenWay].Threshold + new Vector2(0.4f, 0.5f)) : default;
    }

    private RoomWish GoTo(RoomVisit current, Vector2 place)
    {
        return new RoomWish(fighter.FindWay(current, place));
    }

    /// <summary>Things are solid, so she can only stand beside them.</summary>
    private static Vector2 FindTileBeside(RoomVisit visit, Vector2 thing)
    {
        return new[] { -Vector2.UnitY, Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY }
            .Select(way => thing + way)
            .First(place => visit.Map.GetShape((int)place.X, (int)place.Y) == TileShape.Empty);
    }
}
