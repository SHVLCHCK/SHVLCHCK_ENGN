// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Engine.Intro;

/// <summary>The files of the engine's intro. The export command shares this source.</summary>
internal static class IntroVideoFile
{
    /// <summary>build/Shvlchck.Game.targets names the same folder.</summary>
    private const string Folder = "media/EngineIntroVideo";

    public static string GetName(EngineIntroLength length)
    {
        return $"SHVLCHCK_ENGN-Intro-{length}.mp4";
    }

    /// <summary>Gives the path of a video in the engine's folder.</summary>
    public static string GetPath(string engineFolder, EngineIntroLength length)
    {
        return Path.Combine(engineFolder, Folder.Replace('/', Path.DirectorySeparatorChar), GetName(length));
    }
}
