// 270101_code
// 270101_documentation
namespace Shvlchck.PictureLibrary;

/// <summary>A line of a file in a game.</summary>
/// <param name="File">The path from the folder of the game, with slashes.</param>
/// <param name="Number">The number of the line, where the first one is 1.</param>
/// <param name="Text">What it says, without the spaces around it.</param>
internal readonly record struct GameLine(string File, int Number, string Text)
{
    /// <summary>Gives the place as editors open it, such as <c>src/Play/PlaySpace.cs:12</c>.</summary>
    public override string ToString()
    {
        return $"{File}:{Number}";
    }
}

/// <summary>A picture, a sound, a song or a font that only stands in for a real one. Its name begins with <c>placeholder_</c>.</summary>
/// <param name="Name">The name without folder and ending, such as <c>placeholder_person</c>.</param>
/// <param name="Files">Its files from the data folder. A picture with movements has one for them too.</param>
/// <param name="Uses">The lines that name one of the files, except those in the files themselves.</param>
internal sealed record StandIn(string Name, IReadOnlyList<string> Files, IReadOnlyList<GameLine> Uses);
