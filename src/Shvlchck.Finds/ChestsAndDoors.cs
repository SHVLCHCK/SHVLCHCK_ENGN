// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.TileMaps;

namespace Shvlchck.Finds;

/// <summary>
/// The chests and doors of one map. A closed door is solid ground, so it is a wall for whoever walks and for whoever finds a way, and an
/// open door is empty ground. Chests are always solid. What is open is kept as facts in the saved game.
/// </summary>
/// <remarks>
/// It changes the map that it is given, so give it a map that was loaded for it, or a <see cref="TileMap.Copy"/>. After a door opened,
/// call <c>UpdateAfterMapChange</c> of a way finder for this map.
/// </remarks>
public sealed class ChestsAndDoors
{
    private static readonly IReadOnlyList<ThingChange> NoChanges = [];

    private readonly CarriedThings carried;
    private readonly Dictionary<string, string> openedFacts = [];
    private readonly TileMap map;
    private readonly List<ChestOrDoor> all = [];

    /// <summary>Finds the chests and doors on a map, and makes the closed ones solid.</summary>
    /// <param name="carried">What somebody carries, with the rules and the memory of the game.</param>
    /// <param name="map">The map. Those of the file whose mark it does not have are on another map, and are left out here.</param>
    public ChestsAndDoors(CarriedThings carried, TileMap map)
    {
        ArgumentNullException.ThrowIfNull(carried);
        ArgumentNullException.ThrowIfNull(map);
        this.carried = carried;
        this.map = map;
        Add(carried.Rules.Chests, isDoor: false);
        Add(carried.Rules.Doors, isDoor: true);

        foreach (ChestOrDoor one in all)
        {
            Shape(one);
        }
    }

    /// <summary>Gets the chests and doors of this map: the chests in the order of the file, and then the doors.</summary>
    public IReadOnlyList<ChestOrDoor> All => all;

    /// <summary>Says whether a chest or a door of this map is open.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>Whether it is.</returns>
    public bool IsOpen(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return openedFacts.TryGetValue(name, out string? fact) && carried.Memory.HasFact(fact);
    }

    /// <summary>
    /// Finds what is near enough to open: the nearest chest, or the nearest door that is still closed. An open chest counts too, so that
    /// a game can say that it is empty.
    /// </summary>
    /// <param name="feet">Where somebody stands, in tiles.</param>
    /// <param name="withinTiles">How far the nearest tile may be, such as 0.6.</param>
    /// <returns>The chest or door, or null. It makes no garbage.</returns>
    public ChestOrDoor? FindNear(Vector2 feet, float withinTiles)
    {
        ChestOrDoor? nearest = null;
        float nearestDistance = withinTiles * withinTiles;

        foreach (ChestOrDoor one in all)
        {
            if (one.IsDoor && IsOpen(one.Name))
            {
                continue;
            }

            for (int index = 0; index < one.Tiles.Count; index++)
            {
                float distance = MeasureSquared(feet, one.Tiles[index]);

                if (distance <= nearestDistance)
                {
                    (nearest, nearestDistance) = (one, distance);
                }
            }
        }

        return nearest;
    }

    /// <summary>Tries to open a chest or a door. A chest gives what it holds, and a key that is used up is gone.</summary>
    /// <param name="name">Its name, such as the one that <see cref="FindNear"/> gave.</param>
    /// <returns>What happened.</returns>
    /// <exception cref="ArgumentException">Thrown when this map has no chest and no door with this name.</exception>
    public Opening Open(string name)
    {
        ChestOrDoor one = Get(name);

        if (IsOpen(name))
        {
            return new Opening(one, OpeningOutcome.AlreadyOpen, NoChanges);
        }

        string? missingFact = one.Lock.NeedsFacts?.FirstOrDefault(fact => !carried.Memory.HasFact(fact));
        string? missingThing = one.Lock.NeedsThing is string needed && !carried.Has(needed) ? needed : null;

        if (missingFact is not null || missingThing is not null)
        {
            return new Opening(one, OpeningOutcome.Locked, NoChanges, missingThing, missingFact);
        }

        List<ThingChange> changes = [];

        if (one.Lock.UsesItUp == true && one.Lock.NeedsThing is string used && carried.Take(used))
        {
            changes.Add(new ThingChange(used, carried.Rules.Things[used], -1));
        }

        carried.Memory.AddFact(openedFacts[name]);
        Empty(one, changes);
        Shape(one);
        return new Opening(one, OpeningOutcome.Opened, changes);
    }

    private void Empty(ChestOrDoor one, List<ThingChange> changes)
    {
        if (one.Lock is not ChestEntry chest)
        {
            return;
        }

        foreach ((string thing, int count) in chest.Holds ?? new Dictionary<string, int>())
        {
            int came = carried.Give(thing, count);

            if (came > 0)
            {
                changes.Add(new ThingChange(thing, carried.Rules.Things[thing], came));
            }
        }

        foreach (string fact in chest.Sets ?? [])
        {
            carried.Memory.AddFact(fact);
        }
    }

    private void Add<TEntry>(IReadOnlyDictionary<string, TEntry> entries, bool isDoor)
        where TEntry : LockEntry
    {
        foreach ((string name, TEntry entry) in entries)
        {
            TileMark[] tiles = [.. map.Marks.Where(mark => mark.Name == name)];

            if (tiles.Length > 0)
            {
                all.Add(new ChestOrDoor(name, isDoor, entry, tiles));
                openedFacts[name] = FindsRules.GetOpenedFact(name);
            }
        }
    }

    private void Shape(ChestOrDoor one)
    {
        TileShape shape = one.IsDoor && IsOpen(one.Name) ? TileShape.Empty : TileShape.Solid;

        foreach (TileMark tile in one.Tiles)
        {
            map.SetShape(tile.Column, tile.Row, shape);
        }
    }

    private ChestOrDoor Get(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return all.Find(one => one.Name == name) ?? throw new ArgumentException(
            $"This map has no chest or door '{name}'. It has {(all.Count == 0 ? "none" : string.Join(", ", all.Select(one => one.Name)))}.",
            nameof(name));
    }

    /// <summary>The squared distance from a place to the nearest point of a tile.</summary>
    private static float MeasureSquared(Vector2 place, TileMark tile)
    {
        Vector2 nearest = Vector2.Clamp(place, new Vector2(tile.Column, tile.Row), new Vector2(tile.Column + 1, tile.Row + 1));
        return Vector2.DistanceSquared(place, nearest);
    }
}
