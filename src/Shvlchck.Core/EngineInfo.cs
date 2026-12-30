// 261228_code
// 261228_documentation
namespace Shvlchck.Core;

/// <summary>What a game can say about the engine that it is made with.</summary>
public static class EngineInfo
{
    /// <summary>
    /// Gets the version of the engine, such as 26.12.8.8. A game can show it in its credits or in an error message. The game's
    /// own version is <see cref="GameFile.Version"/>.
    /// </summary>
    public static string Version { get; } = typeof(EngineInfo).Assembly.GetName().Version!.ToString();
}
