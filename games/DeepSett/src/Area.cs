using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Games.DeepSett.Traveling;
using Shvlchck.Games.DeepSett.Walking;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.DeepSett;

/// <summary>Where somebody arrives in an area.</summary>
/// <param name="Feet">Where the feet are, in tiles.</param>
/// <param name="Facing">The side to which they look.</param>
internal readonly record struct AreaPlace(Vector2 Feet, Facing Facing);

/// <summary>A place to walk through: which tiles are walls, and what the other ones are.</summary>
internal sealed class Area
{
    /// <summary>How far apart the places are that are checked between two others, in tiles. Nothing in an area is this thin.</summary>
    private const float SightCheckDistance = 1f / 16f;

    /// <summary>The first number is the column and the second one the row.</summary>
    private readonly string?[,] marks;

    /// <summary>The tiles with a fire.</summary>
    private readonly GroundBox[] campfires;

    /// <param name="name">The name of the area.</param>
    /// <param name="place">What it looks like there, such as <c>forest</c>.</param>
    /// <param name="map">The tiles and their marks. It must be closed on all sides.</param>
    /// <param name="start">Where the hero's feet are at first, in tiles.</param>
    public Area(string name, string place, TileMap map, Vector2 start)
    {
        Name = name;
        Place = place;
        Map = map;
        Start = start;
        marks = new string?[map.Columns, map.Rows];

        foreach (TileMark mark in map.Marks)
        {
            marks[mark.Column, mark.Row] = mark.Name;
        }

        Enemies = [.. map.Marks
            .Where(mark => AreaMark.Enemies.ContainsKey(mark.Name))
            .Select(mark => new EnemyHome(AreaMark.Enemies[mark.Name], (mark.Column, mark.Row)))];
        campfires = [.. map.Marks
            .Where(mark => mark.Name == AreaMark.Campfire)
            .Select(GetTile)];
        Places = new Dictionary<string, AreaPlace> { [AreaMark.Start] = new(start, Facing.Down) };
    }

    public string Name { get; }

    /// <summary>Gets the name of the place that says which ground and walls show.</summary>
    public string Place { get; }

    public TileMap Map { get; }

    /// <summary>Gets where the hero's feet are at first, in tiles.</summary>
    public Vector2 Start { get; }

    /// <summary>Gets who lives where.</summary>
    public IReadOnlyList<EnemyHome> Enemies { get; }

    /// <summary>Gets the ways to other areas, by the mark of their tiles.</summary>
    public IReadOnlyDictionary<string, AreaExit> Exits { get; init; } = new Dictionary<string, AreaExit>();

    /// <summary>Gets where somebody can arrive, by name. The start is always one of these places.</summary>
    public IReadOnlyDictionary<string, AreaPlace> Places { get; init; }

    /// <summary>Gets the villagers who live here, in the order of the map.</summary>
    public IReadOnlyList<VillagerPlace> Villagers { get; init; } = [];

    /// <summary>Reads an area and checks what its marks mean.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>areas/test-area.json</c>.</param>
    /// <param name="pictures">Everything that can be in an area.</param>
    /// <exception cref="ShvlchckException">Thrown when the area has mistakes. The message lists them with their places.</exception>
    public static Area Load(GameData data, string fileName, AreaPictures pictures)
    {
        AreaFile file = data.Read(fileName, AreaFile.Format);
        TileMap map = TileMap.Load(data, fileName, file.Map, AreaFile.MapPath);
        map.IsSolidAboveAndBelow = true;

        IReadOnlyList<string> mistakes = new AreaCheck(file, data.ReadBytes(fileName), map, pictures).FindMistakes();

        if (mistakes.Count > 0)
        {
            throw DataMistake.In(fileName, mistakes);
        }

        Dictionary<string, AreaPlace> places = file.ListPlaces().ToDictionary(
            place => place.Name,
            place => new AreaPlace(map.Marks.Single(mark => mark.Name == place.Name).BottomCenter, place.Facing));

        return new Area(file.Name, file.Place, map, places[AreaMark.Start].Feet)
        {
            Exits = file.Exits ?? new Dictionary<string, AreaExit>(),
            Places = places,
            Villagers = [.. map.Marks
                .Where(mark => pictures.Villagers.Contains(mark.Name))
                .Select(mark => new VillagerPlace(mark.Name, GetTile(mark)))],
        };
    }

    private static GroundBox GetTile(TileMark mark)
    {
        return GroundBox.Around(mark.BottomCenter + new Vector2(0f, 0.5f), size: 1f);
    }

    /// <summary>Gives the mark of the tile below a place, or null when it has none or is outside the area.</summary>
    public string? GetMark(Vector2 place)
    {
        return GetMark((int)MathF.Floor(place.X), (int)MathF.Floor(place.Y));
    }

    /// <summary>Gives the mark of a tile, or null when it has none or is outside the area.</summary>
    public string? GetMark(int column, int row)
    {
        return Map.Contains(column, row) ? marks[column, row] : null;
    }

    /// <summary>Says whether a tile is a wall. Something else that is solid, such as a tree or water, has a mark.</summary>
    public bool IsWall(int column, int row)
    {
        return Map.Contains(column, row) && Map.GetShape(column, row) == TileShape.Solid && marks[column, row] is null;
    }

    /// <summary>
    /// Says whether a tile stops what flies, and hides what is behind it. That is everything solid but water, and everything outside.
    /// </summary>
    public bool IsHigh(int column, int row)
    {
        return Map.GetShape(column, row) == TileShape.Solid && GetMark(column, row) != AreaMark.Water;
    }

    /// <summary>Says whether a campfire is near a box.</summary>
    /// <param name="box">The ground that somebody covers.</param>
    /// <param name="tiles">How far away it may be.</param>
    public bool IsCampfireNear(in GroundBox box, float tiles)
    {
        for (int index = 0; index < campfires.Length; index++)
        {
            if (campfires[index].Grow(tiles).Overlaps(box))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the villager who is nearest to a box, or null when none is near.</summary>
    /// <param name="box">The ground that somebody covers.</param>
    /// <param name="tiles">How far away the tile of the villager may be.</param>
    public VillagerPlace? FindVillagerNear(in GroundBox box, float tiles)
    {
        VillagerPlace? nearest = null;
        float shortest = float.PositiveInfinity;

        for (int index = 0; index < Villagers.Count; index++)
        {
            VillagerPlace villager = Villagers[index];
            float distance = Fighting.Ground.GetLength(villager.Tile.Middle - box.Middle);

            if (distance < shortest && villager.Tile.Grow(tiles).Overlaps(box))
            {
                nearest = villager;
                shortest = distance;
            }
        }

        return nearest;
    }

    /// <summary>Says whether any part of a box is in a high tile.</summary>
    public bool IsHighAnywhere(in GroundBox box)
    {
        for (int column = (int)MathF.Floor(box.LowerLeft.X); column < box.UpperRight.X; column++)
        {
            for (int row = (int)MathF.Floor(box.LowerLeft.Y); row < box.UpperRight.Y; row++)
            {
                if (IsHigh(column, row))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Says whether nothing high is on the straight line between two places.</summary>
    public bool IsSightFree(Vector2 from, Vector2 to)
    {
        Vector2 way = to - from;
        int checks = (int)MathF.Ceiling(MathF.Max(MathF.Abs(way.X), MathF.Abs(way.Y)) / SightCheckDistance);

        for (int check = 0; check < checks; check++)
        {
            Vector2 place = from + (way * ((float)check / checks));

            if (IsHigh((int)MathF.Floor(place.X), (int)MathF.Floor(place.Y)))
            {
                return false;
            }
        }

        return true;
    }
}
