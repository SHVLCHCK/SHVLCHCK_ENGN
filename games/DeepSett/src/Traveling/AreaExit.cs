// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.DeepSett.Traveling;

/// <summary>Where a way out of an area leads, for data files. The name of the exit is the mark of its tiles.</summary>
internal sealed record AreaExit
{
    [DataValue("The file of the area that it leads to, such as 'areas/forest.json'.", FileExtension = ".json")]
    public required string LeadsTo { get; init; }

    [DataValue("The name of the place in that area.")]
    public required string Place { get; init; }
}
