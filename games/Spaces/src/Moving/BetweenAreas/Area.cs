// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.TileMaps;
using Shvlchck.Travel;

namespace Shvlchck.Games.Spaces.Moving.BetweenAreas;

/// <summary>One area that was loaded: its file and its map.</summary>
internal sealed class Area
{
    public Area(GameData data, string fileName)
    {
        FileName = fileName;
        File = data.Read(fileName, AreaFile.Format);
        Map = SpaceMaps.LoadFromAbove(data, fileName, File.Map);
    }

    public string FileName { get; }

    public AreaFile File { get; }

    public TileMap Map { get; }

    /// <summary>What the check for exits that lead nowhere needs to know.</summary>
    public AreaLinks Links => new(FileName, File.Exits, [.. Map.Marks.Select(mark => mark.Name)]);
}
