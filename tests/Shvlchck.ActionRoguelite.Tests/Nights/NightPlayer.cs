// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.TileMaps;

namespace Shvlchck.ActionRoguelite.Tests.Nights;

/// <summary>Plays whole nights: it fights, takes what the sign promised, chooses a way by chance, and climbs the rope of the last room.</summary>
/// <param name="seed">Decides which ways it takes.</param>
internal sealed class NightPlayer(int seed)
{
    private readonly RandomNumbers random = new(seed);
    private readonly AutomaticPlayer fighter = new();
    private RoomVisit? visit;
    private int chosenWay;

    /// <summary>Decides what to do in the next step.</summary>
    public RoomWish Decide(NightRun run)
    {
        if (visit != run.Visit)
        {
            visit = run.Visit;
            chosenWay = random.NextInteger(0, Math.Max(run.Place.LeadsTo.Count - 1, 0));
        }

        if (!visit.IsWon)
        {
            return fighter.Decide(visit);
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
