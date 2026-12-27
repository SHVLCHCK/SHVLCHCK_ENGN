// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.TileMaps;
using Shvlchck.Travel;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>One area of the village game: its walls, the ways out, and the places with a name.</summary>
internal sealed class VillageArea
{
    public VillageArea(GameData data, string fileName)
    {
        FileName = fileName;
        File = data.Read(fileName, VillageAreaFile.Format);

        // Seen from above, the map needs a wall on all four sides.
        Map = TileMap.Load(data, fileName, File.Map);
        Map.IsSolidAboveAndBelow = true;
    }

    public string FileName { get; }

    public VillageAreaFile File { get; }

    public TileMap Map { get; }

    /// <summary>Gets what the check for exits that lead nowhere needs to know.</summary>
    public AreaLinks Links => new(FileName, File.Exits, [.. Map.Marks.Select(mark => mark.Name)]);

    public Vector2 FindPlace(string name)
    {
        return Map.Marks.First(mark => mark.Name == name).BottomCenter;
    }

    /// <summary>Gives the name of the tile at a place, or null when it has none.</summary>
    public string? GetMark(Vector2 place)
    {
        (int column, int row) = ((int)MathF.Floor(place.X), (int)MathF.Floor(place.Y));
        return Map.Marks.FirstOrDefault(mark => mark.Column == column && mark.Row == row)?.Name;
    }
}
