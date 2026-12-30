// 261230_code
// 261230_documentation
namespace Shvlchck.Editors.Shelf;

/// <summary>Which of the engine's intro videos a game shows when it starts.</summary>
internal enum EngineIntro
{
    None,
    Full,
    Short,
}

/// <summary>The files of the engine's intro videos.</summary>
internal static class EngineIntroVideos
{
    private const string Folder = "media/EngineIntroVideo/";

    /// <returns>The file of the video in the engine's folder, or an empty text for no intro.</returns>
    public static string FindPath(EngineIntro intro)
    {
        return intro switch
        {
            EngineIntro.Full => Folder + "SHVLCHCK_ENGN-Intro-Full.mp4",
            EngineIntro.Short => Folder + "SHVLCHCK_ENGN-Intro-Short.mp4",
            _ => "",
        };
    }
}
