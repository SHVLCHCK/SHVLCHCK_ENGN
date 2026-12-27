// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Travel;

/// <summary>Where a way out of an area leads, for data files. In the file of an area, each exit has the name of the mark of its tiles.</summary>
public sealed record AreaExit
{
    /// <summary>Gets the file of the area that it leads to.</summary>
    [DataValue("The file of the area that it leads to, such as 'areas/forest.json'.", FileExtension = ".json")]
    public required string LeadsTo { get; init; }

    /// <summary>Gets the name of the place in that area where somebody arrives.</summary>
    [DataValue("The name of the place in that area.")]
    public required string Place { get; init; }
}
