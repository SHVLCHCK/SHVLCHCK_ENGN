using Shvlchck.Core;
using Shvlchck.Games.DeepSett.Traveling;
using Shvlchck.Games.DeepSett.Walking;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.DeepSett.Files;

/// <summary>The contents of a file in <c>areas/</c>.</summary>
internal sealed record AreaFile
{
    /// <summary>The name of the property with the map, for finding the place of a mistake.</summary>
    public const string MapPath = "map";

    /// <summary>The names of the groups with the exits and places, for the same reason.</summary>
    public const string ExitsPath = "exits";
    public const string PlacesPath = "places";

    public static DataFormat<AreaFile> Format { get; } = new(
        "area", version: 1, "One area that the hero walks through, seen from above.", DeepSettJson.Default.AreaFile);

    [DataValue("The name of the area.")]
    public required string Name { get; init; }

    [DataValue("What it looks like there, which is a name from 'places' in world/grounds.json, such as 'forest'.")]
    public required string Place { get; init; }

    [DataValue(
        "The ways to other areas, by the mark of their tiles. She leaves as soon as her feet are on one of them. An exit can have several "
            + "tiles, such as the end of a wide path. The mark of a thing that lies flat, such as 'burrow-hole', can be an exit too.")]
    public IReadOnlyDictionary<string, AreaExit>? Exits { get; init; }

    [DataValue(
        "The places where she arrives from other areas, by the mark of their tile. Each has exactly one tile, which is not an exit. The "
            + "place 'start' is always there and needs no entry.")]
    public IReadOnlyDictionary<string, AreaPlaceEntry>? Places { get; init; }

    [DataValue(
        "The tiles of the area. Use only the shapes 'empty', where she can walk, and 'solid', where she cannot. The mark 'start' is where "
            + "she stands at first, and the map needs exactly one. The marks 'rat', 'boar' and 'toad' are where enemies live, and 'honeyguide' "
            + "is where the bird sits. At a 'campfire' she can rest. The names in 'exits' and 'places' are marks too. All other marks are names "
            + "of grounds from world/grounds.json, of things from world/things.json or of villagers from look.json. A thing that covers several tiles has its mark on the lower left one, and the others have the mark "
            + "'covered'. A solid tile without a mark is a wall.")]
    public required TileMapEntry Map { get; init; }

    /// <summary>Lists all places where she can arrive, with the start.</summary>
    public IEnumerable<(string Name, Facing Facing)> ListPlaces()
    {
        return (Places ?? new Dictionary<string, AreaPlaceEntry>())
            .Select(place => (place.Key, place.Value.Facing))
            .Prepend((AreaMark.Start, Facing.Down));
    }
}
